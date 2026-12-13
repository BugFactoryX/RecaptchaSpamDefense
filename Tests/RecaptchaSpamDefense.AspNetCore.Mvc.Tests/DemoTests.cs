using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;

namespace RecaptchaSpamDefense.AspNetCore.Mvc.Tests;

public sealed class DemoTests
{
  [Theory]
  [InlineData("v2", "secret-v2-never-render", "{\"success\":true}")]
  [InlineData("v3", "secret-v3-never-render", "{\"success\":true,\"score\":0.9,\"action\":\"contact_submit\"}")]
  public async Task RealMvcPipelineRendersAndVerifiesWithServerSelectedVersion(string version, string secret, string json)
  {
    var google = new FakeGoogle(json);
    using var factory = CreateFactory(google);
    using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    var homepage = await client.GetStringAsync("/");
    Assert.Contains("Open V2 Demo", homepage);
    Assert.Contains("Open V3 Demo", homepage);
    var page = await client.GetAsync($"/recaptcha/{version}");
    var html = await page.Content.ReadAsStringAsync();
    Assert.True(page.IsSuccessStatusCode, html);
    Assert.Contains($"data-sitekey=\"public-{version}\"", html);
    Assert.DoesNotContain("secret-", html);
    Assert.DoesNotContain("<recaptcha", html);
    var script = await client.GetAsync("/recaptcha.js");
    Assert.Equal(HttpStatusCode.OK, script.StatusCode);
    Assert.Contains("grecaptcha", await script.Content.ReadAsStringAsync());

    var response = await client.PostAsync($"/recaptcha/{version}", Form(html));
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    var result = await response.Content.ReadAsStringAsync();
    Assert.Contains("Verification succeeded", result);
    Assert.Contains($"secret={secret}", google.Form);
    Assert.Contains("response=unit-token", google.Form);
    Assert.DoesNotContain("unit-token", result);
    Assert.DoesNotContain(secret, result);
  }

  [Fact]
  public async Task V3RejectsWrongActionThroughCore()
  {
    using var factory = CreateFactory(new FakeGoogle("{\"success\":true,\"score\":0.9,\"action\":\"wrong\"}"));
    using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    var html = await client.GetStringAsync("/recaptcha/v3");
    var result = await client.PostAsync("/recaptcha/v3", Form(html));
    var body = await result.Content.ReadAsStringAsync();
    Assert.Contains("Verification failed", body);
    Assert.DoesNotContain("Verification succeeded", body);
  }

  [Fact]
  public async Task AntiForgeryAndModelValidationPreventVerification()
  {
    var google = new FakeGoogle("{\"success\":true}");
    using var factory = CreateFactory(google);
    using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    var withoutCsrf = await client.PostAsync("/recaptcha/v2", new FormUrlEncodedContent(new Dictionary<string, string>()));
    Assert.Equal(HttpStatusCode.BadRequest, withoutCsrf.StatusCode);
    var html = await client.GetStringAsync("/recaptcha/v2");
    var invalid = await client.PostAsync("/recaptcha/v2", Form(html, name: ""));
    Assert.Contains("The Name field is required", await invalid.Content.ReadAsStringAsync());
    Assert.Null(google.Form);
  }

  [Theory]
  [InlineData("v2", "", "", "RecaptchaTokenMissing")]
  [InlineData("v3", "", "", "RecaptchaTokenMissing")]
  [InlineData("v2", "unit-token", "filled-by-bot", "HoneypotTriggered")]
  [InlineData("v3", "unit-token", "filled-by-bot", "HoneypotTriggered")]
  public async Task SpamChecksBlockBeforeGoogle(string version, string token, string honeypot, string reason)
  {
    var google = new FakeGoogle("{\"success\":true}");
    using var factory = CreateFactory(google);
    using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    var html = await client.GetStringAsync($"/recaptcha/{version}");
    var response = await client.PostAsync($"/recaptcha/{version}", Form(html, token: token, honeypot: honeypot));
    var body = await response.Content.ReadAsStringAsync();
    Assert.Contains("Submission blocked", body);
    Assert.Contains(reason, body);
    Assert.DoesNotContain("Verification succeeded", body);
    Assert.Equal(0, google.Calls);
  }

