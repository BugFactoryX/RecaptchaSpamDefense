# RecaptchaSpamDefense

## Project Overview

A .NET 10 library and ASP.NET Core MVC reference implementation for protecting web forms with server-side Google reCAPTCHA v2 and v3 verification. The runnable demo supports each version on its own or both versions in separate forms on the same page.

[Quick Start](#quick-start) · [Configuration](#configuration) · [Usage](#usage) · [Testing](#testing)

## Technology Stack & Badges

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
[![C#](https://img.shields.io/badge/C%23-512BD4?style=flat-square)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview?view=aspnetcore-10.0)
[![Google reCAPTCHA V2](https://img.shields.io/badge/reCAPTCHA-V2-4285F4?style=flat-square&logo=google&logoColor=white)](https://developers.google.com/recaptcha/docs/display)
[![Google reCAPTCHA V3](https://img.shields.io/badge/reCAPTCHA-V3-4285F4?style=flat-square&logo=google&logoColor=white)](https://developers.google.com/recaptcha/docs/v3)
[![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?style=flat-square&logo=javascript&logoColor=black)](https://developer.mozilla.org/en-US/docs/Web/JavaScript)
[![xUnit](https://img.shields.io/badge/xUnit-tests-2E7D32?style=flat-square)](https://xunit.net/)

## Key Features

- Independent V2 and V3 keys and configuration.
- One Razor Tag Helper and one script loader for separate widgets on the same page.
- Server-side token verification with configurable V3 action and score checks.
- Optional honeypot, rate limiting, and token checks through the composite spam service.

## Architecture

```mermaid
flowchart LR
    Browser --> MVC["MVC / Tag Helper"]
    MVC --> Core["Core · optional spam checks and rate limit"]
    Core --> Google["Google reCAPTCHA API"]
```

The optional spam service checks the honeypot and rate limit before sending an eligible token to Google for verification. Rate-limit counters are process-local. See the [rate-limit deployment considerations](docs/rate-limit.md#deployment-decision) for hosting details.

<a name="demo-flow"></a>

## Quick Start

Install Git and the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Node.js is needed for the JavaScript tests.

### 1. Clone and build

```bash
git clone https://github.com/BugFactoryX/RecaptchaSpamDefense.git
cd RecaptchaSpamDefense
```

```bash
dotnet restore RecaptchaSpamDefense.slnx
dotnet build RecaptchaSpamDefense.slnx -c Release
```

### 2. Add development keys

Register a key pair for each enabled version in Google reCAPTCHA and allow `localhost` for the demo. From the repository root, store the keys in the MVC project's ASP.NET Core User Secrets.

```bash
dotnet user-secrets set "RecaptchaSettings:V2:Keys:SiteKey" "YOUR_V2_SITE_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
dotnet user-secrets set "RecaptchaSettings:V2:Keys:SecretKey" "YOUR_V2_SECRET_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
dotnet user-secrets set "RecaptchaSettings:V3:Keys:SiteKey" "YOUR_V3_SITE_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
dotnet user-secrets set "RecaptchaSettings:V3:Keys:SecretKey" "YOUR_V3_SECRET_KEY" --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
```

For a single-version setup, use the configuration table below and enter keys only for the enabled version. Site keys are public. Secret keys belong on the server.

### 3. Run the demo

```bash
dotnet run --project Package/RecaptchaSpamDefense.AspNetCore.Mvc
```

Open [the demo home](http://localhost:5184), [the V2 checkbox form](http://localhost:5184/recaptcha/v2), or [the V3 form](http://localhost:5184/recaptcha/v3). The [HTTPS launch profile](Package/RecaptchaSpamDefense.AspNetCore.Mvc/Properties/launchSettings.json) also listens on [https://localhost:7169](https://localhost:7169).

## Configuration

The [demo appsettings.json](Package/RecaptchaSpamDefense.AspNetCore.Mvc/appsettings.json) enables both versions. Set `DefaultVersion` to an enabled version for requests and helpers that omit a version.

| `V2:Enabled` | `V3:Enabled` | `DefaultVersion` under `RecaptchaSettings` |
| --- | --- | --- |
| `true` | `false` | `V2` |
| `false` | `true` | `V3` |
| `true` | `true` | `V2` or `V3` |

Each enabled version uses its own `Keys:SiteKey` and `Keys:SecretKey`. The demo uses `V3:Validations:ExpectedAction` of `contact_submit` and `V3:Validations:ScoreThreshold` of `0.5`. See [configuration and compatibility](docs/configuration.md) for all settings.

## Usage

The [Core project](Package/RecaptchaSpamDefense.Core/RecaptchaSpamDefense.Core.csproj) can be packed locally. Use the ASP.NET Core MVC integration from this repository's source.

Register `builder.Services.AddRecaptchaSpamDefenseMvc(builder.Configuration)` and import the helpers in `Views/_ViewImports.cshtml`. See [MVC integration](docs/architecture.md#mvc-integration) for namespaces and static assets.

```cshtml
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper *, RecaptchaSpamDefense.AspNetCore.Mvc
```

Use one helper per form. `<recaptcha />` uses `DefaultVersion`. To place V2 and V3 on the same page, give each version its own form and action.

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

The helper submits a hidden `RecaptchaToken` field. Choose the expected version in server code. This V2 action uses the composite spam service and maps a rate limit to HTTP `429` with `Retry-After` in seconds when available.

```csharp
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RecaptchaSpamDefense.Core.Domain;
using RecaptchaSpamDefense.Core.Recaptcha;
using RecaptchaSpamDefense.Core.Spam;

public sealed class ContactController(ISpamDefenseService spamDefense) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> V2([FromForm] string? recaptchaToken, CancellationToken cancellationToken)
    {
        var request = new SpamDefenseRequest(
            Email: null,
            RemoteIp: HttpContext.Connection.RemoteIpAddress?.ToString(),
            Honeypot: null,
            RecaptchaToken: recaptchaToken)
        {
            Version = RecaptchaVersion.V2
        };

        var result = await spamDefense.EvaluateAsync(request, cancellationToken);

        if (result.Decision.Reason == SpamReason.RateLimited)
        {
            if (result.Decision.RetryAfterSeconds is int seconds)
            {
                Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
            }

            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        if (!result.Decision.IsAllowed)
        {
            return BadRequest("reCAPTCHA verification failed.");
        }

        return Ok();
    }
}
```

For the V3 action, set `Version` to `RecaptchaVersion.V3`. The [demo controller](Package/RecaptchaSpamDefense.AspNetCore.Mvc/Controllers/RecaptchaController.cs) shows both actions and a full form model.

<a name="verification"></a>

## Testing

Run these commands from the repository root. Automated tests use simulated Google responses and browser APIs, so they run without Google keys.

```bash
dotnet test RecaptchaSpamDefense.slnx -c Release
```

```bash
node --test Tests/RecaptchaSpamDefense.AspNetCore.Mvc.Tests/recaptcha.test.js
```

For a live integration check, configure development keys and submit the enabled demo forms in a browser.

## Documentation

- [Configuration, legacy compatibility, and credentials](docs/configuration.md)
- [Architecture, MVC integration, and HTTP behavior](docs/architecture.md)
- [Rate limits and deployment considerations](docs/rate-limit.md)
- [Repository instructions](AGENTS.md)

## License

[MIT license](LICENSE.txt)
