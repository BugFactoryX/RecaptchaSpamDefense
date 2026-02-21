namespace RecaptchaSpamDefense.Core.Options.Validations;

internal sealed class RecaptchaOptionsValidator : IValidateOptions<RecaptchaOptions>
{
  public ValidateOptionsResult Validate(string? name, RecaptchaOptions options)
  {
    if (options is null)
      return ValidateOptionsResult.Fail("Recaptcha options are missing.");

    if (options.ScoreThreshold is < 0.0 or > 1.0)
      return ValidateOptionsResult.Fail("Recaptcha.ScoreThreshold must be between 0.0 and 1.0.");

    var version = (options.Version ?? string.Empty).Trim();

    if (version.Equals("V2", StringComparison.OrdinalIgnoreCase))
    {
      if (string.IsNullOrWhiteSpace(options.SiteKeyV2))
        return ValidateOptionsResult.Fail("Recaptcha.SiteKeyV2 is required when Recaptcha.Version is V2.");

      if (string.IsNullOrWhiteSpace(options.SecretKeyV2))
        return ValidateOptionsResult.Fail("Recaptcha.SecretKeyV2 is required when Recaptcha.Version is V2.");

      return ValidateOptionsResult.Success;
    }

    if (version.Equals("V3", StringComparison.OrdinalIgnoreCase))
    {
      if (string.IsNullOrWhiteSpace(options.SiteKeyV3))
        return ValidateOptionsResult.Fail("Recaptcha.SiteKeyV3 is required when Recaptcha.Version is V3.");

      if (string.IsNullOrWhiteSpace(options.SecretKeyV3))
        return ValidateOptionsResult.Fail("Recaptcha.SecretKeyV3 is required when Recaptcha.Version is V3.");

      if (string.IsNullOrWhiteSpace(options.ExpectedAction))
        return ValidateOptionsResult.Fail("Recaptcha.ExpectedAction is required when Recaptcha.Version is V3.");

      if (options.ValidateHostname && string.IsNullOrWhiteSpace(options.ExpectedHostname))
        return ValidateOptionsResult.Fail("Recaptcha.ExpectedHostname must be set when Recaptcha.ValidateHostname is true.");

      return ValidateOptionsResult.Success;
    }

    return ValidateOptionsResult.Fail("Recaptcha.Version must be either 'V2' or 'V3'.");
  }
}
