using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Options;
using RateLimitPerformance.Baselines;
using RecaptchaSpamDefense.Core.Infrastructure.Spam;
using RecaptchaSpamDefense.Core.Options;

var repetitions = int.Parse(args[0]);
var workers = int.Parse(args[1]);
var options = Options.Create(new SpamDefenseOptions { MaxAttempts = int.MaxValue });
(string Name, Func<IRateLimitStore> Create)[] versions =
[
  ("original", () => new OriginalStore(options)),
  ("etap1", () => new Etap1Store(options)),
  ("etap1.1", () => new InMemoryRateLimitStore(options))
];

var activeKeys = Keys("active", workers * 64, 120);
var newKeys = Keys("entry", 8_000, 120);
var expiringKeys = Keys("short", 8_000, 1);
var expiryDelay = TimeSpan.FromMilliseconds(1100);
var scenarios = new[]
{
  new Workload("parallel-active", activeKeys,
    Enumerable.Range(0, 160_000).Select(i => activeKeys[i % activeKeys.Length]).ToArray()),
  new Workload("parallel-admission", [], newKeys),
  new Workload("mixed-keys", activeKeys,
    Enumerable.Range(0, 136_000).Select(i => i % 17 == 0 ? newKeys[i / 17] : activeKeys[i % activeKeys.Length]).ToArray()),
  new Workload("mass-expiry", expiringKeys, Keys("following", workers * 8, 120), expiryDelay),
  // 125 admissions can drain 8,000 expired keys when each reclaims up to 64.
  new Workload("full-expiry-drain", expiringKeys, Keys("drain", 128, 120), expiryDelay, VerifyDrain: true),
  new Workload("window-changes", newKeys,
    Enumerable.Range(0, workers * 200).Select(i =>
      new Request(newKeys[^(i % workers + 1)].Key, i / workers % 2 == 0 ? 121 : 120)).ToArray())
};

Console.WriteLine(FormattableString.Invariant(
  $"runtime={RuntimeInformation.FrameworkDescription} os={RuntimeInformation.OSDescription} cpu_count={Environment.ProcessorCount} arch={RuntimeInformation.ProcessArchitecture} workers={workers} repetitions={repetitions} timer_hz={Stopwatch.Frequency} tiered_compilation=false"));
Console.WriteLine("scenario,version,ops_per_second,p50_us,p95_us,p99_us,requests_per_sample,min_expired_remaining,max_expired_remaining");

foreach (var version in versions)
{
  var store = version.Create();
  foreach (var request in Keys("warmup", 1024, 120))
  {
    Increment(store, request);
    Increment(store, request with { WindowSeconds = 121 });
    Increment(store, request with { WindowSeconds = 121 });
  }
}

foreach (var scenario in scenarios)
{
  var results = versions.Select(_ => new Measurement[repetitions]).ToArray();
  for (var sample = 0; sample < repetitions; sample++)
  {
    for (var offset = 0; offset < versions.Length; offset++)
    {
      var index = (sample + offset) % versions.Length;
      results[index][sample] = Measure(versions[index].Create(), scenario, workers);
    }
  }

  for (var index = 0; index < versions.Length; index++)
  {
    var samples = results[index];
    var throughput = Median(samples.Select(m => m.Throughput));
    var p50 = Median(samples.Select(m => m.P50));
    var p95 = Median(samples.Select(m => m.P95));
    var p99 = Median(samples.Select(m => m.P99));
    var minRemaining = samples.Min(m => m.ExpiredEntriesRemaining);
    var maxRemaining = samples.Max(m => m.ExpiredEntriesRemaining);
    Console.WriteLine(FormattableString.Invariant(
      $"{scenario.Name},{versions[index].Name},{throughput:F0},{p50:F3},{p95:F3},{p99:F3},{scenario.Requests.Length},{minRemaining},{maxRemaining}"));
  }
}

static Request[] Keys(string prefix, int count, int windowSeconds) =>
  Enumerable.Range(0, count).Select(i => new Request($"{prefix}-{i:D6}-synthetic", windowSeconds)).ToArray();

static void Increment(IRateLimitStore store, Request request)
{
  if (store.IncrementAsync(request.Key, request.WindowSeconds).GetAwaiter().GetResult().IsLimited)
  {
    throw new InvalidOperationException("The benchmark expects these requests to stay within their rate limits.");
  }
}

static Measurement Measure(IRateLimitStore store, Workload workload, int workerCount)
{
  foreach (var request in workload.Seed)
  {
    Increment(store, request);
  }

  var measuresExpiry = workload.SeedExpirationDelay > TimeSpan.Zero;
  if (measuresExpiry && CountTrackedKeys(store) != workload.Seed.Length)
  {
    throw new InvalidOperationException("Some seeded windows expired while populating the store.");
  }

  var latencies = new long[workload.Requests.Length];
  using var ready = new CountdownEvent(workerCount);
  using var start = new ManualResetEventSlim();
  var workers = new Task[workerCount];
  for (var worker = 0; worker < workerCount; worker++)
  {
    var lane = worker;
    workers[worker] = Task.Factory.StartNew(() =>
    {
      ready.Signal();
      start.Wait();
      for (var index = lane; index < workload.Requests.Length; index += workerCount)
      {
        var call = Stopwatch.GetTimestamp();
        Increment(store, workload.Requests[index]);
        latencies[index] = Stopwatch.GetTimestamp() - call;
      }
    }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
  }

  ready.Wait();
  if (measuresExpiry)
  {
    Thread.Sleep(workload.SeedExpirationDelay);
  }

  var started = Stopwatch.GetTimestamp();
  start.Set();
  Task.WaitAll(workers);
  var elapsed = Stopwatch.GetElapsedTime(started);

  // Both expiry workloads admit distinct new keys. Subtract them to count only the old keys.
  int? expiredEntriesRemaining = measuresExpiry ? CountTrackedKeys(store) - workload.Requests.Length : null;
  if (workload.VerifyDrain && expiredEntriesRemaining != (store is OriginalStore ? workload.Seed.Length : 0))
  {
    throw new InvalidOperationException("The expiry workload ended with an unexpected number of old keys.");
  }

  Array.Sort(latencies);
  return new(latencies.Length / elapsed.TotalSeconds,
    Percentile(latencies, 0.50), Percentile(latencies, 0.95), Percentile(latencies, 0.99), expiredEntriesRemaining);
}

static int CountTrackedKeys(IRateLimitStore store)
{
  // Inspect each version outside the timed interval so the benchmark needs no public diagnostics API.
  var field = store.GetType().GetField("_entries", BindingFlags.Instance | BindingFlags.NonPublic);
  if (field?.GetValue(store) is ICollection entries)
  {
    return entries.Count;
  }

  throw new InvalidOperationException("The benchmark requires access to the tracked entries.");
}

static double Percentile(long[] sorted, double percentile) =>
  sorted[(int)Math.Ceiling(percentile * sorted.Length) - 1] * (1_000_000.0 / Stopwatch.Frequency);

static double Median(IEnumerable<double> numbers)
{
  var sorted = numbers.Order().ToArray();
  return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
}

internal readonly record struct Request(string Key, int WindowSeconds);

internal sealed record Workload(string Name, Request[] Seed, Request[] Requests,
  TimeSpan SeedExpirationDelay = default, bool VerifyDrain = false);

internal readonly record struct Measurement(double Throughput, double P50, double P95, double P99,
  int? ExpiredEntriesRemaining);
