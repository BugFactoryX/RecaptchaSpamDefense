namespace RecaptchaSpamDefense.Core.Options;

/// <summary>Selection policy only. Keys remain in named V2/V3 options.</summary>
public sealed class RecaptchaDefaults
{
  public RecaptchaVersion DefaultVersion { get; set; } = RecaptchaVersion.V3;
}
