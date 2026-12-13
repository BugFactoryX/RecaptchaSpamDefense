using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RecaptchaSpamDefense.Core.Composition;
using RecaptchaSpamDefense.Core.Domain;
using RecaptchaSpamDefense.Core.Infrastructure.Recaptcha;
using RecaptchaSpamDefense.Core.Infrastructure.Spam;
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

  private static ServiceProvider Build(Dictionary<string, string?> config, FakeGoogle? google = null,
    IRateLimitStore? rateLimitStore = null, ILogger<RecaptchaVerifier>? logger = null)
  {
    var services = new ServiceCollection();
    services.AddRecaptcha(new ConfigurationBuilder().AddInMemoryCollection(config).Build());
    if (google is not null)
    {
      services.AddHttpClient<GoogleRecaptchaClient>().ConfigurePrimaryHttpMessageHandler(() => google);
    }
    if (rateLimitStore is not null)
    {
      services.AddSingleton<IRateLimitStore>(rateLimitStore);
    }
    if (logger is not null)
    {
      services.AddSingleton<ILogger<RecaptchaVerifier>>(logger);
    }
    return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
  }

  private static Dictionary<string, string?> CompositeRateLimitConfiguration()
  {
    var config = Configuration();
    config["SpamDefense:UseEmailInRateLimitKey"] = "true";
    config["SpamDefense:MaxAttempts"] = "1";
    config["SpamDefense:RequireRecaptchaToken"] = "false";
    return config;
  }

  [Theory]
  [InlineData(RecaptchaVersion.V2, RecaptchaVersion.V3, "v2-secret")]
  [InlineData(RecaptchaVersion.V3, RecaptchaVersion.V2, "v3-secret")]
  public async Task SingleEnabledVersionUsesItsOwnKeyForTheDefaultRequest(
    RecaptchaVersion enabled, RecaptchaVersion disabled, string expectedSecret)
  {
    var config = Configuration(enabled.ToString());
    config[$"RecaptchaSettings:{disabled}:Enabled"] = "false";
    using var google = new FakeGoogle("""{"success":true,"score":0.9,"action":"contact_submit"}""");
    using var services = Build(config, google);
    var verifier = services.GetRequiredService<IRecaptchaVerifier>();

    var result = await verifier.VerifyAsync(new("test-token", null));

    Assert.True(result.IsSuccess);
    Assert.Equal($"secret={expectedSecret}&response=test-token", google.Form);
    await Assert.ThrowsAsync<OptionsValidationException>(() =>
      verifier.VerifyAsync(new("test-token", null, disabled)));
    Assert.Equal(1, google.Calls);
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
    {
      foreach (var key in config.Keys.Where(k => k.StartsWith("RecaptchaSettings:V2:")).ToArray())
      {
        config.Remove(key);
      }
    }
    else
    {
      config["RecaptchaSettings:V2:Enabled"] = "false";
    }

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

  [Theory]
  [InlineData(null, 10_000)]
  [InlineData("17", 17)]
  public void RateLimitCapacityPreservesTheDefaultAndBindsAnOverride(string? capacity, int expected)
  {
    var config = Configuration();
    if (capacity is not null)
    {
      config["SpamDefense:RateLimitCapacity"] = capacity;
    }

    using var services = Build(config);
    services.GetRequiredService<IStartupValidator>().Validate();
    Assert.Equal(expected, services.GetRequiredService<IOptions<SpamDefenseOptions>>().Value.RateLimitCapacity);
  }

  [Theory]
  [InlineData("0")]
  [InlineData("-1")]
  public void InvalidRateLimitCapacityFailsAtStartup(string capacity)
  {
    var config = Configuration();
    config["SpamDefense:RateLimitCapacity"] = capacity;
    using var services = Build(config);

    var exception = Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IStartupValidator>().Validate());
    Assert.Contains("SpamDefense.RateLimitCapacity", exception.Message);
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

  [Theory]
  [InlineData(true, "192.0.2.10", " Visitor@Example.Test ", "contact-email:10:192.0.2.10:visitor@example.test")]
  [InlineData(true, "2001:db8::10", "Visitor@Example.Test", "contact-email:12:2001:db8::10:visitor@example.test")]
  [InlineData(false, "2001:db8::10", "Visitor@Example.Test", "contact:2001:db8::10")]
  [InlineData(true, "192.0.2.10", "   ", "contact:192.0.2.10")]
  public async Task CustomRateLimitStoreReceivesTheKeyAndControlsTheDecision(bool includeEmail, string ip,
    string email, string expectedKey)
  {
    var config = Configuration();
    config["SpamDefense:UseEmailInRateLimitKey"] = includeEmail ? "true" : "false";
    var store = new RecordingRateLimitStore();
    var google = new FakeGoogle("{}");
    using var services = Build(config, google, store);
    using var cancellation = new CancellationTokenSource();

    var result = await services.GetRequiredService<ISpamDefenseService>().EvaluateAsync(
      new SpamDefenseRequest(email, ip, null, "token"), cancellation.Token);

    Assert.Equal((expectedKey, 60, cancellation.Token), Assert.Single(store.Requests));
    Assert.Equal(SpamReason.RateLimited, result.Decision.Reason);
    Assert.Equal(19, result.Decision.RetryAfterSeconds);
    Assert.Null(google.Url);
  }

  [Fact]
  public async Task PreviouslyAmbiguousFieldBoundariesUseIndependentCounters()
  {
    using var services = Build(CompositeRateLimitConfiguration());
    var service = services.GetRequiredService<ISpamDefenseService>();
    var first = new SpamDefenseRequest("group:visitor@example.test", "unit-peer", null, null);
    var second = new SpamDefenseRequest("visitor@example.test", "unit-peer:group", null, null);

    Assert.True((await service.EvaluateAsync(first)).Decision.IsAllowed);
    Assert.True((await service.EvaluateAsync(second)).Decision.IsAllowed);
    Assert.Equal(SpamReason.RateLimited, (await service.EvaluateAsync(first)).Decision.Reason);
    Assert.Equal(SpamReason.RateLimited, (await service.EvaluateAsync(second)).Decision.Reason);
  }

  [Theory]
  [InlineData("192.0.2.10")]
  [InlineData("2001:db8::10")]
  public async Task EmailCaseAndWhitespaceVariantsUseTheSameCounter(string ip)
  {
    using var services = Build(CompositeRateLimitConfiguration());
    var service = services.GetRequiredService<ISpamDefenseService>();

    Assert.True((await service.EvaluateAsync(new(" Visitor@EXAMPLE.TEST ", ip, null, null))).Decision.IsAllowed);
    Assert.Equal(SpamReason.RateLimited,
      (await service.EvaluateAsync(new("visitor@example.test", ip, null, null))).Decision.Reason);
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

  [Fact]
  public async Task PublicVerifierConstructorStillSupportsDirectUse()
  {
    using var services = Build(Configuration("V2"));
    using var google = new FakeGoogle("{\"success\":true}");
    using var client = new HttpClient(google, disposeHandler: false)
    {
      BaseAddress = new Uri("https://example.test/api/")
    };
    IRecaptchaVerifier verifier = new RecaptchaVerifier(
      client: new GoogleRecaptchaClient(client),
      settings: services.GetRequiredService<RecaptchaSettingsProvider>());

    var result = await verifier.VerifyAsync(new RecaptchaVerificationRequest("test-token", null));

    Assert.True(result.IsSuccess);
    Assert.Equal("https://example.test/api/siteverify", google.Url);
  }

  [Fact]
  public async Task ActivatorUtilitiesSupportsExistingArgumentsWithABareProvider()
  {
    using var services = Build(Configuration("V2"));
    using var google = new FakeGoogle("{}");
    using var httpClient = new HttpClient(google, disposeHandler: false)
    {
      BaseAddress = new Uri("https://example.test/api/")
    };
    var client = new GoogleRecaptchaClient(httpClient);
    var settings = services.GetRequiredService<RecaptchaSettingsProvider>();
    var provider = new BareServiceProvider();
    var logger = new RecordingVerifierLogger();
    var request = new RecaptchaVerificationRequest("test-token", null);

    var withoutLogger = ActivatorUtilities.CreateInstance<RecaptchaVerifier>(provider, client, settings);
    var withLogger = ActivatorUtilities.CreateInstance<RecaptchaVerifier>(provider, client, settings, logger);

    Assert.False((await withoutLogger.VerifyAsync(request)).IsSuccess);
    Assert.Empty(logger.Entries);
    Assert.False((await withLogger.VerifyAsync(request)).IsSuccess);
    AssertFailureDiagnostic(logger, RecaptchaVersion.V2, "invalid-json", null);
  }

  [Theory]
  [InlineData(RecaptchaVersion.V2, """{"success":false,"success":true}""")]
  [InlineData(RecaptchaVersion.V2, """{"success":true,"success":true}""")]
  [InlineData(RecaptchaVersion.V2, """{"success":true,"Success":true}""")]
  [InlineData(RecaptchaVersion.V3, """{"success":true,"score":0.1,"Score":0.9,"action":"contact_submit"}""")]
  [InlineData(RecaptchaVersion.V3, """{"success":true,"score":0.9,"action":"contact_submit","Action":"contact_submit"}""")]
  [InlineData(RecaptchaVersion.V2, """{"success":true,"hostname":"example.test","Hostname":"example.test"}""")]
  [InlineData(RecaptchaVersion.V2, """{"success":true,"error-codes":["invalid-input-response"],"Error-Codes":[]}""")]
  public async Task RepeatedResponsePropertiesAreReportedAsInvalidJson(RecaptchaVersion version, string body)
  {
    var logger = new RecordingVerifierLogger();
    var google = new FakeGoogle(body);
    using var services = Build(Configuration(version.ToString()), google, logger: logger);

    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", null, version));

    Assert.False(result.IsSuccess);
    Assert.Equal("verify-request-failed", Assert.Single(result.ErrorCodes!));
    AssertFailureDiagnostic(logger, version, "invalid-json", null);
    Assert.Equal(1, google.Calls);
  }

  [Theory]
  [InlineData(HttpStatusCode.ServiceUnavailable, "private-test-marker", "http-status", 503)]
  [InlineData(HttpStatusCode.OK, "", "invalid-json", null)]
  [InlineData(HttpStatusCode.OK, "{\"value\":\"private-test-marker\"", "invalid-json", null)]
  [InlineData(HttpStatusCode.OK, "null", "invalid-json", null)]
  [InlineData(HttpStatusCode.OK, "{}", "invalid-json", null)]
  [InlineData(HttpStatusCode.OK, "{\"success\":null}", "invalid-json", null)]
  public async Task HttpAndJsonFailuresAreSanitizedInDependencyInjection(HttpStatusCode status, string body,
    string category, int? statusCode)
  {
    var google = new FakeGoogle(body, status);
    var logger = new RecordingVerifierLogger();
    using var services = Build(Configuration(), google, logger: logger);

    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", "192.0.2.10"));

    Assert.Equal("verify-request-failed", Assert.Single(result.ErrorCodes!));
    Assert.False(result.IsSuccess);
    AssertFailureDiagnostic(logger, RecaptchaVersion.V3, category, statusCode);
    Assert.Equal(1, google.Calls);
  }

  [Theory]
  [InlineData("timeout")]
  [InlineData("transport-canceled")]
  [InlineData("transport")]
  public async Task ExpectedTransportExceptionsHaveDistinctSanitizedDiagnostics(string category)
  {
    const string privateMessage = "private-test-marker test-token v3-secret 192.0.2.10";
    Exception failure = category switch
    {
      "timeout" => new TaskCanceledException(privateMessage, new TimeoutException(privateMessage)),
      "transport-canceled" => new OperationCanceledException(privateMessage),
      _ => new HttpRequestException(HttpRequestError.NameResolutionError, privateMessage)
    };
    var logger = new RecordingVerifierLogger();
    var google = new FakeGoogle("", failure: failure);
    using var services = Build(Configuration(), google, logger: logger);

    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", "192.0.2.10"));

    Assert.Equal("verify-request-failed", Assert.Single(result.ErrorCodes!));
    Assert.False(result.IsSuccess);
    AssertFailureDiagnostic(logger, RecaptchaVersion.V3, category, null);
    Assert.Equal(1, google.Calls);
  }

  [Fact]
  public async Task ResponseLimitHasItsOwnDiagnostic()
  {
    var google = new FakeGoogle("{\"success\":true}" + new string(' ', 64 * 1024));
    var logger = new RecordingVerifierLogger();
    using var services = Build(Configuration(), google, logger: logger);

    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", null));

    Assert.Equal("verify-request-failed", Assert.Single(result.ErrorCodes!));
    Assert.False(result.IsSuccess);
    AssertFailureDiagnostic(logger, RecaptchaVersion.V3, "response-limit", null);
  }

  [Fact]
  public async Task CallerCancellationProducesNoFailureDiagnostic()
  {
    var cancellation = new CancellationToken(canceled: true);
    var google = new FakeGoogle("{}");
    var logger = new RecordingVerifierLogger();
    using var services = Build(Configuration(), google, logger: logger);

    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
      services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", null), cancellation));

    Assert.Equal(cancellation, error.CancellationToken);
    Assert.Empty(logger.Entries);
    Assert.Equal(0, google.Calls);
  }

  [Fact]
  public async Task ProgrammingErrorsAreNotReportedAsProviderFailures()
  {
    var failure = new InvalidOperationException("Synthetic handler configuration error.");
    var logger = new RecordingVerifierLogger();
    using var services = Build(Configuration(), new FakeGoogle("", failure: failure), logger: logger);

    var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
      services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", null)));

    Assert.Same(failure, error);
    Assert.Empty(logger.Entries);
  }

  [Theory]
  [InlineData("V2", RecaptchaVersion.V2)]
  [InlineData("V3", RecaptchaVersion.V3)]
  public async Task ProviderRejectionKeepsTheExistingErrorCodes(string configuredVersion, RecaptchaVersion version)
  {
    var google = new FakeGoogle("{\"success\":false,\"error-codes\":[\"timeout-or-duplicate\"]}");
    var logger = new RecordingVerifierLogger();
    using var services = Build(Configuration(configuredVersion), google, logger: logger);

    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", null, version));

    Assert.False(result.IsSuccess);
    Assert.Equal("timeout-or-duplicate", Assert.Single(result.ErrorCodes!));
    Assert.Empty(logger.Entries);
    Assert.Equal(1, google.Calls);
  }

  [Theory]
  [InlineData("V2", RecaptchaVersion.V2)]
  [InlineData("V3", RecaptchaVersion.V3)]
  public async Task SuccessWithProviderErrorsIsRejected(string configuredVersion, RecaptchaVersion version)
  {
    var google = new FakeGoogle(
      "{\"success\":true,\"score\":0.9,\"action\":\"contact_submit\",\"error-codes\":[\"private-test-marker\"]}");
    var logger = new RecordingVerifierLogger();
    using var services = Build(Configuration(configuredVersion), google, logger: logger);

    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", null, version));

    Assert.False(result.IsSuccess);
    Assert.Equal("verify-request-failed", Assert.Single(result.ErrorCodes!));
    AssertFailureDiagnostic(logger, version, "inconsistent-response", null);
  }

  [Theory]
  [InlineData("0", "0", null)]
  [InlineData("0.5", "0.5", null)]
  [InlineData("1", "0.5", null)]
  [InlineData("0.4", "0.5", "low-score")]
  [InlineData("-0.1", "0", "low-score")]
  [InlineData("1e309", "0.5", "low-score")]
  [InlineData(null, "0.5", "low-score")]
  [InlineData("1.1", "0.5", "verify-request-failed")]
  public async Task V3PreservesScoreBoundariesAndRejectsOutOfRangeScores(string? score, string threshold,
    string? failure)
  {
    var config = Configuration();
    config["RecaptchaSettings:V3:Validations:ScoreThreshold"] = threshold;
    var scoreField = score is null ? "" : $",\"score\":{score}";
    var google = new FakeGoogle($"{{\"success\":true,\"action\":\"contact_submit\"{scoreField}}}");
    var logger = new RecordingVerifierLogger();
    using var services = Build(config, google, logger: logger);

    var result = await services.GetRequiredService<IRecaptchaVerifier>().VerifyAsync(new("test-token", null));

    Assert.Equal(failure is null, result.IsSuccess);
    if (failure is null)
    {
      Assert.Empty(result.ErrorCodes!);
    }
    else
    {
      Assert.Equal(failure, Assert.Single(result.ErrorCodes!));
    }

    if (failure == "verify-request-failed")
    {
      AssertFailureDiagnostic(logger, RecaptchaVersion.V3, "invalid-score", null);
    }
    else
    {
      Assert.Empty(logger.Entries);
    }
  }

  private static void AssertFailureDiagnostic(RecordingVerifierLogger logger, RecaptchaVersion version, string category,
    int? statusCode)
  {
    var entry = Assert.Single(logger.Entries);
    Assert.Equal(LogLevel.Warning, entry.Level);
    Assert.Null(entry.Exception);
    Assert.Equal("siteverify", entry.Fields["Operation"]);
    Assert.Equal(version, entry.Fields["Version"]);
    Assert.Equal(category, entry.Fields["FailureCategory"]);
    Assert.Equal(statusCode, entry.Fields["StatusCode"]);
    Assert.Equal(new[] { "FailureCategory", "Operation", "StatusCode", "Version", "{OriginalFormat}" },
      entry.Fields.Keys.Order(StringComparer.Ordinal));
    Assert.DoesNotContain("private-test-marker", entry.Message);
    Assert.DoesNotContain("test-token", entry.Message);
    Assert.DoesNotContain("v3-secret", entry.Message);
    Assert.DoesNotContain("192.0.2.10", entry.Message);
  }

  private sealed class BareServiceProvider : IServiceProvider
  {
    public object? GetService(Type serviceType) => null;
  }

  private sealed class RecordingVerifierLogger : ILogger<RecaptchaVerifier>
  {
    public List<(LogLevel Level, string Message, Exception? Exception, IReadOnlyDictionary<string, object?> Fields)>
      Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
      Func<TState, Exception?, string> formatter)
    {
      var properties = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<string, object?>>>(state);
      Entries.Add((logLevel, formatter(state, exception), exception, properties.ToDictionary(p => p.Key, p => p.Value)));
    }
  }

  private sealed class RecordingRateLimitStore : IRateLimitStore
  {
    public List<(string Key, int WindowSeconds, CancellationToken CancellationToken)> Requests { get; } = [];

    public Task<RateLimitResult> IncrementAsync(string key, int windowSeconds, CancellationToken cancellationToken)
    {
      Requests.Add((key, windowSeconds, cancellationToken));
      return Task.FromResult(new RateLimitResult(true, 19));
    }
  }

  private sealed class FakeGoogle(string json, HttpStatusCode status = HttpStatusCode.OK, Exception? failure = null)
    : HttpMessageHandler
  {
    public string? Url { get; private set; }
    public string? Form { get; private set; }
    public int Calls { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Calls++;
      Url = request.RequestUri!.ToString();
      Form = await request.Content!.ReadAsStringAsync(cancellationToken);
      if (failure is not null)
      {
        throw failure;
      }

      return new HttpResponseMessage(status) { Content = new StringContent(json) };
    }
  }
}
