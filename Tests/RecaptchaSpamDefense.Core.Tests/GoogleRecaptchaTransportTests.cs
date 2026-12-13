using System.Net;
using System.Text;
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
    var phaseDelay = TimeSpan.FromMilliseconds(1200);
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
      await Task.Delay(phaseDelay, cancellationToken);
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    });
    using var client = CreateClient(handler, TimeSpan.FromSeconds(2));

    // Both phases fit individually. Their combined work exceeds the configured budget.
    var verification = VerifyAsync(client, caller.Token);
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
  [InlineData(ResponseLimit, true)]
  [InlineData(ResponseLimit + 1, false)]
  public async Task ResponseLimitCountsBodyBytesWithoutContentLength(int bytes, bool accepted)
  {
    using var body = new NonSeekableBody(Encoding.UTF8.GetBytes(JsonWithLength(bytes)));
    using var handler = new StubHandler((_, _) =>
    {
      var response = ResponseWith(body);
      Assert.Null(response.Content.Headers.ContentLength);
      return Task.FromResult(response);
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

  [Fact]
  public async Task AlreadyBufferedBodyCannotBypassTheResponseLimit()
  {
    using var handler = new StubHandler(async (_, cancellationToken) =>
    {
      var content = new StringContent(JsonWithLength(ResponseLimit + 1));
      await content.LoadIntoBufferAsync(cancellationToken);
      content.Headers.ContentLength = 1;
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    });
    using var client = CreateClient(handler);

    var error = await Assert.ThrowsAsync<HttpRequestException>(() => VerifyAsync(client));

    Assert.Equal(HttpRequestError.ConfigurationLimitExceeded, error.HttpRequestError);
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
