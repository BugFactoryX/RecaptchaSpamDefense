# Rate-limit capacity and verification

`SpamDefense:RateLimitCapacity` limits tracked keys **per in-memory store instance**. `AddRecaptcha` registers one store per root service provider by default. The setting accepts a positive integer and defaults to **10,000**. The host can set it in existing configuration or through `SpamDefense__RateLimitCapacity`.

The capacity setting counts entries. Their memory cost in bytes depends on key length and collection overhead. Integrating applications must bound the length of inputs used in the key before calling Core. The MVC demo takes the IP from the connection and limits e-mail to 254 characters. [MVC form model](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/Models/RecaptchaDemoModel.cs)

When all slots hold active counters, the store rejects an untracked key and the MVC demo returns HTTP 429 before calling Google. For a capacity rejection, `Retry-After` gives the time in seconds until the earliest tracked expiration. A request that exceeds an active key's quota gets the remaining time in that key's window. The header is a retry hint. Reclaimed slots remain available to competing requests. Each request reclaims at most 64 expired entries. Idle entries are reclaimed when requests resume. Updates to unrelated active counters can continue during a cleanup batch.

When integrating the composite service, handle `SpamReason.RateLimited` before the generic form failure. Return HTTP `429` and use `RetryAfterSeconds` for the `Retry-After` header when available. See the [backend example](../README.md#usage) or the [demo controller](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/Controllers/RecaptchaController.cs).

## Key modes and upgrades

`UseEmailInRateLimitKey=false` shares a window among requests with the same connection IP. With it enabled, each IP and normalized e-mail pair gets its own window. The service trims leading and trailing whitespace and uses invariant lowercase for e-mail. A missing or blank e-mail uses the IP-only key. E-mail comes from form input, so the composite mode can have more active keys. Enrollment precedes Google verification in either mode.

ETAP 1.2 retains the `contact:<ip>` format for IP-only keys. Composite keys use their own prefix and encode the IP length in UTF-16 code units before the IP and normalized e-mail. Custom stores receive a string key, the window in seconds and a cancellation token. Treat the key as an opaque identifier, retain it in full, and use ordinal equality for parity with the in-memory store. Check any integration that parses, reconstructs, or restricts the length of existing keys before upgrading. [Store interface](../Package/RecaptchaSpamDefense.Core/Infrastructure/Spam/IRateLimitStore.cs)

The built-in store starts with empty counters on process restart. Persistent or shared stores treat the old and new composite keys as separate counters, including during a mixed-version rollout. Let legacy counters expire under their existing retention policy and coordinate cutover if callers must share a quota. Migrating a legacy composite key requires the original IP and e-mail values to recover the field boundary unambiguously.

## Deployment decision

The following checks apply to production deployment decisions. Local development and unrelated library changes can proceed under the documented defaults.

The 10,000 default is a compatibility choice. Size each instance for the peak number of distinct keys active across the configured window, available process memory, and the acceptable 429 and tail-latency budgets. Include concurrency across instances and the key lengths accepted by the host. A finite pool with retained active counters may reject a legitimate new key at capacity. The production traffic profile and an accepted saturation policy are prerequisites for signing off on availability.

The demo reads `HttpContext.Connection.RemoteIpAddress`. The integrating host owns the trusted client-IP source. Behind a proxy, configure forwarding before rate limiting and verify the trusted proxy addresses and hop count against the deployment topology. Admission policy, trusted identity, and Google request limits must be evaluated together before approving a material change to the spam policy. [Microsoft · proxy and forwarded headers](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0) · [HARD-02](../AGENTS.md#hard-rules)

## Reproduce the Release comparison

Run from the repository root with a .NET SDK that supports `net10.0` and PowerShell installed.

```powershell
pwsh -File Tests/RateLimit.Performance/Measure.ps1 -Workers 8 -Repetitions 15
```

The harness builds in a temporary directory, prints its path, and emits CSV results. `-OutputDirectory` selects an existing directory for the output and `-PackageSource` accepts a local NuGet source for offline builds. The original implementation and the entry type for both historical versions come from commit `eeca549973aebe550efa2190351660655019601e`. The [ETAP 1 fixture](../Tests/RateLimit.Performance/Etap1Store.cs.txt) preserves the reviewed working-tree implementation. The harness compiles the historical versions under a benchmark namespace and references the current Core project.

The mixed scenario interleaves 128,000 requests for active keys and 8,000 admissions. The two expiry scenarios start with 8,000 expired keys and measure the first burst and a 128-admission run. At 64 removals per admission, 125 admissions suffice to drain the current store in this setup. The benchmark checks the retained key count outside the timed interval, reports its range across repetitions, and verifies complete removal for both bounded stores. The original implementation retains the expired keys. The existing active-only, admission-only, and window-change scenarios remain available.

The harness uses synthetic in-process requests and rotates the version order. It reports the median throughput and the median per-repetition P50, P95 and P99 in microseconds. It also reports the request count per repetition. With eight workers, nearest-rank P99 is the slowest of 64 calls in the first burst and the second slowest of 128 in the drain run. Repeat measurements characterize the synthetic workloads. Deployment tail-latency targets call for representative traffic and more independent expiry cycles. [Benchmark program](../Tests/RateLimit.Performance/Program.cs)
