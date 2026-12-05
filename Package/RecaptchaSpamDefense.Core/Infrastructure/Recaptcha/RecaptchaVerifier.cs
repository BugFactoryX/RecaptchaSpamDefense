namespace RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;

public sealed class RecaptchaVerifier : IRecaptchaVerifier
{
  private readonly GoogleRecaptchaClient _client;
  private readonly RecaptchaSettingsProvider _settings;

  public RecaptchaVerifier(GoogleRecaptchaClient client, RecaptchaSettingsProvider settings)
  {
    _client = client ?? throw new ArgumentNullException(nameof(client));
    _settings = settings ?? throw new ArgumentNullException(nameof(settings));
  }

  public async Task<RecaptchaVerificationResult> VerifyAsync(
    RecaptchaVerificationRequest request,
    CancellationToken cancellationToken = default)
  {
    if (request is null)
      throw new ArgumentNullException(nameof(request));

    var version = _settings.ResolveVersion(request.Version);
    var options = _settings.GetSettings(version);
    var token = (request.Token ?? string.Empty).Trim();
    if (string.IsNullOrWhiteSpace(token))
    {
      return RecaptchaVerificationResult.Failure("missing-input-response");
    }

    var secret = options.Keys.SecretKey;
    if (string.IsNullOrWhiteSpace(secret))
    {
      return RecaptchaVerificationResult.Failure("missing-input-secret");
    }

    RecaptchaVerifyResponse verifyResponse;
    try
    {
      verifyResponse = await _client.VerifyAsync(secret, token, request.RemoteIp, cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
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

    if (options.Validations.ValidateHostname)
    {
      var expected = (options.Validations.ExpectedHostname ?? string.Empty).Trim();
      var actual = (verifyResponse.Hostname ?? string.Empty).Trim();

      if (!string.IsNullOrWhiteSpace(expected) &&
          !string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
      {
        return RecaptchaVerificationResult.Failure("hostname-mismatch");
      }
    }

    if (version == RecaptchaVersion.V3)
    {
      var expectedAction = string.IsNullOrWhiteSpace(request.Action)
        ? options.Validations.ExpectedAction : request.Action;
      if (!string.Equals(expectedAction, verifyResponse.Action, StringComparison.Ordinal))
      {
        return RecaptchaVerificationResult.Failure("action-mismatch");
      }

      var score = verifyResponse.Score;
      if (score is null || !double.IsFinite(score.Value) || score < options.Validations.ScoreThreshold)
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

}
