namespace RecaptchaSpamDefense.Core.Recaptcha;

public sealed record RecaptchaVerificationResult(bool IsSuccess,
  double? Score,
  string? Action,
  string? Hostname,
  IReadOnlyCollection<string>? ErrorCodes
)
{
  public static RecaptchaVerificationResult Success(double? score,
    string? action,
    string? hostname)
    => new(true, score, action, hostname, Array.Empty<string>());

  public static RecaptchaVerificationResult Failure(params string[] errors)
    => new(false, null, null, null, errors);
}