  [Fact]
  public async Task RateLimitBlocksSixthSubmissionBeforeGoogle()
  {
    var google = new FakeGoogle("{\"success\":true}");
    using var factory = CreateFactory(google);
    using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    var html = await client.GetStringAsync("/recaptcha/v2");
    for (var i = 0; i < 5; i++)
    {
      var response = await client.PostAsync("/recaptcha/v2", Form(html));
      Assert.Contains("Verification succeeded", await response.Content.ReadAsStringAsync());
    }
    var blocked = await client.PostAsync("/recaptcha/v2", Form(html));
    Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    Assert.NotNull(blocked.Headers.RetryAfter);
    Assert.Contains("RateLimited", await blocked.Content.ReadAsStringAsync());
    Assert.Equal(5, google.Calls);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public async Task SaturatedStoreKeepsExistingQuotaAndLimitsNewKeysBeforeGoogle(bool includeEmail)
  {
    var config = RenderingTests.Config();
    config["SpamDefense:RateLimitCapacity"] = "1";
    config["SpamDefense:MaxAttempts"] = "2";
    config["SpamDefense:UseEmailInRateLimitKey"] = includeEmail ? "true" : "false";
    var google = new FakeGoogle("{\"success\":true}");
    using var factory = CreateFactory(google, config);
    using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    var html = await client.GetStringAsync("/recaptcha/v2");

    using var admitted = await client.PostAsync("/recaptcha/v2", Form(html));
    Assert.Contains("Verification succeeded", await admitted.Content.ReadAsStringAsync());
    using var otherEmail = await client.PostAsync("/recaptcha/v2", Form(html, email: "other@example.test"));
    var result = await otherEmail.Content.ReadAsStringAsync();

    if (includeEmail)
    {
      Assert.Equal(HttpStatusCode.TooManyRequests, otherEmail.StatusCode);
      Assert.InRange(otherEmail.Headers.RetryAfter?.Delta ?? TimeSpan.Zero, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(60));
      Assert.Contains("RateLimited", result);
      Assert.Equal(1, google.Calls);

      using var returning = await client.PostAsync("/recaptcha/v2", Form(html));
      Assert.Contains("Verification succeeded", await returning.Content.ReadAsStringAsync());
    }
    else
    {
      Assert.Equal(HttpStatusCode.OK, otherEmail.StatusCode);
      Assert.Contains("Verification succeeded", result);
    }

    using var blocked = await client.PostAsync("/recaptcha/v2", Form(html));
    Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    Assert.NotNull(blocked.Headers.RetryAfter?.Delta);
    Assert.Equal(2, google.Calls);
  }

  [Fact]
  public async Task DemoUsesTheConnectionIpWithoutForwardingMiddleware()
  {
    var google = new FakeGoogle("{\"success\":true}");
    using var factory = CreateFactory(google);
    using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    client.DefaultRequestHeaders.Add("X-Forwarded-For", "192.0.2.10");
    var html = await client.GetStringAsync("/recaptcha/v2");

    using var response = await client.PostAsync("/recaptcha/v2", Form(html));

    Assert.Contains("Verification succeeded", await response.Content.ReadAsStringAsync());
    Assert.Contains("remoteip=127.0.0.1", google.Form);
  }

  private static FormUrlEncodedContent Form(string html, string name = "Demo visitor", string token = "unit-token",
    string honeypot = "", string email = "visitor@example.test")
  {
    var csrf = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
    Assert.NotEmpty(csrf);
    return new(new Dictionary<string, string>
    {
      ["__RequestVerificationToken"] = WebUtility.HtmlDecode(csrf),
      ["Name"] = name,
      ["Email"] = email,
      ["Message"] = "Test message",
      ["RecaptchaToken"] = token,
      ["Honeypot"] = honeypot,
      ["Version"] = "V2", // A forged browser choice cannot switch the V3 endpoint.
      ["Evaluation.Decision.IsAllowed"] = "true" // Result is BindNever.
    });
  }

  private static WebApplicationFactory<Program> CreateFactory(FakeGoogle google, Dictionary<string, string?>? settings = null) =>
    new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
      builder.UseEnvironment("Development");
      builder.ConfigureLogging(logging => logging.ClearProviders());
      builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings ?? RenderingTests.Config()));
      builder.ConfigureServices(services =>
      {
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        // TestServer has no TCP connection; model the loopback peer of a real local request.
        services.AddSingleton<IStartupFilter, LoopbackClient>();
        services.AddHttpClient<GoogleRecaptchaClient>().ConfigurePrimaryHttpMessageHandler(() => google);
      });
    });

  private sealed class FakeGoogle(string json) : HttpMessageHandler
  {
    public string? Form { get; private set; }
    public int Calls { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Calls++;
      Assert.Equal("https://www.google.com/recaptcha/api/siteverify", request.RequestUri!.ToString());
      Form = await request.Content!.ReadAsStringAsync(cancellationToken);
      return new(HttpStatusCode.OK) { Content = new StringContent(json) };
    }
  }

  private sealed class LoopbackClient : IStartupFilter
  {
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
      app.Use((context, continuation) =>
      {
        context.Connection.RemoteIpAddress = IPAddress.Loopback;
        return continuation(context);
      });
      next(app);
    };
  }
}
