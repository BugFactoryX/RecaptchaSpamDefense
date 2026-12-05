# RecaptchaSpamDefense

reCAPTCHA V2 checkbox and V3 verification for .NET 10, with a separate ASP.NET Core MVC integration. **V2 and V3 can run in the same application and on the same page, in separate forms.** Each form and server endpoint can select its version; `DefaultVersion` only applies when no version is specified.

## Projects

```text
Package/
  RecaptchaSpamDefense.Core/           # Named configuration, verification, spam defense
  RecaptchaSpamDefense.AspNetCore.Mvc/ # Tag Helper and packaged browser script
Demo/
  RecaptchaSpamDefense.Web/            # MVC homepage and /recaptcha/v2, /recaptcha/v3
Tests/
  RecaptchaSpamDefense.Core.Tests/
  RecaptchaSpamDefense.AspNetCore.Mvc.Tests/
```

Core has no MVC dependency. Both MVC demo POST actions call the existing `IRecaptchaVerifier`; `GoogleRecaptchaClient` is the only Google siteverify implementation.

## Configuration: both versions and a default

Reference `RecaptchaSpamDefense.AspNetCore.Mvc` from your MVC project (it references Core). In this repository, use a project reference to `Package/RecaptchaSpamDefense.AspNetCore.Mvc/RecaptchaSpamDefense.AspNetCore.Mvc.csproj`.

Use the following configuration, also present in the demo's `appsettings.json`:

```json
{
  "RecaptchaSettings": {
    "DefaultVersion": "V3",
    "V2": {
      "Enabled": true,
      "Keys": {
        "SiteKey": "YOUR_V2_SITE_KEY",
        "SecretKey": "YOUR_V2_SECRET_KEY"
      },
      "Validations": {
        "ValidateHostname": false,
        "ExpectedHostname": "localhost"
      }
    },
    "V3": {
      "Enabled": true,
      "Keys": {
        "SiteKey": "YOUR_V3_SITE_KEY",
        "SecretKey": "YOUR_V3_SECRET_KEY"
      },
      "Validations": {
        "ScoreThreshold": 0.5,
        "ExpectedAction": "contact_submit",
        "ValidateHostname": false,
        "ExpectedHostname": "localhost"
      }
    }
  },
  "SpamDefense": {
    "MaxAttempts": 5,
    "WindowSeconds": 60,
    "UseEmailInRateLimitKey": true,
    "RequireRecaptchaToken": true
  }
}
```

`DefaultVersion` must select an enabled V2 or V3 configuration. Enabled configurations require their own site/secret keys. Missing versions are disabled; a present legacy version section without `Enabled` is enabled. Invalid enabled settings fail startup, and requesting a missing/disabled version produces an `OptionsValidationException` naming that version. There is no automatic fallback to a different version.

For a single-version application, disable or omit the unused version and select the enabled version as the default. V3 also requires `ExpectedAction`; its score must be between 0 and 1. Hostname validation is available for both versions and requires `ExpectedHostname` when enabled.

The example keys are placeholders, not working credentials. Register separate V2 checkbox and V3 keys for your host, allowing `localhost` for development. Store actual secret keys in user secrets or environment variables, rather than committing them:

```powershell
dotnet user-secrets set "RecaptchaSettings:V2:Keys:SiteKey" "YOUR_REAL_V2_SITE_KEY" --project Demo/RecaptchaSpamDefense.Web
dotnet user-secrets set "RecaptchaSettings:V2:Keys:SecretKey" "YOUR_REAL_V2_SECRET_KEY" --project Demo/RecaptchaSpamDefense.Web
dotnet user-secrets set "RecaptchaSettings:V3:Keys:SiteKey" "YOUR_REAL_V3_SITE_KEY" --project Demo/RecaptchaSpamDefense.Web
dotnet user-secrets set "RecaptchaSettings:V3:Keys:SecretKey" "YOUR_REAL_V3_SECRET_KEY" --project Demo/RecaptchaSpamDefense.Web
```

The corresponding environment-variable name is, for example, `RecaptchaSettings__V3__Keys__SecretKey`. The helper emits only the public site key, selected version, and V3 action. It never serializes options or secret keys to the browser.

## Program.cs

```csharp
using RecaptchaSpamDefense.Core.Composition;
using RecaptchaSpamDefense.AspNetCore.Mvc.Composition;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddRecaptcha(builder.Configuration);
builder.Services.AddRecaptchaMvc();

var app = builder.Build();
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets(); // Serves the MVC package's _content/.../recaptcha.js asset.
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")
   .WithStaticAssets();
app.Run();
```

