namespace RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;

public sealed class RecaptchaVerifyResponse
{
  [JsonPropertyName("success")]
  [JsonRequired]
  public bool Success { get; init; }

  // v3 only
  [JsonPropertyName("score")]
  public double? Score { get; init; }

  // v3 only
  [JsonPropertyName("action")]
  public string? Action { get; init; }

  [JsonPropertyName("challenge_ts")]
  public DateTimeOffset? ChallengeTs { get; init; }

  [JsonPropertyName("hostname")]
  public string? Hostname { get; init; }

  [JsonPropertyName("error-codes")]
  public string[]? ErrorCodes { get; init; }
}
