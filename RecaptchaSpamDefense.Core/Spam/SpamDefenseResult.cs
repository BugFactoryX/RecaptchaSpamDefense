
namespace RecaptchaSpamDefense.Core.Spam;

public sealed record SpamDefenseResult(
  SpamDecision Decision,
  RecaptchaVerificationResult? Recaptcha = null
);