`AddRecaptchaMvc` can be called repeatedly without duplicate helper registrations. It does not call `AddRecaptcha` or replace the application's MVC registration. Standard Razor Tag Helper discovery uses the import below.

## Razor usage

Add to `Views/_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper *, RecaptchaSpamDefense.AspNetCore.Mvc
```

Configured default (V3 with the configuration above):

```cshtml
<form asp-controller="Contact" asp-action="Default" method="post">
    <recaptcha />
    <button type="submit">Submit</button>
</form>
```

Explicit V2 and V3, including on the same page:

```cshtml
<form asp-controller="Contact" asp-action="V2" method="post">
    <recaptcha version="V2" />
    <button type="submit">Submit with V2</button>
</form>

<form asp-controller="Contact" asp-action="V3" method="post">
    <recaptcha version="V3" />
    <button type="submit">Submit with V3</button>
</form>
```

Use one helper inside each protected form. It emits an empty hidden field named **`RecaptchaToken`**. A custom binding name is supported, e.g. `<recaptcha version="V2" field-name="Contact.RecaptchaToken" />`. Do not add a second hidden field with the same name. The Form Tag Helper supplies antiforgery protection for POST forms.

The helper includes the package's deferred script once per response. That script loads Google's `api.js?render=explicit` once and renders each widget separately, using `size: "normal"` for V2 and `size: "invisible"` for V3. V3 uses the client ID returned by `grecaptcha.render` when executing. This is Google's [documented explicit V3 rendering API](https://developers.google.com/recaptcha/docs/faq#how-can-i-customize-recaptcha-v3).

