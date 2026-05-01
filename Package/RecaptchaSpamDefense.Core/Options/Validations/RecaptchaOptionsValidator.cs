namespace RecaptchaSpamDefense.Core.Options.Validations;

internal sealed class RecaptchaOptionsValidator : IValidateOptions<RecaptchaSettings>
{
  public ValidateOptionsResult Validate(string? name, RecaptchaSettings options)
  {
    if (options is null)
      return ValidateOptionsResult.Fail("Recaptcha settings are missing.");

    if (options.Validations.ScoreThreshold < 0.0 || options.Validations.ScoreThreshold > 1.0)
      return ValidateOptionsResult.Fail("Recaptcha.Validations.ScoreThreshold must be between 0.0 and 1.0.");

    var version = (options.VersionName ?? string.Empty).Trim();

    if (version.Equals(RecaptchaVersion.V2.ToString(), StringComparison.OrdinalIgnoreCase))
    {
      if (string.IsNullOrWhiteSpace(options.Keys.SiteKey))
        return ValidateOptionsResult.Fail("Recaptcha.Keys.SiteKey is required when Recaptcha.VersionName is V2.");

      if (string.IsNullOrWhiteSpace(options.Keys.SecretKey))
        return ValidateOptionsResult.Fail("Recaptcha.Keys.SecretKey is required when Recaptcha.VersionName is V2.");

      return ValidateOptionsResult.Success;
    }

    if (version.Equals(RecaptchaVersion.V3.ToString(), StringComparison.OrdinalIgnoreCase))
    {
      if (string.IsNullOrWhiteSpace(options.Keys.SiteKey))
        return ValidateOptionsResult.Fail("Recaptcha.Keys.SiteKey is required when Recaptcha.VersionName is V3.");

      if (string.IsNullOrWhiteSpace(options.Keys.SecretKey))
        return ValidateOptionsResult.Fail("Recaptcha.Keys.SecretKey is required when Recaptcha.VersionName is V3.");

      if (string.IsNullOrWhiteSpace(options.Validations.ExpectedAction))
        return ValidateOptionsResult.Fail("Recaptcha.Validations.ExpectedAction is required when Recaptcha.VersionName is V3.");

      if (options.Validations.ValidateHostname && string.IsNullOrWhiteSpace(options.Validations.ExpectedHostname))
        return ValidateOptionsResult.Fail("Recaptcha.Validations.ExpectedHostname must be set when Recaptcha.Validations.ValidateHostname is true.");

      return ValidateOptionsResult.Success;
    }

    return ValidateOptionsResult.Fail("Recaptcha.VersionName must be either 'V2' or 'V3'.");
  }
}