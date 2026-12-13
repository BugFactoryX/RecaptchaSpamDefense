using System.Net;

namespace RecaptchaSpamDefense.Core.Infrastructure.Common;

public static class HttpClientExtensions
{
  private static readonly JsonSerializerOptions DefaultJsonOptions = new(JsonSerializerDefaults.Web);

  public static Task<T> PostFormAndReadJsonAsync<T>(this HttpClient httpClient,
    string requestUri,
    IReadOnlyDictionary<string, string> formFields,
    CancellationToken cancellationToken = default) =>
    PostFormAndReadJsonAsync<T>(httpClient, requestUri, formFields, DefaultJsonOptions, null, cancellationToken);

  internal static async Task<T> PostFormAndReadJsonAsync<T>(this HttpClient httpClient,
    string requestUri,
    IReadOnlyDictionary<string, string> formFields,
    JsonSerializerOptions jsonOptions,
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
    {
      throw new HttpRequestException("The HTTP request returned a non-success status.", null, response.StatusCode);
    }

    // A new buffer applies the limit even when the handler already buffered or opened the content.
    using var responseCopy = maximumResponseBytes.HasValue ? new ResponseContentCopy(response.Content) : null;
    var declaredLength = responseCopy is not null ? response.Content.Headers.ContentLength : null;
    if (responseCopy is not null)
    {
      await responseCopy.LoadIntoBufferAsync(maximumResponseBytes.GetValueOrDefault(), cancellationToken);
    }

    await using var stream = await (responseCopy ?? response.Content).ReadAsStreamAsync(cancellationToken);
    if (declaredLength is { } length && stream.Length != length)
    {
      throw new HttpRequestException(HttpRequestError.InvalidResponse,
        "The response body length does not match the declared content length.");
    }

    var result = await JsonSerializer.DeserializeAsync<T>(stream, jsonOptions, cancellationToken);
    if (result is not null)
    {
      return result;
    }

    if (maximumResponseBytes.HasValue)
    {
      throw new JsonException("The response did not contain a JSON value.");
    }

    throw new InvalidOperationException("The response did not contain a JSON value.");
  }

  private sealed class ResponseContentCopy(HttpContent content) : HttpContent
  {
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
      content.CopyToAsync(stream, context);

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context,
      CancellationToken cancellationToken) => content.CopyToAsync(stream, context, cancellationToken);

    protected override bool TryComputeLength(out long length)
    {
      length = 0;
      return false;
    }
  }
}
