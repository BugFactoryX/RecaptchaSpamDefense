namespace RecaptchaSpamDefense.Core.Options;

/// <summary>Resolves a server-selected version and its validated named settings.</summary>
public sealed class RecaptchaSettingsProvider(
  IOptionsMonitor<RecaptchaSettings> settings,
  IOptionsMonitor<RecaptchaDefaults> defaults)
{
  public RecaptchaVersion ResolveVersion(RecaptchaVersion version = RecaptchaVersion.Default)
  {
    var selected = version == RecaptchaVersion.Default ? defaults.CurrentValue.DefaultVersion : version;
    if (selected is not (RecaptchaVersion.V2 or RecaptchaVersion.V3))
    {
      throw new ArgumentOutOfRangeException(nameof(version), "Expected V2, V3, or the configured default.");
    }

    return selected;
  }

  public RecaptchaSettings GetSettings(RecaptchaVersion version = RecaptchaVersion.Default)
  {
    var selected = ResolveVersion(version);
    var options = settings.Get(selected.ToString());
    if (!options.Enabled)
    {
      throw new OptionsValidationException(selected.ToString(), typeof(RecaptchaSettings),
        new[] { $"RecaptchaSettings:{selected} is missing or disabled. Configure and enable {selected} before using it." });
    }

    return options;
  }
}
