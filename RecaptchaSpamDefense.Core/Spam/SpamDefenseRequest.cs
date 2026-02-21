namespace RecaptchaSpamDefense.Core.Spam;

public sealed record SpamDefenseRequest(string? Email,
  string? RemoteIp,
  string? Honeypot,
  string? RecaptchaToken);
