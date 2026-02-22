namespace RecaptchaSpamDefense.Core.Domain;

public sealed record SpamDecision(
  bool IsAllowed,
  SpamReason Reason,
  string? Message = null,
  int? RetryAfterSeconds = null)
{
  public static SpamDecision Allow(string? message = null) => new(true, SpamReason.None, message);

  public static SpamDecision Block(SpamReason reason, string? message = null, int? retryAfterSeconds = null)
    => new(false, reason, message, retryAfterSeconds);
}
