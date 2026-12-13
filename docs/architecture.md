# Architecture

RecaptchaSpamDefense combines server-side Google reCAPTCHA verification and optional spam screening with an ASP.NET Core MVC integration. The solution targets `net10.0` and contains these four projects.

```mermaid
flowchart LR
    MvcTests["MVC xUnit tests"] --> Mvc["ASP.NET Core MVC and demo"]
    CoreTests["Core xUnit tests"] --> Core["RecaptchaSpamDefense.Core"]
    Mvc --> Core
```

The arrows show direct project references. [`RecaptchaSpamDefense.slnx`](../RecaptchaSpamDefense.slnx) defines solution membership. `Demo/RecaptchaSpamDefense.Web/` contains Bootstrap assets and has no project file. The runnable demo lives in the MVC project.

## Component ownership

| Component | Responsibility |
| --- | --- |
| [Core](../Package/RecaptchaSpamDefense.Core/RecaptchaSpamDefense.Core.csproj) | Public verification and spam contracts, named options, deterministic validation of Google replies, spam decisions and process-local rate limiting. The project is packable. |
| [ASP.NET Core MVC](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/RecaptchaSpamDefense.AspNetCore.Mvc.csproj) | Executable demo host, controllers, Razor Tag Helper, validation, and browser assets. The project is currently marked `IsPackable=false`. |
| [Core tests](../Tests/RecaptchaSpamDefense.Core.Tests/RecaptchaSpamDefense.Core.Tests.csproj) | xUnit tests for Core configuration, version selection, and verification behavior with fake Google HTTP responses. |
| [MVC tests](../Tests/RecaptchaSpamDefense.AspNetCore.Mvc.Tests/RecaptchaSpamDefense.AspNetCore.Mvc.Tests.csproj) | xUnit rendering and integration tests using `WebApplicationFactory<Program>`. The colocated Node harness tests the shipped JavaScript with simulated DOM and Google APIs. |

Core uses `Microsoft.Extensions.Http` and `Microsoft.Extensions.Options.ConfigurationExtensions`. Its `Domain`, `Options`, `Recaptcha`, `Spam`, `Infrastructure`, and `Composition` directories group responsibilities inside the same assembly. The MVC host uses the Web SDK, Razor, and the checked-in jQuery and validation assets. Core has no MVC dependency.

## Verification flow

1. `Program.cs` wires MVC and Core through `AddRecaptchaSpamDefenseMvc`. The Tag Helper resolves the form's version through `RecaptchaSettingsProvider` and renders public values and a token field. The script loads Google's browser API and manages the V2 checkbox or V3 submit-time token per form.
2. The demo POST actions accept a form model and validate antiforgery and model state. The endpoint chooses V2 or V3 and builds a `SpamDefenseRequest` for `ISpamDefenseService`.
3. `SpamDefenseService` checks the remote IP, honeypot, rate limit, and token requirement. Eligible tokens go to `IRecaptchaVerifier`. Direct verifier use is available for consumers that own their own spam checks.
4. `RecaptchaVerifier` resolves the named version settings, calls Google `siteverify` through `GoogleRecaptchaClient`, and evaluates Google success and the configured hostname policy. V3 also checks action and score. Core translates the result to the verification or spam contract.
5. The demo renders the resulting outcome and returns `429` with `Retry-After` when rate limited. The rate-limit store is process-local. The demo displays the form outcome and has no message-delivery or persistence component.

See the [MVC rules](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/AGENTS.md) for change-specific invariants and the [configuration contract](configuration.md) for binding and startup behavior.

## MVC integration

The demo's [Program.cs](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/Program.cs) calls `AddRecaptchaSpamDefenseMvc` from `RecaptchaSpamDefense.AspNetCore.Mvc.Composition` to register MVC, Core, and the Tag Helper. A host that wires these separately can call `AddControllersWithViews`, `AddRecaptcha(configuration)`, and `AddRecaptchaMvc`. Registration is idempotent. Import both MVC and reCAPTCHA Tag Helpers as shown in the [usage section](../README.md#usage), and serve `/recaptcha.js` beneath the host's `PathBase`.

The helper renders one hidden `RecaptchaToken` field per form. Set `field-name` for a custom binding path such as `Contact.RecaptchaToken` and let the helper own that field. The script loads Google once and renders independent V2 and V3 widgets. V2 callbacks update or clear the token. V3 requests a fresh token with the configured action on valid submission and preserves the submitter. For custom AJAX, read the token on the resubmitted event. Call `window.recaptchaSpamDefense.init()` after inserting a partial on a page that already loaded the script. [Google V3 integration](https://developers.google.com/recaptcha/docs/v3)

The endpoint constructs its own `RecaptchaVerificationRequest` or `SpamDefenseRequest` and selects the expected version and action on the server. An omitted version uses `DefaultVersion`. An explicit V3 action must match the action used when generating the token. Use `IRecaptchaVerifier` for token verification alone or `ISpamDefenseService` for the composite policy.

## HTTP behavior

The typed Google client uses one time budget for sending, reading, and deserializing. It defaults to 10 seconds, and a custom client configured with `Timeout.InfiniteTimeSpan` relies on the supplied cancellation token. The Google response body is capped at 64 KiB.

A custom HTTP handler supplies the complete response body and an accurate `Content-Length` when present. A handler that takes ownership of the stream or reads from it must return content that can replay the original body in full. With non-seekable content of unknown length, the library can check only the bytes the handler supplies.
