namespace RecaptchaSpamDefense.Core.Options.Validations;

internal class SpamDefenseOptionsValidator : IValidateOptions<SpamDefenseOptions>
{
  public ValidateOptionsResult Validate(string? name, SpamDefenseOptions options)
  {
    if (options is null)
    {
      return ValidateOptionsResult.Fail("SpamDefense options are missing.");
    }

    if (options.MaxAttempts <= 0)
    {
      return ValidateOptionsResult.Fail("SpamDefense.MaxAttempts must be greater than 0.");
    }

    if (options.WindowSeconds <= 0)
    {
      return ValidateOptionsResult.Fail("SpamDefense.WindowSeconds must be greater than 0.");
    }

    if (options.RateLimitCapacity <= 0)
    {
      return ValidateOptionsResult.Fail("SpamDefense.RateLimitCapacity must be greater than 0.");
    }

    return ValidateOptionsResult.Success;
  }
}
