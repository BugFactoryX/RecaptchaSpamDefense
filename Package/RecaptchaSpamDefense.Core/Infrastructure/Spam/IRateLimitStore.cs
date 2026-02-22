namespace RecaptchaSpamDefense.Core.Infrastructure.Spam;

public interface IRateLimitStore
{
  /// <summary>
  /// Increments the counter for the given key within a fixed time window.
  /// </summary>
  /// <param name="key">Unique rate limit key (e.g. ip or ip+email).</param>
  /// <param name="windowSeconds">Window duration in seconds.</param>
  /// <param name="cancellationToken">Cancellation token.</param>
  /// <returns>
  /// A <see cref="RateLimitResult"/> describing whether the key is limited
  /// and how many seconds remain until reset.
  /// </returns>
  Task<RateLimitResult> IncrementAsync(
    string key,
    int windowSeconds,
    CancellationToken cancellationToken = default);
}