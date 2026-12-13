namespace RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;
/// <summary>
// BaseAddress comes from DI:
// https://www.google.com/recaptcha/api/
/// </summary>
public sealed class GoogleRecaptchaClient(HttpClient _httpClient)
{
  private const int MaximumResponseBytes = 64 * 1024;
  private static readonly JsonSerializerOptions SiteVerifyJsonOptions = new(JsonSerializerDefaults.Web)
  {
    AllowDuplicateProperties = false
  };

  public Task<RecaptchaVerifyResponse> VerifyAsync(string secret,
    string token,
    string? remoteIp,
    CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(secret))
    {
      throw new ArgumentException("Secret must not be empty.", nameof(secret));
    }

    if (string.IsNullOrWhiteSpace(token))
    {
      throw new ArgumentException("Token must not be empty.", nameof(token));
    }

    var fields = new Dictionary<string, string>(capacity: 3)
    {
      ["secret"] = secret,
      ["response"] = token
    };

    if (!string.IsNullOrWhiteSpace(remoteIp))
    {
      fields["remoteip"] = remoteIp;
    }

    return VerifyCoreAsync(fields, cancellationToken);
  }

  private async Task<RecaptchaVerifyResponse> VerifyCoreAsync(IReadOnlyDictionary<string, string> fields,
    CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();

    using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    var timeout = _httpClient.Timeout;
    if (timeout != Timeout.InfiniteTimeSpan)
    {
      budget.CancelAfter(timeout);
    }

    try
    {
      var response = await _httpClient.PostFormAndReadJsonAsync<RecaptchaVerifyResponse>(
        requestUri: "siteverify",
        formFields: fields,
        jsonOptions: SiteVerifyJsonOptions,
        maximumResponseBytes: MaximumResponseBytes,
        cancellationToken: budget.Token);

      budget.Token.ThrowIfCancellationRequested();
      return response;
    }
    catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or
                                      OperationCanceledException or TimeoutException)
    {
      cancellationToken.ThrowIfCancellationRequested();

      if (budget.IsCancellationRequested && exception is not (TimeoutException or
          OperationCanceledException { InnerException: TimeoutException }))
      {
        throw new TaskCanceledException("The reCAPTCHA verification timed out.",
          new TimeoutException("The verification time budget expired."), budget.Token);
      }

      if (exception is JsonException)
      {
        throw new JsonException("The reCAPTCHA verification response is not valid JSON.");
      }

      if (exception is HttpRequestException { HttpRequestError: HttpRequestError.InvalidResponse } protocolError)
      {
        throw new HttpRequestException(protocolError.HttpRequestError,
          "The reCAPTCHA verification received an invalid HTTP response.", statusCode: protocolError.StatusCode);
      }

      throw;
    }
  }
}
