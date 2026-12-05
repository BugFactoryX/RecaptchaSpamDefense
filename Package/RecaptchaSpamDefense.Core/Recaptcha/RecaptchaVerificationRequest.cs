namespace RecaptchaSpamDefense.Core.Recaptcha;

public sealed record RecaptchaVerificationRequest(
  string? Token,
  string? RemoteIp,
  RecaptchaVersion Version = RecaptchaVersion.Default,
  string? Action = null
);
