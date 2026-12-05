using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RecaptchaSpamDefense.Core.Composition;
using RecaptchaSpamDefense.Core.Domain;
using RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;
using RecaptchaSpamDefense.Core.Options;
using RecaptchaSpamDefense.Core.Recaptcha;
using RecaptchaSpamDefense.Core.Spam;

namespace RecaptchaSpamDefense.Core.Tests;

public sealed class RecaptchaTests
{
  private static Dictionary<string, string?> Configuration(string defaultVersion = "V3") => new()
  {
    ["RecaptchaSettings:DefaultVersion"] = defaultVersion,
    ["RecaptchaSettings:V2:Enabled"] = "true",
    ["RecaptchaSettings:V2:Keys:SiteKey"] = "v2-public",
    ["RecaptchaSettings:V2:Keys:SecretKey"] = "v2-secret",
    ["RecaptchaSettings:V3:Enabled"] = "true",
    ["RecaptchaSettings:V3:Keys:SiteKey"] = "v3-public",
    ["RecaptchaSettings:V3:Keys:SecretKey"] = "v3-secret",
    ["RecaptchaSettings:V3:Validations:ExpectedAction"] = "contact_submit",
    ["RecaptchaSettings:V3:Validations:ScoreThreshold"] = "0.5",
    ["SpamDefense:MaxAttempts"] = "5",
    ["SpamDefense:WindowSeconds"] = "60",
    ["SpamDefense:RequireRecaptchaToken"] = "true"
  };

  private static ServiceProvider Build(Dictionary<string, string?> config, FakeGoogle? google = null)
  {
    var services = new ServiceCollection();
    services.AddRecaptcha(new ConfigurationBuilder().AddInMemoryCollection(config).Build());
    if (google is not null)
      services.AddHttpClient<GoogleRecaptchaClient>().ConfigurePrimaryHttpMessageHandler(() => google);
    return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
  }

  [Theory]
  [InlineData("V2", RecaptchaVersion.Default, "v2-public")]
  [InlineData("V3", RecaptchaVersion.Default, "v3-public")]
  [InlineData("V3", RecaptchaVersion.V2, "v2-public")]
  [InlineData("V2", RecaptchaVersion.V3, "v3-public")]
  public void DefaultAndExplicitSelection(string configuredDefault, RecaptchaVersion requested, string key)
  {
    using var services = Build(Configuration(configuredDefault));
    var resolver = services.GetRequiredService<RecaptchaSettingsProvider>();
    Assert.Equal(key, resolver.GetSettings(requested).Keys.SiteKey);
    var monitor = services.GetRequiredService<IOptionsMonitor<RecaptchaSettings>>();
    Assert.Equal("v2-secret", monitor.Get("V2").Keys.SecretKey);
    Assert.Equal("v3-secret", monitor.Get("V3").Keys.SecretKey);
    Assert.Empty(monitor.CurrentValue.Keys.SecretKey); // No copied unnamed settings.
    services.GetRequiredService<IStartupValidator>().Validate();
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void MissingOrDisabledExplicitVersionIsMeaningful(bool missing)
  {
    var config = Configuration();
    if (missing)
      foreach (var key in config.Keys.Where(k => k.StartsWith("RecaptchaSettings:V2:")).ToArray()) config.Remove(key);
    else config["RecaptchaSettings:V2:Enabled"] = "false";
    using var services = Build(config);
    var error = Assert.Throws<OptionsValidationException>(() =>
      services.GetRequiredService<RecaptchaSettingsProvider>().GetSettings(RecaptchaVersion.V2));
    Assert.Contains("V2 is missing or disabled", error.Message);
    services.GetRequiredService<IStartupValidator>().Validate(); // An unused disabled version is allowed.
  }

  [Theory]
  [InlineData("V3", "RecaptchaSettings:V3:Enabled", "false")]
  [InlineData("Default", "RecaptchaSettings:V2:Enabled", "true")]
  [InlineData("V3", "RecaptchaSettings:V3:Keys:SecretKey", "")]
  [InlineData("V3", "RecaptchaSettings:V3:Validations:ScoreThreshold", "1.5")]
  [InlineData("V3", "RecaptchaSettings:V3:Validations:ExpectedAction", "")]
  [InlineData("V3", "RecaptchaSettings:V2:Validations:ValidateHostname", "true")]
  public void InvalidConfigurationFailsAtStartup(string version, string key, string value)
  {
    var config = Configuration(version);
    config[key] = value;
    using var services = Build(config);
    Assert.ThrowsAny<Exception>(() => services.GetRequiredService<IStartupValidator>().Validate());
  }

  [Fact]
  public void LegacyDefaultsPreserveExplicitFalseAndZeroWithoutSharingKeys()
  {
    var config = Configuration();
    config.Remove("RecaptchaSettings:DefaultVersion");
    config["RecaptchaSettings:Default:VersionName"] = "V2";
    config["RecaptchaSettings:Default:Keys:SecretKey"] = "legacy-v2-secret";
    config["RecaptchaSettings:Default:Validations:ValidateHostname"] = "true";
    config["RecaptchaSettings:Default:Validations:ExpectedHostname"] = "example.test";
    config["RecaptchaSettings:V3:Validations:ValidateHostname"] = "false";
    config["RecaptchaSettings:V3:Validations:ScoreThreshold"] = "0";
    using var services = Build(config);
    var resolver = services.GetRequiredService<RecaptchaSettingsProvider>();
    Assert.Equal(RecaptchaVersion.V2, resolver.ResolveVersion());
    var v3 = resolver.GetSettings(RecaptchaVersion.V3);
    Assert.Equal("v3-secret", v3.Keys.SecretKey);
    Assert.False(v3.Validations.ValidateHostname);
    Assert.Equal(0, v3.Validations.ScoreThreshold);
  }

  [Theory]
  [InlineData(RecaptchaVersion.V2, "v2-secret", "{\"success\":true}")]
  [InlineData(RecaptchaVersion.V3, "v3-secret", "{\"success\":true,\"score\":0.9,\"action\":\"contact_submit\"}")]
  [InlineData(RecaptchaVersion.Default, "v3-secret", "{\"success\":true,\"score\":0.9,\"action\":\"contact_submit\"}")]
  public async Task VerificationUsesSelectedVersionSecret(RecaptchaVersion version, string secret, string json)
  {
    var google = new FakeGoogle(json);
    using var services = Build(Configuration(), google);
    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(
      new RecaptchaVerificationRequest(" browser-token ", "127.0.0.1", version));
    Assert.True(result.IsSuccess);
    Assert.Equal("https://www.google.com/recaptcha/api/siteverify", google.Url);
    Assert.Contains($"secret={secret}", google.Form);
    Assert.Contains("response=browser-token", google.Form);
    Assert.Contains("remoteip=127.0.0.1", google.Form);
  }

  [Theory]
  [InlineData("{\"success\":true,\"score\":0.9,\"action\":\"other\"}", "action-mismatch")]
  [InlineData("{\"success\":true,\"score\":0.9}", "action-mismatch")]
  [InlineData("{\"success\":true,\"score\":0.1,\"action\":\"contact_submit\"}", "low-score")]
  [InlineData("{\"success\":true,\"action\":\"contact_submit\"}", "low-score")]
  [InlineData("{\"success\":false,\"error-codes\":[\"invalid-input-response\"]}", "invalid-input-response")]
  public async Task V3ValidationCannotBeSkippedByOmittingAction(string json, string code)
  {
    using var services = Build(Configuration(), new FakeGoogle(json));
    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("token", null));
    Assert.False(result.IsSuccess);
    Assert.Contains(code, result.ErrorCodes!);
  }

