  namespace RecaptchaSpamDefense.Core.Options;

  public sealed class SpamDefenseOptions
  {
    public const string SectionName = "SpamDefense";
    public int MaxAttempts { get; init; }
    public int WindowSeconds { get; init; }
    public bool UseEmailInRateLimitKey { get; init; }
    public bool RequireRecaptchaToken { get; init; }
  }
