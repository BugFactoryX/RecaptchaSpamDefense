namespace RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;

public sealed class RecaptchaVerifier : IRecaptchaVerifier
{
  private readonly GoogleRecaptchaClient _client;
  private readonly IOptionsMonitor<RecaptchaSettings> _optionsMonitor;

  public RecaptchaVerifier(GoogleRecaptchaClient client, IOptionsMonitor<RecaptchaSettings> optionsMonitor)
  {
    _client = client ?? throw new ArgumentNullException(nameof(client));
    _optionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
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

    var options = GetSettings(request.Version);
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

  private RecaptchaSettings GetSettings(RecaptchaVersion version)
  {
    var optionName = version switch
    {
      RecaptchaVersion.V2 => RecaptchaSettings.Named.V2,
      RecaptchaVersion.V3 => RecaptchaSettings.Named.V3,
      _ => RecaptchaSettings.Named.Default
    };

    return _optionsMonitor.Get(optionName);
  }

  private string GetSecret(RecaptchaVersion version)
  {
    var settings = GetSettings(version);
    return settings.Keys.SecretKey;
  }
}
