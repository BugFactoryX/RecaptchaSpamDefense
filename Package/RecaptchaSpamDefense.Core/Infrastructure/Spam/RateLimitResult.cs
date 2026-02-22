namespace RecaptchaSpamDefense.Core.Infrastructure.Spam;

public sealed record RateLimitResult(bool IsLimited,
  int RetryAfterSeconds
);