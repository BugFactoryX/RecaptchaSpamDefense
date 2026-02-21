namespace RecaptchaSpamDefense.Core.Infrastructure.Spam;

public sealed class InMemoryRateLimitStore : IRateLimitStore
{
  private readonly ConcurrentDictionary<string, Entry> _entries = new();
  private readonly int _maxAttempts;

  public InMemoryRateLimitStore(IOptions<SpamDefenseOptions> _spamDefenseOptions)
  {
    if (_spamDefenseOptions.Value.MaxAttempts <= 0)
      throw new ArgumentOutOfRangeException(nameof(_spamDefenseOptions.Value.MaxAttempts), "maxAttempts must be greater than 0.");

    _maxAttempts = _spamDefenseOptions.Value.MaxAttempts;
  }

  public Task<RateLimitResult> IncrementAsync(string key, int windowSeconds, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(key))
      throw new ArgumentException("Key must not be empty.", nameof(key));

    if (windowSeconds <= 0)
      throw new ArgumentOutOfRangeException(nameof(windowSeconds), "windowSeconds must be greater than 0.");

    cancellationToken.ThrowIfCancellationRequested();

    var now = DateTimeOffset.UtcNow;

    var entry = _entries.AddOrUpdate(
      key,
      _ => new Entry(windowSeconds, now),
      (_, existing) => existing);

    lock (entry)
    {
      if (entry.WindowSeconds != windowSeconds || IsWindowExpired(entry.WindowStartUtc, entry.WindowSeconds, now))
      {
        entry.WindowSeconds = windowSeconds;
        entry.WindowStartUtc = now;
        entry.Count = 0;
      }

      entry.Count++;

      var remainingSeconds = GetRemainingSeconds(entry.WindowStartUtc, entry.WindowSeconds, now);

      var isLimited = entry.Count > _maxAttempts;

      var retryAfter = isLimited ? remainingSeconds : 0;

      if (isLimited && retryAfter <= 0)
        retryAfter = 1;

      return Task.FromResult(new RateLimitResult(isLimited, retryAfter));
    }
  }

  private static bool IsWindowExpired(DateTimeOffset windowStartUtc, int windowSeconds, DateTimeOffset nowUtc)
  {
    return (nowUtc - windowStartUtc).TotalSeconds >= windowSeconds;
  }

  private static int GetRemainingSeconds(DateTimeOffset windowStartUtc, int windowSeconds, DateTimeOffset nowUtc)
  {
    var elapsed = (nowUtc - windowStartUtc).TotalSeconds;
    var remaining = windowSeconds - elapsed;

    var remainingCeil = (int)Math.Ceiling(remaining);

    return remainingCeil < 0 ? 0 : remainingCeil;
  }
}
