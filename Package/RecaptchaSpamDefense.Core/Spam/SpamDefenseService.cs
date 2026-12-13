using System.Globalization;

namespace RecaptchaSpamDefense.Core.Spam;

public class SpamDefenseService(IRateLimitStore _rateLimitStore,
    IRecaptchaVerifier _recaptchaVerifier,
    IOptions<SpamDefenseOptions> _spamOptions) : ISpamDefenseService
{
  public async Task<SpamDefenseResult> EvaluateAsync(SpamDefenseRequest request,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(request);
    var spamOptions = _spamOptions.Value;

    var ip = (request.RemoteIp ?? string.Empty).Trim();
    var email = (request.Email ?? string.Empty).Trim();

    if (string.IsNullOrWhiteSpace(ip))
    {
      return new SpamDefenseResult(
        Decision: SpamDecision.Block(SpamReason.InvalidRequest, "Missing remote IP."));
    }

    if (!string.IsNullOrWhiteSpace(request.Honeypot))
    {
      return new SpamDefenseResult(
        Decision: SpamDecision.Block(SpamReason.HoneypotTriggered, "Request blocked."));
    }

    var rateLimitKey = BuildRateLimitKey(ip, email, spamOptions.UseEmailInRateLimitKey);
    var rateLimit = await _rateLimitStore.IncrementAsync(
      key: rateLimitKey,
      windowSeconds: spamOptions.WindowSeconds,
      cancellationToken: cancellationToken);

    if (rateLimit.IsLimited)
    {
      return new SpamDefenseResult(
        Decision: SpamDecision.Block(
          SpamReason.RateLimited,
          "Too many attempts. Please try again later.",
          retryAfterSeconds: rateLimit.RetryAfterSeconds));
    }

    var token = (request.RecaptchaToken ?? string.Empty).Trim();
    if (spamOptions.RequireRecaptchaToken && string.IsNullOrWhiteSpace(token))
    {
      return new SpamDefenseResult(
        Decision: SpamDecision.Block(SpamReason.RecaptchaTokenMissing, "reCAPTCHA token is missing."));
    }

    if (string.IsNullOrWhiteSpace(token))
    {
      return new SpamDefenseResult(
        Decision: SpamDecision.Allow("Request accepted."));
    }

    var recaptchaRequest = new RecaptchaVerificationRequest(
      Token: token,
      RemoteIp: ip,
      Version: request.Version,
      Action: request.Action);

    var recaptchaResult = await _recaptchaVerifier.VerifyAsync(recaptchaRequest, cancellationToken);

    if (!recaptchaResult.IsSuccess)
    {
      return new SpamDefenseResult(
        Decision: SpamDecision.Block(GetFailureReason(recaptchaResult), "reCAPTCHA verification failed."),
        Recaptcha: recaptchaResult);
    }

    return new SpamDefenseResult(
      Decision: SpamDecision.Allow("Request accepted."),
      Recaptcha: recaptchaResult);
  }

  private static string BuildRateLimitKey(string ip, string email, bool includeEmail)
  {
    if (!includeEmail || string.IsNullOrWhiteSpace(email))
    {
      return $"contact:{ip}";
    }

    return string.Create(CultureInfo.InvariantCulture, $"contact-email:{ip.Length}:{ip}:{email.ToLowerInvariant()}");
  }

  private static SpamReason GetFailureReason(RecaptchaVerificationResult result)
  {
    if (result.ErrorCodes?.Contains("action-mismatch") == true)
    {
      return SpamReason.RecaptchaActionMismatch;
    }

    if (result.ErrorCodes?.Contains("low-score") == true)
    {
      return SpamReason.RecaptchaLowScore;
    }

    return SpamReason.RecaptchaVerifyFailed;
  }
}
