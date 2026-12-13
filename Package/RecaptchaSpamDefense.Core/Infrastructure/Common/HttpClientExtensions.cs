namespace RecaptchaSpamDefense.Core.Infrastructure.Common;

public static class HttpClientExtensions
{
  private static readonly JsonSerializerOptions DefaultJsonOptions = new(JsonSerializerDefaults.Web);

  public static Task<T> PostFormAndReadJsonAsync<T>(this HttpClient httpClient,
    string requestUri,
    IReadOnlyDictionary<string, string> formFields,
    CancellationToken cancellationToken = default) =>
    PostFormAndReadJsonAsync<T>(httpClient, requestUri, formFields, null, cancellationToken);

  internal static async Task<T> PostFormAndReadJsonAsync<T>(this HttpClient httpClient,
    string requestUri,
    IReadOnlyDictionary<string, string> formFields,
    int? maximumResponseBytes,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(httpClient);
    ArgumentException.ThrowIfNullOrWhiteSpace(requestUri);

    using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
    {
      Content = new FormUrlEncodedContent(formFields)
    };

    request.Headers.Accept.Clear();
    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

    using var response = await httpClient.SendAsync(
      request,
      HttpCompletionOption.ResponseHeadersRead,
      cancellationToken);

    if (!response.IsSuccessStatusCode)
      throw new HttpRequestException("The HTTP request returned a non-success status.", null, response.StatusCode);

    if (maximumResponseBytes is { } limit)
      await response.Content.LoadIntoBufferAsync(limit, cancellationToken);

    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);

    // LoadIntoBufferAsync can reuse content that a handler has already buffered.
    if (maximumResponseBytes is { } bufferedLimit &&
        (!stream.CanSeek || stream.Length - stream.Position > bufferedLimit))
      throw new HttpRequestException(HttpRequestError.ConfigurationLimitExceeded,
        "The response body could not be read within the configured size limit.");

    var result = await JsonSerializer.DeserializeAsync<T>(stream, DefaultJsonOptions, cancellationToken);
    if (result is not null)
      return result;

    if (maximumResponseBytes.HasValue)
      throw new JsonException("The response did not contain a JSON value.");

    throw new InvalidOperationException("The response did not contain a JSON value.");
  }
}
