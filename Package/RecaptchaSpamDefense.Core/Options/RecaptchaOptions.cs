namespace RecaptchaSpamDefense.Core.Options;

public sealed class RecaptchaOptions
{
  public const string SectionName = "Recaptcha";
  public string Version { get; init; } = string.Empty;
  public string SiteKeyV2 { get; init; } = string.Empty;
  public string SecretKeyV2 { get; init; } = string.Empty;
  public string SiteKeyV3 { get; init; } = string.Empty;
  public string SecretKeyV3 { get; init; } = string.Empty;
  public double ScoreThreshold { get; init; }
  public string ExpectedAction { get; init; } = string.Empty;
  public bool ValidateHostname { get; init; }
  public string? ExpectedHostname { get; init; }
}