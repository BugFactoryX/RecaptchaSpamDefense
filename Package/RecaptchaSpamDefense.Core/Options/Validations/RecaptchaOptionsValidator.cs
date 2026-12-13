namespace RecaptchaSpamDefense.Core.Options.Validations;

internal sealed class RecaptchaOptionsValidator : IValidateOptions<RecaptchaSettings>
{
  public ValidateOptionsResult Validate(string? name, RecaptchaSettings options)
  {
    if (name is not (RecaptchaSettings.Named.V2 or RecaptchaSettings.Named.V3))
    {
      return ValidateOptionsResult.Skip;
    }

    if (!options.Enabled)
    {
      return ValidateOptionsResult.Success;
    }

    var errors = new List<string>();
    var path = $"RecaptchaSettings:{name}";
    if (!string.Equals(options.VersionName, name, StringComparison.OrdinalIgnoreCase))
    {
      errors.Add($"{path}:VersionName must match the named version {name}.");
    }
    if (string.IsNullOrWhiteSpace(options.Keys?.SiteKey))
    {
      errors.Add($"{path}:Keys:SiteKey is required.");
    }
    if (string.IsNullOrWhiteSpace(options.Keys?.SecretKey))
    {
      errors.Add($"{path}:Keys:SecretKey is required.");
    }
    if (options.Validations is null)
    {
      errors.Add($"{path}:Validations is required.");
    }
    else
    {
      if (options.Validations.ValidateHostname && string.IsNullOrWhiteSpace(options.Validations.ExpectedHostname))
      {
        errors.Add($"{path}:Validations:ExpectedHostname is required when hostname validation is enabled.");
      }
      if (name == RecaptchaSettings.Named.V3)
      {
        var score = options.Validations.ScoreThreshold;
        if (!double.IsFinite(score) || score < 0 || score > 1)
        {
          errors.Add($"{path}:Validations:ScoreThreshold must be between 0 and 1.");
        }
        var action = options.Validations.ExpectedAction;
        if (string.IsNullOrWhiteSpace(action) || action.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_' && c != '/'))
        {
          errors.Add($"{path}:Validations:ExpectedAction must contain only letters, numbers, underscores or slashes.");
        }
      }
    }
    return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
  }
}
