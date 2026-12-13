using System.Net;
using System.Text;
using System.Text.Json;
using RecaptchaSpamDefense.Core.Infrastructure.Common;
using RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;

namespace RecaptchaSpamDefense.Core.Tests;

public sealed class GoogleRecaptchaTransportTests
{
  private const int ResponseLimit = 64 * 1024;
  private static readonly TimeSpan ClientTimeout = TimeSpan.FromSeconds(1);
  private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

  [Theory]
  [InlineData("192.0.2.10", true)]
  [InlineData(" ", false)]
  public async Task DirectClientPostsTheSiteVerifyForm(string remoteIp, bool includesIp)
  {
    using var handler = new StubHandler(async (request, cancellationToken) =>
    {
      Assert.Equal(HttpMethod.Post, request.Method);
      Assert.Equal(new Uri("https://example.test/api/siteverify"), request.RequestUri);
      var content = Assert.IsType<FormUrlEncodedContent>(request.Content);
      Assert.Equal("application/x-www-form-urlencoded", content.Headers.ContentType?.MediaType);
      var form = await content.ReadAsStringAsync(cancellationToken);
      Assert.Equal(includesIp ? "secret=test-key&response=test-token&remoteip=192.0.2.10"
        : "secret=test-key&response=test-token", form);
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"success\":true}") };
    });
    using var httpClient = CreateClient(handler);

    var result = await new GoogleRecaptchaClient(_httpClient: httpClient)
      .VerifyAsync(secret: "test-key", token: "test-token", remoteIp: remoteIp);

    Assert.True(result.Success);
    Assert.Equal(1, handler.Calls);
  }

  [Fact]
  public async Task PublicHelperKeepsItsUnboundedSuccessPath()
  {
    var text = new string('x', ResponseLimit + 1);
    using var handler = new StubHandler((_, _) => Task.FromResult(
      new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"\"{text}\"") }));
    using var client = CreateClient(handler);

    var result = await client.PostFormAndReadJsonAsync<string>(
      requestUri: "other", formFields: new Dictionary<string, string>());

    Assert.Equal(text, result);
  }

  [Fact]
  public async Task PublicHelperKeepsItsExistingJsonOptions()
  {
    using var handler = new StubHandler((_, _) => Task.FromResult(
      new HttpResponseMessage(HttpStatusCode.OK)
      {
        Content = new StringContent("""{"success":false,"Success":true}""")
      }));
    using var client = CreateClient(handler);

    var result = await client.PostFormAndReadJsonAsync<RecaptchaVerifyResponse>(
      "other", new Dictionary<string, string>());

    Assert.True(result.Success);
  }

  [Fact]
  public async Task DirectClientDoesNotExposeParserDetails()
  {
    const string body = """{"success":true,"private-test-field":{"value":"private-test-value",}}""";
    using var handler = new StubHandler((_, _) => Task.FromResult(
      new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) }));
    using var client = CreateClient(handler);

    var error = await Assert.ThrowsAsync<JsonException>(() => VerifyAsync(client));

    Assert.Equal("The reCAPTCHA verification response is not valid JSON.", error.Message);
    Assert.Null(error.InnerException);
    Assert.Null(error.Path);
    Assert.Null(error.LineNumber);
    Assert.Null(error.BytePositionInLine);
    Assert.Empty(error.Data);
    Assert.DoesNotContain("private-test-field", error.ToString());
    Assert.DoesNotContain("private-test-value", error.ToString());
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task DirectClientDoesNotExposeNativeHttpProtocolDetails(bool validStatusLine)
  {
    const string marker = "private-test-marker";
    var response = validStatusLine
      ? $"HTTP/1.1 200 OK\r\n{marker} invalid-header\r\n\r\n"
      : $"invalid-status-line {marker}\r\n\r\n";

    using var handler = new SocketsHttpHandler
    {
      UseProxy = false,
      ConnectCallback = (_, _) =>
        ValueTask.FromResult<Stream>(new ProtocolFixtureStream(Encoding.ASCII.GetBytes(response)))
    };
    using var client = new HttpClient(handler, disposeHandler: false)
    {
      BaseAddress = new Uri("http://example.test/"),
      Timeout = TestTimeout
    };

    var error = await Assert.ThrowsAsync<HttpRequestException>(() => VerifyAsync(client));

    Assert.Equal(HttpRequestError.InvalidResponse, error.HttpRequestError);
    Assert.Equal("The reCAPTCHA verification received an invalid HTTP response.", error.Message);
    Assert.Null(error.InnerException);
    Assert.DoesNotContain(marker, error.ToString());
  }

  [Fact]
  public async Task PublicHelperKeepsItsNullJsonExceptionType()
  {
    using var handler = new StubHandler((_, _) => Task.FromResult(
      new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("null") }));
    using var client = CreateClient(handler);

    await Assert.ThrowsAsync<InvalidOperationException>(() =>
      client.PostFormAndReadJsonAsync<object>("other", new Dictionary<string, string>()));
  }

  [Fact]
  public async Task PublicHelperReturnsStatusWithoutReadingTheErrorBody()
  {
    const string marker = "private-test-marker";
    using var body = new WaitingBody();
    using var caller = new CancellationTokenSource(TestTimeout);
    using var handler = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway)
    {
      ReasonPhrase = marker,
      Content = new StreamContent(body)
    }));
    using var client = CreateClient(handler);

    var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
      client.PostFormAndReadJsonAsync<object>($"other?secret={marker}", new Dictionary<string, string>(), caller.Token));

    Assert.Equal(HttpStatusCode.BadGateway, error.StatusCode);
    Assert.DoesNotContain(marker, error.Message);
    Assert.False(body.ReadStarted.IsCompleted);
    Assert.True(body.WasDisposed);
    Assert.Equal(1, handler.Calls);
  }

  [Fact]
  public async Task HeadersAreCoveredByTheClientTimeout()
  {
    using var caller = new CancellationTokenSource(TestTimeout);
    using var handler = new StubHandler((_, cancellationToken) => WaitForHeadersAsync(cancellationToken));
    using var client = CreateClient(handler, ClientTimeout);

    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
      VerifyAsync(client, caller.Token).WaitAsync(TestTimeout));

    Assert.IsType<TimeoutException>(error.InnerException);
    Assert.False(caller.IsCancellationRequested);
    Assert.Equal(ClientTimeout, client.Timeout);
    Assert.Equal(1, handler.Calls);
  }

  [Fact]
  public async Task TimeoutContinuesAfterHeadersAndDisposesTheResponse()
  {
    using var body = new WaitingBody();
    using var caller = new CancellationTokenSource(TestTimeout);
    using var handler = new StubHandler((_, _) => Task.FromResult(ResponseWith(body)));
    using var client = CreateClient(handler, ClientTimeout);

    var verification = VerifyAsync(client, caller.Token);
    await body.ReadStarted.WaitAsync(TestTimeout);
    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => verification.WaitAsync(TestTimeout));

    Assert.IsType<TimeoutException>(error.InnerException);
    Assert.False(caller.IsCancellationRequested);
    Assert.True(body.WasDisposed);
    Assert.Equal(ClientTimeout, client.Timeout);
    Assert.Equal(1, handler.Calls);
  }

  [Fact]
  public async Task HeadersAndBodyShareTheSameTimeBudget()
  {
    var phaseDelay = TimeSpan.FromSeconds(4);
    var requestStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var releaseHeaders = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var bodyStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    using var caller = new CancellationTokenSource(TestTimeout);
    using var content = new TestContent(async (stream, cancellationToken) =>
    {
      bodyStarted.SetResult();
      await Task.Delay(phaseDelay, cancellationToken);
      await stream.WriteAsync("{\"success\":true}"u8.ToArray(), cancellationToken);
    });
    using var handler = new StubHandler(async (_, cancellationToken) =>
    {
      requestStarted.SetResult();
      await releaseHeaders.Task.WaitAsync(cancellationToken);
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    });
    using var client = CreateClient(handler, TimeSpan.FromSeconds(6));

    // Both phases fit individually. Their combined work exceeds the configured budget.
    var verification = VerifyAsync(client, caller.Token);
    await requestStarted.Task.WaitAsync(TestTimeout);
    await Task.Delay(phaseDelay, caller.Token);
    releaseHeaders.SetResult();
    await bodyStarted.Task.WaitAsync(TestTimeout);
    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => verification.WaitAsync(TestTimeout));

    Assert.IsType<TimeoutException>(error.InnerException);
    Assert.False(caller.IsCancellationRequested);
    Assert.Equal(1, handler.Calls);
  }

  [Fact]
  public async Task AlreadyCanceledCallerDoesNotSendARequest()
  {
    var cancellation = new CancellationToken(canceled: true);
    using var handler = new StubHandler((_, _) => throw new InvalidOperationException("Request was sent."));
    using var client = CreateClient(handler);

    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => VerifyAsync(client, cancellation));

    Assert.Equal(cancellation, error.CancellationToken);
    Assert.Equal(0, handler.Calls);
  }

  [Fact]
  public async Task CallerCancellationWhileWaitingForHeadersIsPreserved()
  {
    var sent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    using var caller = new CancellationTokenSource(TestTimeout);
    using var handler = new StubHandler((_, cancellationToken) =>
    {
      sent.SetResult();
      return WaitForHeadersAsync(cancellationToken);
    });
    using var client = CreateClient(handler);

    var verification = VerifyAsync(client, caller.Token);
    await sent.Task.WaitAsync(TestTimeout);
    caller.Cancel();
    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => verification.WaitAsync(TestTimeout));

    Assert.Equal(caller.Token, error.CancellationToken);
    Assert.Null(error.InnerException);
    Assert.Equal(1, handler.Calls);
  }

  [Fact]
  public async Task InfiniteClientTimeoutStillAllowsTheCallerToCancelBodyReading()
  {
    using var body = new WaitingBody();
    using var caller = new CancellationTokenSource(TestTimeout);
    using var handler = new StubHandler((_, _) => Task.FromResult(ResponseWith(body)));
    using var client = CreateClient(handler);

    var verification = VerifyAsync(client, caller.Token);
    await body.ReadStarted.WaitAsync(TestTimeout);
    Assert.False(verification.IsCompleted);
    caller.Cancel();
    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => verification.WaitAsync(TestTimeout));

    Assert.Equal(caller.Token, error.CancellationToken);
    Assert.Null(error.InnerException);
    Assert.True(body.WasDisposed);
    Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
  }

  [Fact]
  public async Task CallerCancellationTakesPriorityWhenTheBodyBudgetExpires()
  {
    using var caller = new CancellationTokenSource(TestTimeout);
    // Signal caller cancellation after the budget cancels the read and before the exception propagates.
    using var body = new WaitingBody(caller.Cancel);
    using var handler = new StubHandler((_, _) => Task.FromResult(ResponseWith(body)));
    using var client = CreateClient(handler, ClientTimeout);

    var verification = VerifyAsync(client, caller.Token);
    await body.ReadStarted.WaitAsync(TestTimeout);
    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => verification.WaitAsync(TestTimeout));

    Assert.Equal(caller.Token, error.CancellationToken);
    Assert.Null(error.InnerException);
    Assert.True(body.WasDisposed);
    Assert.Equal(1, handler.Calls);
  }

  [Theory]
  [InlineData(ResponseLimit, false, true)]
  [InlineData(ResponseLimit + 1, false, false)]
  [InlineData(ResponseLimit, true, true)]
  [InlineData(ResponseLimit + 1, true, false)]
  public async Task ResponseLimitCountsBodyBytesWithoutContentLength(int bytes, bool opened, bool accepted)
  {
    using var body = new NonSeekableBody(Encoding.UTF8.GetBytes(JsonWithLength(bytes)));
    using var handler = new StubHandler(async (_, cancellationToken) =>
    {
      var response = ResponseWith(body);
      Assert.Null(response.Content.Headers.ContentLength);
      if (opened)
      {
        Assert.False((await response.Content.ReadAsStreamAsync(cancellationToken)).CanSeek);
      }

      return response;
    });
    using var client = CreateClient(handler);

    if (accepted)
    {
      Assert.True((await VerifyAsync(client)).Success);
    }
    else
    {
      var error = await Assert.ThrowsAsync<HttpRequestException>(() => VerifyAsync(client));
      Assert.Equal(HttpRequestError.ConfigurationLimitExceeded, error.HttpRequestError);
    }

    Assert.Equal(1, handler.Calls);
  }

  [Theory]
  [InlineData(ResponseLimit, ResponseLimit, null)]
  [InlineData(ResponseLimit, 16, HttpRequestError.InvalidResponse)]
  [InlineData(ResponseLimit + 1, 16, HttpRequestError.ConfigurationLimitExceeded)]
  public async Task AlreadyBufferedBodyUsesItsFullLength(int bytes, int declaredLength, HttpRequestError? expectedError)
  {
    using var handler = new StubHandler(async (_, cancellationToken) =>
    {
      const string json = """{"success":true}""";
      var padding = bytes - json.Length;
      var content = new StringContent(new string(' ', padding) + json);
      await content.LoadIntoBufferAsync(cancellationToken);
      var cached = await content.ReadAsStreamAsync(cancellationToken);
      cached.Position = padding;
      content.Headers.ContentLength = declaredLength;
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    });
    using var client = CreateClient(handler);

    if (expectedError is null)
    {
      Assert.True((await VerifyAsync(client)).Success);
      return;
    }

    var error = await Assert.ThrowsAsync<HttpRequestException>(() => VerifyAsync(client));

    Assert.Equal(expectedError, error.HttpRequestError);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task BodyShorterThanItsDeclaredLengthCannotVerify(bool seekable)
  {
    const string json = """{"success":true}""";
    var bytes = Encoding.UTF8.GetBytes(" " + json);
    using var body = seekable ? new MemoryStream(bytes) : new NonSeekableBody(bytes);
    using var handler = new StubHandler(async (_, cancellationToken) =>
    {
      var response = ResponseWith(body);
      if (!seekable)
      {
        response.Content.Headers.ContentLength = bytes.Length;
      }
      var opened = await response.Content.ReadAsStreamAsync(cancellationToken);
      await opened.ReadExactlyAsync(new byte[1], cancellationToken);
      return response;
    });
    using var client = CreateClient(handler);

    var error = await Assert.ThrowsAsync<HttpRequestException>(() => VerifyAsync(client));

    Assert.Equal(HttpRequestError.InvalidResponse, error.HttpRequestError);
  }

  [Fact]
  public async Task InterruptedBodyReportsAReadFailure()
  {
    using var content = new TestContent(async (stream, cancellationToken) =>
    {
      await stream.WriteAsync("{\"success\":"u8.ToArray(), cancellationToken);
      throw new IOException("The synthetic response stream ended early.");
    });
    using var handler = new StubHandler((_, _) => Task.FromResult(
      new HttpResponseMessage(HttpStatusCode.OK) { Content = content }));
    using var client = CreateClient(handler);

    var error = await Assert.ThrowsAsync<HttpRequestException>(() => VerifyAsync(client));

    Assert.IsType<IOException>(error.InnerException);
    Assert.Equal(1, handler.Calls);
  }

  private static HttpClient CreateClient(HttpMessageHandler handler, TimeSpan? timeout = null) =>
    new(handler, disposeHandler: false)
    {
      BaseAddress = new Uri("https://example.test/api/"),
      Timeout = timeout ?? Timeout.InfiniteTimeSpan
    };

  private static Task<RecaptchaVerifyResponse> VerifyAsync(HttpClient client, CancellationToken cancellationToken = default) =>
    new GoogleRecaptchaClient(client).VerifyAsync("test-key", "test-token", null, cancellationToken);

  private static HttpResponseMessage ResponseWith(Stream body) =>
    new(HttpStatusCode.OK) { Content = new StreamContent(body) };

  private static async Task<HttpResponseMessage> WaitForHeadersAsync(CancellationToken cancellationToken)
  {
    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
    throw new InvalidOperationException("The response should be canceled before headers are available.");
  }

  private static string JsonWithLength(int length)
  {
    const string json = "{\"success\":true}";
    return json + new string(' ', length - json.Length);
  }

  private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
    : HttpMessageHandler
  {
    public int Calls { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Calls++;
      return send(request, cancellationToken);
    }
  }

  private sealed class NonSeekableBody(byte[] bytes) : MemoryStream(bytes)
  {
    public override bool CanSeek => false;
  }

  private sealed class ProtocolFixtureStream(byte[] bytes) : MemoryStream(bytes, writable: false)
  {
    public override bool CanWrite => true;
    public override void Write(byte[] buffer, int offset, int count) { }
    public override void Write(ReadOnlySpan<byte> buffer) { }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
      cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
      cancellationToken.IsCancellationRequested ? ValueTask.FromCanceled(cancellationToken) : ValueTask.CompletedTask;
  }

  private sealed class TestContent(Func<Stream, CancellationToken, Task> write) : HttpContent
  {
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
      write(stream, CancellationToken.None);

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context,
      CancellationToken cancellationToken) => write(stream, cancellationToken);

    protected override bool TryComputeLength(out long length)
    {
      length = 0;
      return false;
    }
  }

  private sealed class WaitingBody(Action? onCancellation = null) : Stream
  {
    private readonly TaskCompletionSource _readStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task ReadStarted => _readStarted.Task;
    public bool WasDisposed { get; private set; }
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
      WaitForCancellationAsync(cancellationToken);

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
      new(WaitForCancellationAsync(cancellationToken));

    private async Task<int> WaitForCancellationAsync(CancellationToken cancellationToken)
    {
      _readStarted.TrySetResult();
      try
      {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return 0;
      }
      catch (OperationCanceledException)
      {
        onCancellation?.Invoke();
        throw;
      }
    }

    protected override void Dispose(bool disposing)
    {
      WasDisposed = disposing || WasDisposed;
      base.Dispose(disposing);
    }
  }
}
