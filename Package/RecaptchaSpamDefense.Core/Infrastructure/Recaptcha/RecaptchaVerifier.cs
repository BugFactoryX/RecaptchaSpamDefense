using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;

public sealed class RecaptchaVerifier : IRecaptchaVerifier
{
  private readonly GoogleRecaptchaClient _client;
  private readonly RecaptchaSettingsProvider _settings;
  private readonly ILogger<RecaptchaVerifier> _logger;

  public RecaptchaVerifier(GoogleRecaptchaClient client, RecaptchaSettingsProvider settings)
    : this(client, settings, NullLogger<RecaptchaVerifier>.Instance)
  {
  }

  [ActivatorUtilitiesConstructor]
  public RecaptchaVerifier(GoogleRecaptchaClient client, RecaptchaSettingsProvider settings,
    ILogger<RecaptchaVerifier>? logger = null)
  {
    _client = client ?? throw new ArgumentNullException(nameof(client));
    _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    _logger = logger ?? NullLogger<RecaptchaVerifier>.Instance;
  }

  public async Task<RecaptchaVerificationResult> VerifyAsync(
    RecaptchaVerificationRequest request,
    CancellationToken cancellationToken = default)
  {
    if (request is null)
    {
      throw new ArgumentNullException(nameof(request));
    }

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
    catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or
                                      OperationCanceledException or TimeoutException)
    {
      cancellationToken.ThrowIfCancellationRequested();
      var category = exception switch
      {
        TimeoutException or OperationCanceledException { InnerException: TimeoutException } => "timeout",
        OperationCanceledException => "transport-canceled",
        HttpRequestException { StatusCode: not null } => "http-status",
        HttpRequestException { HttpRequestError: HttpRequestError.ConfigurationLimitExceeded } => "response-limit",
        JsonException => "invalid-json",
        _ => "transport"
      };
      return VerificationRequestFailed(version, category, (exception as HttpRequestException)?.StatusCode);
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

    if (errorCodes.Length > 0)
    {
      return VerificationRequestFailed(version, "inconsistent-response");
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
      if (score is > 1 && double.IsFinite(score.Value))
      {
        return VerificationRequestFailed(version, "invalid-score");
      }

      if (score is null || !double.IsFinite(score.Value) || score < 0 || score < options.Validations.ScoreThreshold)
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

  private RecaptchaVerificationResult VerificationRequestFailed(RecaptchaVersion version, string category,
    HttpStatusCode? statusCode = null)
  {
    _logger.LogWarning("reCAPTCHA operation {Operation} failed for {Version}. Category {FailureCategory}. HTTP status {StatusCode}.",
      "siteverify", version, category, (int?)statusCode);
    return RecaptchaVerificationResult.Failure("verify-request-failed");
  }
}
