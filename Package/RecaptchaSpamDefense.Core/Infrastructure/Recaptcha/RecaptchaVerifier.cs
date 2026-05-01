namespace RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;

public sealed class RecaptchaVerifier : IRecaptchaVerifier
{
  private readonly GoogleRecaptchaClient _client;
  private readonly RecaptchaSettings _options;

  public RecaptchaVerifier(GoogleRecaptchaClient client, IOptions<RecaptchaSettings> options)
  {
    _client = client ?? throw new ArgumentNullException(nameof(client));
    _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
  }

  public async Task<RecaptchaVerificationResult> VerifyAsync(
    RecaptchaVerificationRequest request,
    CancellationToken cancellationToken = default)
  {
    if (request is null)
      throw new ArgumentNullException(nameof(request));

    var token = (request.Token ?? string.Empty).Trim();
    if (string.IsNullOrWhiteSpace(token))
    {
      return RecaptchaVerificationResult.Failure("missing-input-response");
    }

    var secret = GetSecret(request.Version);
    if (string.IsNullOrWhiteSpace(secret))
    {
      return RecaptchaVerificationResult.Failure("missing-input-secret");
    }

    RecaptchaVerifyResponse verifyResponse;
    try
    {
      verifyResponse = await _client.VerifyAsync(secret, token, request.RemoteIp, cancellationToken);
    }
    catch
    {
      return RecaptchaVerificationResult.Failure("verify-request-failed");
    }

    var errorCodes = verifyResponse.ErrorCodes ?? Array.Empty<string>();

    if (!verifyResponse.Success)
    {
      return new RecaptchaVerificationResult(
        IsSuccess: false,
        Score: verifyResponse.Score,
        Action: verifyResponse.Action,
        Hostname: verifyResponse.Hostname,
        ErrorCodes: errorCodes);
    }

    if (_options.Validations.ValidateHostname)
    {
      var expected = (_options.Validations.ExpectedHostname ?? string.Empty).Trim();
      var actual = (verifyResponse.Hostname ?? string.Empty).Trim();

      if (!string.IsNullOrWhiteSpace(expected) &&
          !string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
      {
        return RecaptchaVerificationResult.Failure("hostname-mismatch");
      }
    }

    if (request.Version == RecaptchaVersion.V3)
    {
      if (!string.IsNullOrWhiteSpace(request.Action) &&
          !string.Equals(request.Action, verifyResponse.Action, StringComparison.Ordinal))
      {
        return RecaptchaVerificationResult.Failure("action-mismatch");
      }

      var score = verifyResponse.Score ?? 0.0;
      if (score < _options.Validations.ScoreThreshold)
      {
        return new RecaptchaVerificationResult(
          IsSuccess: false,
          Score: verifyResponse.Score,
          Action: verifyResponse.Action,
          Hostname: verifyResponse.Hostname,
          ErrorCodes: new[] { "low-score" });
      }
    }

    return new RecaptchaVerificationResult(
      IsSuccess: true,
      Score: verifyResponse.Score,
      Action: verifyResponse.Action,
      Hostname: verifyResponse.Hostname,
      ErrorCodes: Array.Empty<string>());
  }

  private string GetSecret(RecaptchaVersion version)
  {
    return version switch
    {
      RecaptchaVersion.V2 => _options.Keys.SecretKey,
      RecaptchaVersion.V3 => _options.Keys.SecretKey,
      _ => string.Empty
    };
  }
}
