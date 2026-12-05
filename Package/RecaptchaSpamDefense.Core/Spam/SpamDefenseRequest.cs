namespace RecaptchaSpamDefense.Core.Spam;

public sealed record SpamDefenseRequest(string? Email,
  string? RemoteIp,
  string? Honeypot,
  string? RecaptchaToken)
{
  /// <summary>Chosen by the server endpoint, never bound from an untrusted form.</summary>
  public RecaptchaVersion Version { get; init; } = RecaptchaVersion.Default;
  public string? Action { get; init; }
}
