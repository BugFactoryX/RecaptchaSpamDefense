using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RecaptchaSpamDefense.AspNetCore.Mvc.Composition;
using RecaptchaSpamDefense.AspNetCore.Mvc.TagHelpers;
using RecaptchaSpamDefense.Core.Composition;
using RecaptchaSpamDefense.Core.Options;
using RecaptchaSpamDefense.Core.Recaptcha;
using RecaptchaSpamDefense.Core.Spam;
using RecaptchaSpamDefense.Core.Infrastructure.Spam;

namespace RecaptchaSpamDefense.AspNetCore.Mvc.Tests;

public sealed class RenderingTests
{
  internal static Dictionary<string, string?> Config(string defaultVersion = "V3") => new()
  {
    ["RecaptchaSettings:DefaultVersion"] = defaultVersion,
    ["RecaptchaSettings:V2:Enabled"] = "true",
    ["RecaptchaSettings:V2:Keys:SiteKey"] = "public-v2",
    ["RecaptchaSettings:V2:Keys:SecretKey"] = "secret-v2-never-render",
    ["RecaptchaSettings:V3:Enabled"] = "true",
    ["RecaptchaSettings:V3:Keys:SiteKey"] = "public-v3",
    ["RecaptchaSettings:V3:Keys:SecretKey"] = "secret-v3-never-render",
    ["RecaptchaSettings:V3:Validations:ExpectedAction"] = "contact_submit",
    ["SpamDefense:MaxAttempts"] = "5",
    ["SpamDefense:WindowSeconds"] = "60",
    ["SpamDefense:RequireRecaptchaToken"] = "true",
    ["SpamDefense:UseEmailInRateLimitKey"] = "true"
  };

  private static ServiceProvider Build(Dictionary<string, string?> config)
  {
    var services = new ServiceCollection();
    var configuration = new ConfigurationBuilder().AddInMemoryCollection(config).Build();
    services.AddRecaptcha(configuration);
    services.AddRecaptchaSpamDefenseMvc(configuration);
    services.AddRecaptchaSpamDefenseMvc(configuration);
    Assert.Single(services.Where(d => d.ServiceType == typeof(IRecaptchaVerifier)));
    Assert.Single(services.Where(d => d.ServiceType == typeof(ISpamDefenseService)));
    Assert.Single(services.Where(d => d.ServiceType == typeof(IRateLimitStore)));
    return services.BuildServiceProvider();
  }

  private static string Render(ServiceProvider services, RecaptchaVersion version, HttpContext? http = null)
  {
    var helper = services.GetRequiredService<RecaptchaTagHelper>();
    helper.Version = version;
    helper.ViewContext = new ViewContext { HttpContext = http ?? new DefaultHttpContext() };
    var context = new TagHelperContext(new TagHelperAttributeList(), new Dictionary<object, object>(), Guid.NewGuid().ToString());
    var output = new TagHelperOutput("recaptcha", new TagHelperAttributeList(),
      (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
    helper.Process(context, output);
    using var writer = new StringWriter();
    output.WriteTo(writer, HtmlEncoder.Default);
    return writer.ToString();
  }

  [Theory]
  [InlineData("V3", RecaptchaVersion.V2, "V2", "public-v2")]
  [InlineData("V2", RecaptchaVersion.V3, "V3", "public-v3")]
  [InlineData("V3", RecaptchaVersion.Default, "V3", "public-v3")]
  [InlineData("V2", RecaptchaVersion.Default, "V2", "public-v2")]
  public void RendersSelectedPublicSettingsOnly(string defaultVersion, RecaptchaVersion version, string expectedVersion, string key)
  {
    using var services = Build(Config(defaultVersion));
    var html = Render(services, version);
    Assert.Contains($"data-rsd=\"{expectedVersion}\"", html);
    Assert.Contains($"data-sitekey=\"{key}\"", html);
    Assert.Contains("name=\"RecaptchaToken\"", html);
    Assert.Contains("value=\"\"", html);
    Assert.DoesNotContain("secret-v2", html);
    Assert.DoesNotContain("secret-v3", html);
    Assert.DoesNotContain("SecretKey", html);
    Assert.DoesNotContain("name=\"Version\"", html);

    if (expectedVersion == "V3")
    {
      Assert.Contains("data-action=\"contact_submit\"", html);
    }
  }

  [Fact]
  public void MultipleFormsShareOneScriptAndRespectPathBase()
  {
    using var services = Build(Config());
    var http = new DefaultHttpContext();
    http.Request.PathBase = "/demo";
    var first = Render(services, RecaptchaVersion.V2, http);
    var second = Render(services, RecaptchaVersion.V3, http);
    Assert.Contains("/demo/recaptcha.js", first);
    Assert.DoesNotContain("<script", second);
    Assert.Single(services.GetServices<RecaptchaTagHelper>());
  }

  [Fact]
  public void PublicKeysAreHtmlEncoded()
  {
    var config = Config();
    config["RecaptchaSettings:V2:Keys:SiteKey"] = "\"><script>alert(1)</script>";
    using var services = Build(config);
    var html = Render(services, RecaptchaVersion.V2);
    Assert.Contains("&quot;&gt;&lt;script&gt;", html);
    Assert.DoesNotContain("<script>alert", html);
  }

  [Fact]
  public void DisabledVersionCannotRender()
  {
    var config = Config();
    config["RecaptchaSettings:V2:Enabled"] = "false";
    using var services = Build(config);
    var error = Assert.Throws<OptionsValidationException>(() => Render(services, RecaptchaVersion.V2));
    Assert.Contains("V2 is missing or disabled", error.Message);
  }
}
