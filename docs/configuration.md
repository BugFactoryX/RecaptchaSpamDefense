# Configuration

The runnable host uses ASP.NET Core configuration in [`Package/RecaptchaSpamDefense.AspNetCore.Mvc`](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/Program.cs). Core binds application-provided `IConfiguration` through `AddRecaptcha`. The tracked [appsettings.json](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/appsettings.json) supplies placeholder values. The [development override](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/appsettings.Development.json) contains logging settings. [Launch profiles](../Package/RecaptchaSpamDefense.AspNetCore.Mvc/Properties/launchSettings.json) provide local URLs and the development environment.

## Version selection and compatibility

- `RecaptchaSettings:DefaultVersion` selects the version for callers that omit one. If it is absent, `Default:VersionName` supplies the legacy default when it can be parsed. The built-in fallback default is V3. The effective default must select an enabled V2 or V3 configuration.
- `RecaptchaSettings:V2` and `RecaptchaSettings:V3` bind independently. A present named section is enabled unless configured otherwise. An absent section is disabled unless it is the matching legacy version. Each enabled version requires a site key and a secret key. `RecaptchaSettingsProvider` rejects a disabled or missing explicitly selected version with a named options error.
- Legacy `Default:Validations` bind before the named section. Explicit per-version values, including `false` and `0`, take precedence. `Default:Keys` can be inherited only by the version matching the legacy name. The binder supplies `VersionName` for each named section. `RecaptchaDefaults` stores the selection policy. The provider resolves both named and default requests through versioned options. `RecaptchaSettings.Named.Default` remains a compatibility constant for configuration consumers.
- The V3 action is required and its threshold must be between 0 and 1. Hostname validation applies to either version when enabled and requires an expected hostname. The endpoint can set a trusted V3 action explicitly and must keep it consistent with token generation.
- `SpamDefense` settings own the attempt count, time window, key composition, and token requirement. The startup validators require a positive attempt count and window. The limiter stores counters in the running process.

The [options registrations](../Package/RecaptchaSpamDefense.Core/Composition/RecaptchaOptionsExtensions.cs) define precedence and startup validation. Read the [Core regression tests](../Tests/RecaptchaSpamDefense.Core.Tests/RecaptchaTests.cs) when changing either.

For V2 only, set `V2:Enabled` to `true`, `V3:Enabled` to `false`, and `DefaultVersion` to `V2`. For V3 only, reverse the enabled settings and use `V3` as the default. With both enabled, select either default and give each version its own keys. When overriding the demo's layered configuration, set the unused version's `Enabled` flag explicitly.

## Development secrets

Use separate V2 checkbox and V3 keys for your development host. Set the corresponding site and secret keys through the [demo's User Secrets commands](../README.md#quick-start) or ASP.NET Core environment variables. For example, `RecaptchaSettings__V3__Keys__SecretKey` maps to the V3 secret. The Tag Helper emits the site key, selected version, and V3 action. Keep the secret key server-side for Google verification and protect submitted tokens under [HARD-04](../AGENTS.md#hard-rules).
