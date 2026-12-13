using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("RecaptchaSpamDefense.Core.Tests")]

namespace RecaptchaSpamDefense.Core.Infrastructure.Spam;

public sealed class InMemoryRateLimitStore : IRateLimitStore
{
  private const int CleanupBatchSize = 64;
  private static readonly Task<RateLimitResult> Allowed = Task.FromResult(new RateLimitResult(false, 0));

  // The admission lock owns dictionary membership and the expiration index.
  private readonly ConcurrentDictionary<string, Entry> _entries = new();
  private readonly Lock _admissionLock = new();
  private readonly ExpirationQueue _expirations = new();
  private readonly TimeProvider _timeProvider;
  private readonly int _capacity;
  private readonly int _maxAttempts;
  private long _nextExpirationTicks = long.MaxValue;

  public InMemoryRateLimitStore(IOptions<SpamDefenseOptions> _spamDefenseOptions)
    : this(_spamDefenseOptions, TimeProvider.System)
  {
  }

  internal InMemoryRateLimitStore(IOptions<SpamDefenseOptions> spamDefenseOptions,
    TimeProvider timeProvider, int? capacity = null)
  {
    var options = spamDefenseOptions.Value;
    if (options.MaxAttempts <= 0)
    {
      throw new ArgumentOutOfRangeException(nameof(options.MaxAttempts), "maxAttempts must be greater than 0.");
    }

    _capacity = capacity ?? options.RateLimitCapacity;
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_capacity, nameof(options.RateLimitCapacity));
    _timeProvider = timeProvider;
    _maxAttempts = options.MaxAttempts;
  }

  internal int TrackedKeyCount => _entries.Count;

  public Task<RateLimitResult> IncrementAsync(string key, int windowSeconds, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(key))
    {
      throw new ArgumentException("Key must not be empty.", nameof(key));
    }

    if (windowSeconds <= 0)
    {
      throw new ArgumentOutOfRangeException(nameof(windowSeconds), "windowSeconds must be greater than 0.");
    }

    cancellationToken.ThrowIfCancellationRequested();

    if (_entries.TryGetValue(key, out var entry))
    {
      Task<RateLimitResult>? result = null;
      long nowTicks;
      lock (entry)
      {
        nowTicks = _timeProvider.GetUtcNow().UtcTicks;
        // Expiration can replace the entry while this request is waiting for its counter lock.
        if (entry.WindowSeconds == windowSeconds && nowTicks < GetExpirationTicks(entry) &&
            _entries.TryGetValue(key, out var current) && ReferenceEquals(entry, current))
        {
          result = IncrementWindow(entry, nowTicks);
        }
      }

      if (result is not null)
      {
        TryRemoveExpiredWindows(nowTicks);
        return result;
      }
    }

    return IncrementOrAddWindow(key, windowSeconds, cancellationToken);
  }

  private Task<RateLimitResult> IncrementOrAddWindow(string key, int windowSeconds, CancellationToken cancellationToken)
  {
    lock (_admissionLock)
    {
      cancellationToken.ThrowIfCancellationRequested();
      var now = _timeProvider.GetUtcNow();
      if (now.UtcTicks >= _nextExpirationTicks)
      {
        RemoveExpiredWindows(now.UtcTicks);
      }

      if (_entries.TryGetValue(key, out var entry))
      {
        lock (entry)
        {
          now = _timeProvider.GetUtcNow();
          if (entry.WindowSeconds != windowSeconds || now.UtcTicks >= GetExpirationTicks(entry))
          {
            ResetWindow(entry, windowSeconds, now);
          }

          return IncrementWindow(entry, now.UtcTicks);
        }
      }

      // Keep every active counter when full. New keys can retry after the first window expires.
      if (_expirations.Count >= _capacity)
      {
        return LimitUntil(_nextExpirationTicks, now.UtcTicks);
      }

      AddWindow(key, new Entry(windowSeconds, now) { Count = 1 }, cancellationToken);
      return Allowed;
    }
  }

  private void AddWindow(string key, Entry entry, CancellationToken cancellationToken)
  {
    var expiration = GetExpirationTicks(entry);
    _expirations.Add(key, entry, expiration);

    try
    {
      cancellationToken.ThrowIfCancellationRequested();
      _entries[key] = entry;
    }
    catch
    {
      // The dictionary can throw while growing after it has already published the entry.
      if (!_entries.TryGetValue(key, out var current) || !ReferenceEquals(entry, current))
      {
        _expirations.Remove(entry);
      }

      UpdateNextExpiration();
      throw;
    }

    if (expiration < _nextExpirationTicks)
    {
      Volatile.Write(ref _nextExpirationTicks, expiration);
    }
  }

  private void ResetWindow(Entry entry, int windowSeconds, DateTimeOffset now)
  {
    var expiration = now.UtcTicks + windowSeconds * TimeSpan.TicksPerSecond;
    _expirations.Move(entry, expiration);
    entry.WindowSeconds = windowSeconds;
    entry.WindowStartUtc = now;
    entry.Count = 0;
    UpdateNextExpiration();
  }

  private void TryRemoveExpiredWindows(long nowTicks)
  {
    if (nowTicks < Volatile.Read(ref _nextExpirationTicks) || !_admissionLock.TryEnter())
    {
      return;
    }

    try
    {
      if (nowTicks >= _nextExpirationTicks)
      {
        RemoveExpiredWindows(nowTicks);
      }
    }
    finally
    {
      _admissionLock.Exit();
    }
  }

  private void RemoveExpiredWindows(long nowTicks)
  {
    for (var removed = 0; removed < CleanupBatchSize && _expirations.Count > 0; removed++)
    {
      var expiration = _expirations.First;
      if (expiration.Ticks > nowTicks)
      {
        break;
      }

      _entries.TryRemove(expiration.Key, out _);
      _expirations.Remove(expiration.Counter);
    }

    UpdateNextExpiration();
  }

  private void UpdateNextExpiration()
  {
    Volatile.Write(ref _nextExpirationTicks, _expirations.Count == 0 ? long.MaxValue : _expirations.First.Ticks);
  }

  private Task<RateLimitResult> IncrementWindow(Entry entry, long nowTicks)
  {
    return entry.TryCountAttempt(_maxAttempts) ? Allowed : LimitUntil(GetExpirationTicks(entry), nowTicks);
  }

  private static long GetExpirationTicks(Entry entry) =>
    entry.WindowStartUtc.UtcTicks + entry.WindowSeconds * TimeSpan.TicksPerSecond;

  private static Task<RateLimitResult> LimitUntil(long expirationTicks, long nowTicks)
  {
    var remainingSeconds = (expirationTicks - nowTicks) / (double)TimeSpan.TicksPerSecond;
    var retryAfter = (int)Math.Clamp(Math.Ceiling(remainingSeconds), 1, int.MaxValue);
    return Task.FromResult(new RateLimitResult(true, retryAfter));
  }

  // The counter tracks its position so moving an expiration never searches the heap.
  private sealed class ExpirationQueue
  {
    private readonly List<(string Key, Entry Counter, long Ticks)> _entries = new();

    public int Count => _entries.Count;
    public (string Key, Entry Counter, long Ticks) First => _entries[0];

    public void Add(string key, Entry counter, long ticks)
    {
      var index = _entries.Count;
      _entries.Add((key, counter, ticks));
      counter.ExpirationIndex = index;
      MoveUp(index);
    }

    public void Move(Entry counter, long ticks)
    {
      var index = counter.ExpirationIndex;
      var (key, _, previous) = _entries[index];
      _entries[index] = (key, counter, ticks);
      RestoreOrder(index, previous);
    }

    public void Remove(Entry counter)
    {
      var index = counter.ExpirationIndex;
      var previous = _entries[index].Ticks;
      var last = _entries[^1];
      _entries.RemoveAt(_entries.Count - 1);
      if (index == _entries.Count)
      {
        return;
      }

      _entries[index] = last;
      last.Counter.ExpirationIndex = index;
      RestoreOrder(index, previous);
    }

    private void RestoreOrder(int index, long previous)
    {
      if (_entries[index].Ticks < previous)
      {
        MoveUp(index);
      }
      else if (_entries[index].Ticks > previous)
      {
        MoveDown(index);
      }
    }

    private void MoveUp(int index)
    {
      while (index > 0)
      {
        var parent = (index - 1) / 2;
        if (_entries[parent].Ticks <= _entries[index].Ticks)
        {
          break;
        }

        Swap(index, parent);
        index = parent;
      }
    }

    private void MoveDown(int index)
    {
      while (index < _entries.Count / 2)
      {
        var child = 2 * index + 1;
        if (child + 1 < _entries.Count && _entries[child + 1].Ticks < _entries[child].Ticks)
        {
          child++;
        }
        if (_entries[index].Ticks <= _entries[child].Ticks)
        {
          break;
        }

        Swap(index, child);
        index = child;
      }
    }

    private void Swap(int first, int second)
    {
      (_entries[first], _entries[second]) = (_entries[second], _entries[first]);
      _entries[first].Counter.ExpirationIndex = first;
      _entries[second].Counter.ExpirationIndex = second;
    }
  }
}
