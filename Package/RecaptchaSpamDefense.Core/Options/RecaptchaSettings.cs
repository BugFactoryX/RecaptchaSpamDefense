namespace RecaptchaSpamDefense.Core.Options;

public sealed class RecaptchaSettings
{
  public const string SectionName = "RecaptchaSettings";
  public bool Enabled { get; set; } = true;
  public string VersionName { get; set; } = string.Empty;
  public KeySettings Keys { get; set; } = new();
  public ValidationOptions Validations { get; set; } = new();

  public static class Named
  {
    public const string Default = "Default";
    public const string V2 = "V2";
    public const string V3 = "V3";
  }

  public sealed class KeySettings
  {
    public const string SectionName = "Keys";
    public string SiteKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
  }

  public class ValidationOptions
  {
    public const string SectionName = "Validations";
    public double ScoreThreshold { get; set; } = 0.5;
    public string ExpectedAction { get; set; } = string.Empty;
    public bool ValidateHostname { get; set; }
    public string? ExpectedHostname { get; set; }
  }
}
