namespace RecaptchaSpamDefense.Core.Spam;

public class SpamDefenseService(IRateLimitStore _rateLimitStore,
    IRecaptchaVerifier _recaptchaVerifier,
    IOptions<SpamDefenseOptions> _spamOptions,
    IOptions<RecaptchaSettings> _recaptchaOptions) : ISpamDefenseService
{
  public async Task<SpamDefenseResult> EvaluateAsync(SpamDefenseRequest request,
    CancellationToken cancellationToken = default)
  {
    var recaptchaOptions = _recaptchaOptions.Value;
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

    var version = ParseVersion(recaptchaOptions.VersionName);

    var recaptchaRequest = new RecaptchaVerificationRequest(
      Token: token,
      RemoteIp: ip,
      Version: version,
      Action: version == RecaptchaVersion.V3 ? recaptchaOptions.Validations.ExpectedAction : null);

    var recaptchaResult = await _recaptchaVerifier.VerifyAsync(recaptchaRequest, cancellationToken);

    if (!recaptchaResult.IsSuccess)
    {
      return new SpamDefenseResult(
        Decision: SpamDecision.Block(SpamReason.RecaptchaVerifyFailed, "reCAPTCHA verification failed."),
        Recaptcha: recaptchaResult);
    }

    if (version == RecaptchaVersion.V3)
    {
      if (recaptchaResult.Action is not null &&
          !string.Equals(recaptchaResult.Action, recaptchaOptions.Validations.ExpectedAction, StringComparison.Ordinal))
      {
        return new SpamDefenseResult(
          Decision: SpamDecision.Block(SpamReason.RecaptchaActionMismatch, "reCAPTCHA action mismatch."),
          Recaptcha: recaptchaResult);
      }

      var score = recaptchaResult.Score ?? 0.0;
      if (score < recaptchaOptions.Validations.ScoreThreshold)
      {
        return new SpamDefenseResult(
          Decision: SpamDecision.Block(SpamReason.RecaptchaLowScore, "Suspicious traffic detected."),
          Recaptcha: recaptchaResult);
      }
    }

    return new SpamDefenseResult(
      Decision: SpamDecision.Allow("Request accepted."),
      Recaptcha: recaptchaResult);
  }

  private static string BuildRateLimitKey(string ip, string email, bool includeEmail)
  {
    if (!includeEmail || string.IsNullOrWhiteSpace(email))
      return $"contact:{ip}";

    return $"contact:{ip}:{email.ToLowerInvariant()}";
  }

  private static RecaptchaVersion ParseVersion(string? value)
  {
    if (string.Equals(value, "V2", StringComparison.OrdinalIgnoreCase))
      return RecaptchaVersion.V2;

    return RecaptchaVersion.V3;
  }
}