V2 callbacks populate/clear the token when completed, expired, or errored. V3 obtains a new token just before each valid submission, using `ExpectedAction`; it does not generate a token on page load. Google [documents the short token lifetime and submit-time execution](https://developers.google.com/recaptcha/docs/v3). Pending requests block duplicate clicks; failures leave the form available for retry. The helper displays client errors and leaves the V3 badge visible.

Submit through a normal submit button or `form.requestSubmit()`. Calling native `form.submit()` bypasses submit event listeners and therefore V3 token generation. The script respects native HTML validation and MVC jQuery unobtrusive validation. It uses `requestSubmit` after obtaining the token to preserve the submitter and other submit handlers. Custom AJAX code must consume the token on that second submit event. After inserting a partial view dynamically, call `window.recaptchaSpamDefense.init()`; the loader must already be loaded on that page. Do not separately render the same widgets with another library.

## Controller POST examples

This complete example accepts the token field generated by the helper. Add normal application fields/validation and business logic as needed. The demo has a full Name/Email/Message model, dedicated views, and validation messages.

```csharp
using Microsoft.AspNetCore.Mvc;
using RecaptchaSpamDefense.Core.Recaptcha;

public sealed class ContactForm
{
    public string? RecaptchaToken { get; set; }
}

public sealed class ContactController(IRecaptchaVerifier verifier) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> V2(ContactForm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await verifier.VerifyAsync(new RecaptchaVerificationRequest(
            Token: model.RecaptchaToken,
            RemoteIp: HttpContext.Connection.RemoteIpAddress?.ToString(),
            Version: RecaptchaVersion.V2), ct);
        if (!result.IsSuccess) return BadRequest("reCAPTCHA verification failed.");
        return Ok(new { result.IsSuccess });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> V3(ContactForm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await verifier.VerifyAsync(new RecaptchaVerificationRequest(
            Token: model.RecaptchaToken,
            RemoteIp: HttpContext.Connection.RemoteIpAddress?.ToString(),
            Version: RecaptchaVersion.V3), ct);
        // Core enforces configured ExpectedAction, ScoreThreshold and hostname policy.
        if (!result.IsSuccess) return BadRequest("reCAPTCHA verification failed.");
        return Ok(new { result.IsSuccess, result.Score, result.Action });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Default(ContactForm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await verifier.VerifyAsync(new RecaptchaVerificationRequest(
            Token: model.RecaptchaToken,
            RemoteIp: HttpContext.Connection.RemoteIpAddress?.ToString()), ct);
        // Omitted Version uses the configured default, matching <recaptcha />.
        if (!result.IsSuccess) return BadRequest("reCAPTCHA verification failed.");
        return Ok(new { result.IsSuccess });
    }
}
```

The server endpoint must choose the expected version. **Do not bind `RecaptchaVerificationRequest` or `SpamDefenseRequest` directly from browser input.** Build the request in the action; ignore any client-supplied version, action, score or success flag. An optional server-supplied `RecaptchaVerificationRequest.Action` overrides the configured V3 action; otherwise Core always checks the configured action. The helper uses the configured action, so any override must agree with the token-generation action.

For the composite honeypot/rate-limit service, set the expected version on the request in server code:

```csharp
var result = await spamDefense.EvaluateAsync(new SpamDefenseRequest(
    Email: email,
    RemoteIp: HttpContext.Connection.RemoteIpAddress?.ToString(),
    Honeypot: honeypot,
    RecaptchaToken: submittedToken)
{
    Version = RecaptchaVersion.V2 // Or V3; omit for configured default.
}, cancellationToken);

if (!result.Decision.IsAllowed)
    return BadRequest(result.Decision.Message);
```

`SpamDefenseService` no longer reads `IOptions<RecaptchaSettings>.Value`. It forwards the selected version/action to `IRecaptchaVerifier` and maps failure codes to spam reasons. Core alone checks Google success, hostname, V3 action and V3 score. Rate limiting remains in-memory per process; direct `IRecaptchaVerifier` calls do not apply the composite spam checks.

## Demo flow

Run `dotnet run --project Demo/RecaptchaSpamDefense.Web`, then open the URL printed by ASP.NET Core. Configure real keys first for live verification.

- `/` presents separate **Open V2 Demo** and **Open V3 Demo** cards and documents `<recaptcha />` default selection.
- `GET /recaptcha/v2` renders `<recaptcha version="V2" />`. The checkbox produces `RecaptchaToken`; POST validates antiforgery/model fields, then calls Core with `RecaptchaVersion.V2`. Core uses the V2 secret for Google siteverify and checks success and any configured hostname policy.
- `GET /recaptcha/v3` renders `<recaptcha version="V3" />`. A valid submit triggers fresh token generation for `contact_submit`; POST calls Core with `RecaptchaVersion.V3`. Core uses the V3 secret and checks Google success, action, score, and any configured hostname policy.
- Each page displays success/failure and available non-sensitive score/action information. No demo messages are stored or sent. Every returned form starts with an empty token.

## Compatibility and configuration architecture

`RecaptchaSettings` remains the version-specific options type, resolved through `IOptionsMonitor<RecaptchaSettings>.Get("V2")` or `.Get("V3")`. `RecaptchaDefaults` contains only the default-version policy. `RecaptchaSettingsProvider` is the shared concrete resolver used by the verifier and helper. No version's settings are copied into unnamed options.

Existing `IRecaptchaVerifier.VerifyAsync`, `ISpamDefenseService.EvaluateAsync`, explicit V2/V3 enum values, and positional request arguments are preserved. `RecaptchaVersion.Default = 0` and an optional verification-request version add default selection. `SpamDefenseRequest.Version` and `.Action` are optional init properties, preserving the original positional constructor/deconstruction.

The legacy `RecaptchaSettings:Default:VersionName` selects the default when `DefaultVersion` is absent. Legacy `Default:Validations` provide inherited values, overridden by explicit per-version settings, including `false` and `0`. Legacy default keys apply only to the matching legacy version. Ambiguous default keys with no valid `Default:VersionName` are not shared across versions. `VersionName` is inferred from each named section and need not be repeated. The `Named.Default` constant remains for legacy configuration; new consumers should resolve defaults with `RecaptchaSettingsProvider`, not `.Get("Default")` or unnamed options.

Concrete service constructors changed to remove the invalid unnamed-options dependency: `RecaptchaVerifier` now accepts `GoogleRecaptchaClient` and `RecaptchaSettingsProvider`; `SpamDefenseService` accepts the rate-limit store, verifier, and spam options only. Consumers using the interfaces and DI require no constructor changes. Verifier/spam services are transient so the typed HTTP client is not captured by a singleton.

## Verification

```powershell
dotnet build RecaptchaSpamDefense.slnx
dotnet test RecaptchaSpamDefense.slnx --no-build
node --test Tests/RecaptchaSpamDefense.AspNetCore.Mvc.Tests/recaptcha.test.js
```

Core tests cover version selection, coexistence, legacy configuration, missing/disabled versions, startup validation, secret selection, hostname/action/score checks and the old unnamed-options failure. MVC tests render the actual helper and exercise GET/POST, antiforgery, static assets and Core verification through `WebApplicationFactory`. Google HTTP requests are intercepted by fake handlers. The Node tests exercise the shipped browser script with a DOM/API harness, including multiple forms, expiry, token freshness, submitter preservation, double clicks and retries. None of these tests call Google; live end-to-end verification requires real credentials and a browser.