  [Theory]
  [InlineData(RecaptchaVersion.V2)]
  [InlineData(RecaptchaVersion.V3)]
  public async Task HostnameValidationAppliesToBothVersions(RecaptchaVersion version)
  {
    var config = Configuration();
    config[$"RecaptchaSettings:{version}:Validations:ValidateHostname"] = "true";
    config[$"RecaptchaSettings:{version}:Validations:ExpectedHostname"] = "example.test";
    using var services = Build(config, new FakeGoogle("{\"success\":true,\"hostname\":\"wrong.test\"}"));
    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("token", null, version));
    Assert.Contains("hostname-mismatch", result.ErrorCodes!);
  }

  [Theory]
  [InlineData(RecaptchaVersion.V2, "{\"success\":true}")]
  [InlineData(RecaptchaVersion.Default, "{\"success\":true,\"score\":0.9,\"action\":\"contact_submit\"}")]
  public async Task SpamDefenseResolvesVersionWithoutUnnamedOptions(RecaptchaVersion version, string json)
  {
    using var services = Build(Configuration(), new FakeGoogle(json));
    var result = await services.GetRequiredService<ISpamDefenseService>().EvaluateAsync(
      new SpamDefenseRequest("test@example.test", "127.0.0.1", null, "token") { Version = version });
    Assert.True(result.Decision.IsAllowed);
    Assert.True(result.Recaptcha!.IsSuccess);
  }

  [Fact]
  public async Task SpamDefenseMapsCoreFailuresWithoutRecheckingScore()
  {
    using var services = Build(Configuration(), new FakeGoogle("{\"success\":true,\"score\":0.1,\"action\":\"contact_submit\"}"));
    var result = await services.GetRequiredService<ISpamDefenseService>().EvaluateAsync(
      new SpamDefenseRequest(null, "127.0.0.1", null, "token"));
    Assert.Equal(SpamReason.RecaptchaLowScore, result.Decision.Reason);
  }

  [Fact]
  public async Task MissingTokenNeverCallsGoogle()
  {
    var google = new FakeGoogle("{}");
    using var services = Build(Configuration(), google);
    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new(null, null));
    Assert.Contains("missing-input-response", result.ErrorCodes!);
    Assert.Null(google.Url);
  }

  private sealed class FakeGoogle(string json) : HttpMessageHandler
  {
    public string? Url { get; private set; }
    public string? Form { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Url = request.RequestUri!.ToString();
      Form = await request.Content!.ReadAsStringAsync(cancellationToken);
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) };
    }
  }
}
