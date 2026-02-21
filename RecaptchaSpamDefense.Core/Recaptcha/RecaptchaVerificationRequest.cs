namespace RecaptchaSpamDefense.Core.Recaptcha;

public sealed record RecaptchaVerificationRequest(
  string? Token,
  string? RemoteIp,
  RecaptchaVersion Version,
  string? Action = null
);