namespace RecaptchaSpamDefense.Core.Infrastructure.Common;

public static class HttpClientExtensions
{
  private static readonly JsonSerializerOptions DefaultJsonOptions = new(JsonSerializerDefaults.Web);

  public static async Task<T> PostFormAndReadJsonAsync<T>(this HttpClient httpClient,
    string requestUri,
    IReadOnlyDictionary<string, string> formFields,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(httpClient);
    ArgumentException.ThrowIfNullOrWhiteSpace(requestUri);

    using var content = new FormUrlEncodedContent(formFields);

    using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
    {
      Content = content
    };

    request.Headers.Accept.Clear();
    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

    using var response = await httpClient.SendAsync(
      request,
      HttpCompletionOption.ResponseHeadersRead,
      cancellationToken);


    if (!response.IsSuccessStatusCode)
    {
      var body = await SafeReadAsStringAsync(response.Content, cancellationToken);
      throw new HttpRequestException(
        $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) while calling '{requestUri}'. Body: {body}");
    }

    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);

    var result = await JsonSerializer.DeserializeAsync<T>(stream, DefaultJsonOptions, cancellationToken);
    if (result is null)
      throw new InvalidOperationException($"Failed to deserialize JSON response from '{requestUri}' into {typeof(T).Name}.");

    return result;
  }

  private static async Task<string> SafeReadAsStringAsync(HttpContent content, CancellationToken cancellationToken)
  {
    try
    {
      return await content.ReadAsStringAsync(cancellationToken);
    }
    catch
    {
      return "<unavailable>";
    }
  }
}
