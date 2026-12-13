# ASP.NET Core MVC instructions

Apply the [root instructions](../../AGENTS.md). Use this scope for the MVC project and as context when reviewing its tests.

- **MVC-01 · Form integration.** Keep the Razor Tag Helper and `wwwroot/recaptcha.js` aligned on `data-rsd` attributes, the configured field name, and the script URL under `PathBase`. Keep one widget per form, one loader per page, and independent V2 and V3 form state.
- **MVC-02 · Submission.** Preserve native and unobtrusive validation and the V3 submitter through the token acquisition flow. Keep the demo POST actions protected by antiforgery and model validation. Keep spam decisions in Core and preserve the `429` and `Retry-After` demo contract for rate-limited requests.
- For changes spanning the helper, controller, view, or script, check the corresponding MVC rendering/integration and Node test paths in the [verification matrix](../../docs/engineering-guidelines.md#verification-and-review).
