using Microsoft.Extensions.Options;
using RecaptchaSpamDefense.Core.Infrastructure.Spam;
using RecaptchaSpamDefense.Core.Options;

namespace RecaptchaSpamDefense.Core.Tests;

public sealed class InMemoryRateLimitStoreTests
{
  [Fact]
  public async Task ExpiredWindowsFreeCapacityAndActiveWindowsKeepTheirCounts()
  {
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 3, maxAttempts: 2);

    await store.IncrementAsync("active", 60);
    await store.IncrementAsync("short-first", 3);
    await store.IncrementAsync("short-second", 3);
    Assert.Equal(new RateLimitResult(true, 3), await store.IncrementAsync("new-first", 60));
    Assert.Equal(3, store.TrackedKeyCount);

    clock.Advance(TimeSpan.FromSeconds(3));

    Assert.False((await store.IncrementAsync("active", 60)).IsLimited);
    Assert.Equal(1, store.TrackedKeyCount);
    Assert.False((await store.IncrementAsync("new-first", 60)).IsLimited);
    Assert.False((await store.IncrementAsync("new-second", 60)).IsLimited);
    Assert.Equal(new RateLimitResult(true, 57), await store.IncrementAsync("active", 60));
    Assert.Equal(new RateLimitResult(true, 57), await store.IncrementAsync("new-third", 60));
  }

  [Fact]
  public async Task FullStoreRejectsNewKeysWithoutEvictingActiveWindows()
  {
    var store = CreateStore(new TestClock(), capacity: 2, maxAttempts: 2);

    await store.IncrementAsync("at-limit", 60);
    await store.IncrementAsync("at-limit", 60);
    await store.IncrementAsync("under-limit", 60);

    Assert.Equal(new RateLimitResult(true, 60), await store.IncrementAsync("new-first", 1));
    Assert.Equal(new RateLimitResult(true, 60), await store.IncrementAsync("new-second", 1));
    Assert.Equal(new RateLimitResult(true, 60), await store.IncrementAsync("at-limit", 60));
    Assert.False((await store.IncrementAsync("under-limit", 60)).IsLimited);
    Assert.Equal(new RateLimitResult(true, 60), await store.IncrementAsync("under-limit", 60));
  }

  [Fact]
  public async Task DefaultCapacityBoundsHighCardinalityAndIsReusableAfterExpiry()
  {
    const int capacity = 10_000;
    var clock = new TestClock();
    var store = new InMemoryRateLimitStore(CreateOptions(1), clock);
    var admitted = 0;

    for (var index = 0; index < capacity * 2; index++)
    {
      if (!(await store.IncrementAsync($"first-{index}", 60)).IsLimited)
      {
        admitted++;
      }
    }

    Assert.Equal(capacity, admitted);
    Assert.Equal(capacity, store.TrackedKeyCount);

    clock.Advance(TimeSpan.FromSeconds(60));

    for (var index = 0; index < capacity; index++)
    {
      Assert.False((await store.IncrementAsync($"second-{index}", 60)).IsLimited);
    }

    Assert.Equal(new RateLimitResult(true, 60), await store.IncrementAsync("after-capacity", 60));
    Assert.Equal(capacity, store.TrackedKeyCount);
  }

  [Fact]
  public async Task ParallelNewKeysCannotExceedCapacity()
  {
    const int capacity = 16;
    var store = CreateStore(new TestClock(), capacity);

    var results = await RunTogether(256, index => store.IncrementAsync($"key-{index}", 60));

    Assert.Equal(capacity, results.Count(result => !result.IsLimited));
    Assert.Equal(capacity, store.TrackedKeyCount);
    Assert.All(results.Where(result => result.IsLimited), result => Assert.Equal(60, result.RetryAfterSeconds));
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task ParallelRequestsShareTheSameWindow(bool afterExpiry)
  {
    const int maxAttempts = 5;
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 1, maxAttempts: maxAttempts);

    if (afterExpiry)
    {
      for (var attempt = 0; attempt < maxAttempts; attempt++)
      {
        await store.IncrementAsync("shared", 60);
      }
      clock.Advance(TimeSpan.FromSeconds(60));
    }

    var results = await RunTogether(256, _ => store.IncrementAsync("shared", 60));

    Assert.Equal(maxAttempts, results.Count(result => !result.IsLimited));
    Assert.All(results.Where(result => result.IsLimited), result => Assert.Equal(60, result.RetryAfterSeconds));
  }

  [Fact]
  public async Task FixedWindowKeepsItsStartAndOpensAgainAtExpiry()
  {
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 2, maxAttempts: 2);

    Assert.Equal(new RateLimitResult(false, 0), await store.IncrementAsync("shared", 10));
    clock.Advance(TimeSpan.FromSeconds(7));
    Assert.Equal(new RateLimitResult(false, 0), await store.IncrementAsync("shared", 10));
    clock.Advance(TimeSpan.FromMilliseconds(2_900));
    Assert.Equal(new RateLimitResult(true, 1), await store.IncrementAsync("shared", 10));
    clock.Advance(TimeSpan.FromMilliseconds(100));
    Assert.Equal(new RateLimitResult(false, 0), await store.IncrementAsync("shared", 10));
  }

  [Theory]
  [InlineData(2, 5)]
  [InlineData(5, 2)]
  public async Task ChangingWindowLengthResetsTheCounterAndReschedulesExpiration(int originalSeconds, int newSeconds)
  {
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 1);
    await store.IncrementAsync("shared", originalSeconds);

    Assert.False((await store.IncrementAsync("shared", newSeconds)).IsLimited);
    Assert.Equal(new RateLimitResult(true, newSeconds), await store.IncrementAsync("shared", newSeconds));
    Assert.Equal(new RateLimitResult(true, newSeconds), await store.IncrementAsync("new-key", 60));

    clock.Advance(TimeSpan.FromSeconds(newSeconds));

    Assert.False((await store.IncrementAsync("new-key", 60)).IsLimited);
  }

  [Fact]
  public async Task ReschedulingAWindowUpdatesTheEarliestExpirationAmongOtherKeys()
  {
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 3);
    await store.IncrementAsync("first", 3);
    await store.IncrementAsync("middle", 9);
    await store.IncrementAsync("last", 12);

    Assert.False((await store.IncrementAsync("last", 2)).IsLimited);
    Assert.Equal(new RateLimitResult(true, 2), await store.IncrementAsync("new", 60));
    Assert.False((await store.IncrementAsync("last", 15)).IsLimited);
    Assert.Equal(new RateLimitResult(true, 3), await store.IncrementAsync("new", 60));

    clock.Advance(TimeSpan.FromSeconds(3));

    Assert.False((await store.IncrementAsync("new", 60)).IsLimited);
    Assert.Equal(new RateLimitResult(true, 6), await store.IncrementAsync("middle", 9));
    Assert.Equal(new RateLimitResult(true, 12), await store.IncrementAsync("last", 15));
    Assert.Equal(3, store.TrackedKeyCount);
  }

  [Fact]
  public async Task CanceledRequestDoesNotConsumeCapacity()
  {
    var store = CreateStore(new TestClock(), capacity: 1);
    var canceled = new CancellationToken(canceled: true);

    await Assert.ThrowsAsync<OperationCanceledException>(() => store.IncrementAsync("canceled", 60, canceled));

    Assert.False((await store.IncrementAsync("active", 60)).IsLimited);
  }

  [Fact]
  public async Task CancellationDuringAdmissionLeavesCapacityAndExpirationConsistent()
  {
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 1);
    using var cancellation = new CancellationTokenSource();
    clock.BeforeNextRead(cancellation.Cancel);

    await Assert.ThrowsAsync<OperationCanceledException>(() => store.IncrementAsync("canceled", 1, cancellation.Token));

    Assert.Equal(0, store.TrackedKeyCount);
    Assert.False((await store.IncrementAsync("active", 60)).IsLimited);
    Assert.Equal(new RateLimitResult(true, 60), await store.IncrementAsync("new", 1));
    Assert.Equal(1, store.TrackedKeyCount);
  }

  [Fact]
  public void AttemptCountStaysAtIntMaxValueAfterTheLastAllowedAttempt()
  {
    var entry = new Entry(60, DateTimeOffset.UnixEpoch) { Count = int.MaxValue - 1 };

    Assert.True(entry.TryCountAttempt(int.MaxValue));
    Assert.False(entry.TryCountAttempt(int.MaxValue));
    Assert.False(entry.TryCountAttempt(int.MaxValue));
    Assert.Equal(int.MaxValue, entry.Count);
  }

  [Fact]
  public async Task LargeExpirationBacklogIsDrainedAcrossRequests()
  {
    const int expired = 200;
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: expired + 1);
    await store.IncrementAsync("active", 60);
    for (var index = 0; index < expired; index++)
    {
      await store.IncrementAsync($"short-{index}", 1);
    }

    clock.Advance(TimeSpan.FromSeconds(1));

    Assert.False((await store.IncrementAsync("arriving", 60)).IsLimited);
    Assert.InRange(store.TrackedKeyCount, 3, expired + 1);
    for (var index = 0; index < expired && store.TrackedKeyCount > 2; index++)
    {
      Assert.Equal(new RateLimitResult(true, 59), await store.IncrementAsync("active", 60));
    }

    Assert.Equal(2, store.TrackedKeyCount);
    Assert.Equal(new RateLimitResult(true, 60), await store.IncrementAsync("arriving", 60));
  }

  [Fact]
  public async Task WaitingRequestUsesTheNewWindowAfterItsOldEntryIsRemoved()
  {
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 2);
    await store.IncrementAsync("returning", 1);
    using var resume = new ManualResetEventSlim();
    var sampled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var timeout = TimeSpan.FromSeconds(10);
    clock.BeforeNextRead(() =>
    {
      sampled.SetResult();
      if (!resume.Wait(timeout))
      {
        throw new TimeoutException("The paused counter update did not resume.");
      }
    });

    var waiting = Task.Run(() => store.IncrementAsync("returning", 1));
    try
    {
      await sampled.Task.WaitAsync(timeout);
      clock.Advance(TimeSpan.FromSeconds(1));
      Assert.False((await Task.Run(() => store.IncrementAsync("arriving", 60)).WaitAsync(timeout)).IsLimited);
      Assert.False((await Task.Run(() => store.IncrementAsync("returning", 1)).WaitAsync(timeout)).IsLimited);
    }
    finally
    {
      resume.Set();
    }

    Assert.Equal(new RateLimitResult(true, 1), await waiting.WaitAsync(timeout));
    Assert.Equal(2, store.TrackedKeyCount);
  }

  [Fact]
  public async Task ActiveCounterCanProgressWhileAdmissionIsBusy()
  {
    var clock = new TestClock();
    var store = CreateStore(clock, capacity: 2, maxAttempts: 2);
    await store.IncrementAsync("short", 1);
    await store.IncrementAsync("active", 60);
    clock.Advance(TimeSpan.FromSeconds(1));

    using var resume = new ManualResetEventSlim();
    var admissionStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var timeout = TimeSpan.FromSeconds(10);
    clock.BeforeNextRead(() =>
    {
      admissionStarted.SetResult();
      if (!resume.Wait(timeout))
      {
        throw new TimeoutException("The paused admission did not resume.");
      }
    });

    var admission = Task.Run(() => store.IncrementAsync("arriving", 60));
    try
    {
      await admissionStarted.Task.WaitAsync(timeout);
      Assert.False((await Task.Run(() => store.IncrementAsync("active", 60)).WaitAsync(timeout)).IsLimited);
    }
    finally
    {
      resume.Set();
    }

    Assert.False((await admission.WaitAsync(timeout)).IsLimited);
    Assert.Equal(new RateLimitResult(true, 59), await store.IncrementAsync("active", 60));
  }

  private static InMemoryRateLimitStore CreateStore(TestClock clock, int capacity, int maxAttempts = 1) =>
    new(CreateOptions(maxAttempts), clock, capacity);

  private static IOptions<SpamDefenseOptions> CreateOptions(int maxAttempts) =>
    Microsoft.Extensions.Options.Options.Create(new SpamDefenseOptions { MaxAttempts = maxAttempts });

  private static Task<RateLimitResult[]> RunTogether(int count, Func<int, Task<RateLimitResult>> increment)
  {
    var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var requests = Enumerable.Range(0, count).Select(async index =>
    {
      await start.Task.ConfigureAwait(false);
      return await increment(index);
    }).ToArray();

    start.SetResult();
    return Task.WhenAll(requests);
  }

  private sealed class TestClock : TimeProvider
  {
    private long _utcTicks = DateTimeOffset.UnixEpoch.UtcTicks;
    private Action? _beforeNextRead;

    public override DateTimeOffset GetUtcNow()
    {
      var now = new DateTimeOffset(Volatile.Read(ref _utcTicks), TimeSpan.Zero);
      Interlocked.Exchange(ref _beforeNextRead, null)?.Invoke();
      return now;
    }

    public void Advance(TimeSpan duration) => Interlocked.Add(ref _utcTicks, duration.Ticks);

    public void BeforeNextRead(Action action) => Interlocked.Exchange(ref _beforeNextRead, action);
  }
}
