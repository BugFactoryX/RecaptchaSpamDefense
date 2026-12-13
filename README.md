# RecaptchaSpamDefense

reCAPTCHA V2 checkbox and V3 verification for .NET 10, with ASP.NET Core MVC integration and a runnable demo. **V2 and V3 can run in the same application and on the same page, in separate forms.** Each form and server endpoint can select its version. Omit the selection to use `DefaultVersion`.

## Projects

```text
Package/
  RecaptchaSpamDefense.Core/           # Named configuration, verification, spam defense
  RecaptchaSpamDefense.AspNetCore.Mvc/ # Tag Helper, browser script, and MVC demo
Tests/
  RecaptchaSpamDefense.Core.Tests/
  RecaptchaSpamDefense.AspNetCore.Mvc.Tests/
Demo/
  RecaptchaSpamDefense.Web/            # Retained Bootstrap assets
```

The solution contains the two projects under `Package/` and the two xUnit projects under `Tests/`. See the [architecture and request flow](docs/architecture.md).

## Configuration

Use the [MVC project](Package/RecaptchaSpamDefense.AspNetCore.Mvc/RecaptchaSpamDefense.AspNetCore.Mvc.csproj) to run the demo and see a complete integration. Core is packable and the MVC project currently builds as a non-packable Web host. When reusing the helper in another host, make the script available at `/recaptcha.js` beneath that host's `PathBase`.

Use the following configuration, also present in the [demo's appsettings.json](Package/RecaptchaSpamDefense.AspNetCore.Mvc/appsettings.json).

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

For a single-version application, disable or omit the unused version and select the enabled version as the default. The [configuration reference](docs/configuration.md) explains startup checks, named options, and legacy settings.

The example uses placeholder keys. Register separate V2 checkbox and V3 keys for your host, allowing `localhost` for development. Set development credentials through user secrets or environment variables.

```powershell
dotnet user-secrets set "RecaptchaSettings:V2:Keys:SiteKey" "YOUR_REAL_V2_SITE_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
dotnet user-secrets set "RecaptchaSettings:V2:Keys:SecretKey" "YOUR_REAL_V2_SECRET_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
dotnet user-secrets set "RecaptchaSettings:V3:Keys:SiteKey" "YOUR_REAL_V3_SITE_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
dotnet user-secrets set "RecaptchaSettings:V3:Keys:SecretKey" "YOUR_REAL_V3_SECRET_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
```

## Program.cs

```csharp
using RecaptchaSpamDefense.AspNetCore.Mvc.Composition;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRecaptchaSpamDefenseMvc(builder.Configuration);

var app = builder.Build();
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets(); // Serves /recaptcha.js from the demo's wwwroot.
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")
   .WithStaticAssets();
app.Run();
```

`AddRecaptchaSpamDefenseMvc` registers MVC, Core, and the Tag Helper. For a host that composes them separately, use `AddControllersWithViews`, `AddRecaptcha(configuration)`, and `AddRecaptchaMvc`. The helper registration is idempotent. Standard Razor Tag Helper discovery uses the import below.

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

Submit through a normal submit button or `form.requestSubmit()` so the V3 handler runs. The script respects native HTML validation and MVC jQuery unobtrusive validation. It uses `requestSubmit` after obtaining the token to preserve the submitter and other submit handlers. Custom AJAX code must consume the token on that second submit event. After inserting a partial view dynamically, call `window.recaptchaSpamDefense.init()` on a page that already loaded the script. Let the installed helper own the widgets it renders.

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

`SpamDefenseService` forwards the selected version/action to `IRecaptchaVerifier` and maps failure codes to spam reasons. Use the composite service when you also need the honeypot, rate limit, and token requirement.

## Demo flow

Run `dotnet run --project Package/RecaptchaSpamDefense.AspNetCore.Mvc`, then open the URL printed by ASP.NET Core. Configure real development keys first for live verification.

- `/` presents separate **Open V2 Demo** and **Open V3 Demo** cards and documents `<recaptcha />` default selection.
- `GET /recaptcha/v2` renders `<recaptcha version="V2" />`. The checkbox produces `RecaptchaToken`. The matching POST calls the Core spam service with `RecaptchaVersion.V2` after antiforgery and model validation.
- `GET /recaptcha/v3` renders `<recaptcha version="V3" />`. A valid submit triggers fresh token generation for `contact_submit` with the sample settings. The matching POST calls the same spam service with `RecaptchaVersion.V3`.
- Each page displays the outcome and available non-sensitive score/action information. A rate-limited submission returns `429` and `Retry-After`. Every returned form starts with an empty token.

## Compatibility

Existing `IRecaptchaVerifier.VerifyAsync`, `ISpamDefenseService.EvaluateAsync`, explicit V2/V3 enum values, and positional request arguments are preserved. `RecaptchaVersion.Default = 0` and an optional verification-request version add default selection. `SpamDefenseRequest.Version` and `.Action` are optional init properties, preserving the original positional constructor/deconstruction.

`RecaptchaVerifier` takes `GoogleRecaptchaClient` and `RecaptchaSettingsProvider`. `SpamDefenseService` takes the rate-limit store, verifier, and spam options. Consumers using the interfaces can continue to use DI. The verifier and spam service are transient so the typed HTTP client can use the configured handler lifetime.

For custom rate-limit stores and host deployments, see the [key compatibility, capacity and upgrade guidance](docs/rate-limit.md).

The `siteverify` operation uses one time budget for sending, reading and deserializing. The typed client defaults to 10 seconds. A custom `HttpClient` set to `Timeout.InfiniteTimeSpan` relies on the supplied cancellation token. The Google response body is capped at 64 KiB.

## Verification

Run from the repository root with a .NET SDK that supports `net10.0` and `.slnx`, the .NET 10 runtimes, and a Node.js release with the built-in test runner.

```powershell
dotnet build RecaptchaSpamDefense.slnx
dotnet test RecaptchaSpamDefense.slnx --no-build
node --test Tests/RecaptchaSpamDefense.AspNetCore.Mvc.Tests/recaptcha.test.js
```

For a focused xUnit run, pass one of the test projects from the project tree to `dotnet test`. The automated tests use fake Google HTTP handlers and browser APIs. Live verification requires real development credentials and a browser. Use the [verification matrix](docs/engineering-guidelines.md#verification-and-review) to select tests for a change.

## Contributing

Start with the [repository instructions](AGENTS.md) and follow their links for the area you are changing.
