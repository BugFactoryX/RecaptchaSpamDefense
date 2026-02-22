namespace RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;
/// <summary>
// BaseAddress comes from DI:
// https://www.google.com/recaptcha/api/
/// </summary>
public sealed class GoogleRecaptchaClient(HttpClient _httpClient)
{
  public Task<RecaptchaVerifyResponse> VerifyAsync(string secret,
    string token,
    string? remoteIp,
    CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(secret))
      throw new ArgumentException("Secret must not be empty.", nameof(secret));

    if (string.IsNullOrWhiteSpace(token))
      throw new ArgumentException("Token must not be empty.", nameof(token));

    var fields = new Dictionary<string, string>(capacity: 3)
    {
      ["secret"] = secret,
      ["response"] = token
    };

    if (!string.IsNullOrWhiteSpace(remoteIp))
      fields["remoteip"] = remoteIp;

    return _httpClient.PostFormAndReadJsonAsync<RecaptchaVerifyResponse>(
      requestUri: "siteverify",
      formFields: fields,
      cancellationToken: cancellationToken);
  }
}