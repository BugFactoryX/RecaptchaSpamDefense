# Engineering guidelines

The [root instructions](../AGENTS.md) define authority, scope, and task routing. Use the relevant sections here and preserve approved [project boundaries](architecture.md). Record a lasting architecture decision when the owner approves one and the rationale will matter to future changes.

## Risk-based workflow

Choose by impact on behavior, callers, dependency direction, security, configuration, concurrency, and operations. Reassess when new evidence changes that impact. The [HARD rules](../AGENTS.md#hard-rules) and [STOP_REQUIRED](../AGENTS.md#stop_required) apply in every mode.

Scale the workflow and security controls to the project's size, purpose, and the actual risk of the change. Track production deployment prerequisites with the deployment decision. Continue authorized development and local use that do not depend on those prerequisites.

| Mode | Use when | Work and evidence |
| --- | --- | --- |
| `LIGHT` | Clear, local, reversible change such as a documentation correction or isolated fix. | Confirm scope, use the local pattern, run focused checks, and review the diff. |
| `STANDARD` | Ordinary feature, bugfix, or refactor within the approved design. | Identify affected callers and contracts. Outline the approach and acceptance checks. Run the relevant build and tests and review the full change. Resolve material decision points before the affected work. |
| `STRICT` | Critical verification or spam-policy behavior, material public contract or dependency changes, or changes with a substantial security or operational impact. | Show current behavior, alternatives, affected callers/data, verification, and rollback. Obtain explicit developer approval for the plan and scope before implementation. Verify all affected paths and obtain independent review and developer sign-off. |

When a check fails, identify whether the cause is code, test evidence, configuration, or the execution environment. Retry after addressing the cause. Report pre-existing deviations and fix them within authorized scope when the fix preserves contracts. Base governance changes on a real recurring need or approved architectural decision. Address implementation deviations on their own merits.

## Code and structure

- Keep code easy for a developer to follow. Apply KISS, YAGNI, DRY, and SOLID in proportion to the change. Use descriptive domain names. Keep related members together. Where there is no established order, start with fields and constructors, then properties, public entry points, and private helpers. Follow the owning file's conventions for imports, braces, indentation, and short signatures. Save maintained text in UTF-8 with a final newline.
- Reuse existing code and models with the same responsibility. Extract a method for a real responsibility, repeated logic, or a complex step made easier to follow. Add a type, interface, adapter, or wrapper when it owns behavior or represents a real boundary. Use callbacks when delayed or caller-supplied behavior is useful. Keep private nested types for implementation details and partial classes for a demonstrated tooling or framework need. Avoid pass-through layers, chains of tiny methods, unrelated refactoring, and pattern-driven changes such as adding CQRS or MediatR without a present need.
- Use explicit typed contracts at boundaries. Use enums or typed results for closed business values. Keep protocol strings and conversions at the boundary, name meaningful limits in their owning component, and keep machine outcomes distinct from display text. Choose nullability, empty results, and defaults according to what callers need to distinguish. Surface errors explicitly and give values and results an actual use.
- Choose the simplest typed collection that preserves the required order, uniqueness, concurrency, and lookup behavior. Use straightforward loops or short LINQ, choose `Any()` for existence and `Count` or `Length` for sizes already available, and avoid unnecessary materialization and nested data structures. Justify a keyed or concurrent collection with the workload or contract. The in-memory rate limiter has explicit per-key concurrency needs.
- Keep feature code with its owner. Map models where the boundary crosses, with a separate mapper only for substantial or reused mapping. Keep startup and DI focused on composition. Check namespaces, actual dependencies, and SDK implicit imports before changing `using` directives. Use shared imports only within their owning project. Add projects or folders for a real responsibility, dependency boundary, or deployment need.
- For a new project or a substantial restructure, show the proposed owning paths, reused components, dependencies, and reasons for new boundaries. For moves and renames, trace callers, namespaces, project/solution references, DI registrations and lifetimes, options paths, assets, tests, and documentation before editing. Check the same references in review. Preserve existing names and values at the public boundary unless their approved change is in scope.

### Control flow readability

- Never place an `if` statement and its controlled `return`, `throw`, `break`, `continue`, or other executable statement on the same line.
- Prefer explicit braces for control-flow blocks.
- Keep guard clauses visually separated from the following execution flow.
- Apply these rules to production code, tests, documentation and README code examples.

**Incorrect**

```csharp
if (!result.IsSuccess) return BadRequest("reCAPTCHA verification failed.");
return Ok(new { result.IsSuccess });
```

**Correct**

```csharp
if (!result.IsSuccess)
{
    return BadRequest("reCAPTCHA verification failed.");
}

return Ok(new { result.IsSuccess });
```

## Integration and security

- Keep `GoogleRecaptchaClient` as the owner of the Google `siteverify` transport and its form-encoded request and typed response. Keep business checks in the verifier and spam decisions in the spam service. Preserve the typed DI client and pass cancellation through native asynchronous I/O. Use bounded timeouts and explicit disposal. Preserve caller cancellation and distinguish it from provider or network failure.
- Preserve correct behavior across failures, concurrent requests, and retries. Justify automatic retries against the actual contract, including rate-limit counting and [Google's single-use tokens](https://developers.google.com/recaptcha/docs/verify#token_restrictions). Give asynchronous work an owner that observes completion and failures. Any essential cleanup after cancellation needs a bounded lifetime. Obtain approval before adding a mapping or resilience framework.
- Apply [HARD-04](../AGENTS.md#hard-rules) at server, browser, and logging boundaries. Build typed verification requests using server-selected expectations. Treat browser values and provider responses as untrusted. Handle failure through established typed outcomes and keep raw HTTP bodies and sensitive diagnostics out of user-visible errors and logs. Provide tools and external services only data needed for an authorized task.
- Preserve the [configuration contract](configuration.md), including named options, startup validation, and historical inputs. Add settings to the owning section when it serves the same lifecycle and access scope. Use the existing .NET configuration binding, options validation, and DI lifetimes. Trigger required validation explicitly on a path without host startup. Keep operational settings with their host. For a required new runtime configuration file, explain why the current file is insufficient and identify the path, owner, loader, and startup or publish impact under [HARD-03](../AGENTS.md#hard-rules).

## Verification and review

Use the documented [.NET and Node commands](../README.md#verification). Run the build before a `--no-build` test run. Build outputs belong in generated directories or in an external artifacts directory.

| Change | Check |
| --- | --- |
| Markdown or agent instructions | Check examples, diff, relative links and anchors, imports, discovery paths, and agreement between rules. |
| Core options, results, verification, or spam behavior | Build and run the relevant Core xUnit tests. Include existing and legacy inputs, failure outcomes, and cancellation or concurrency where affected. Run MVC integration coverage for shared behavior. |
| MVC, Razor, or form submission | Run the MVC xUnit tests for rendering and the real ASP.NET Core request pipeline. Use the Node harness when the shipped script or its HTML contract changes. |
| Public contracts, security controls, or dependency changes | Run all affected .NET and browser checks with positive and negative cases. Review callers, startup/DI, and failure paths. |

Prefer deterministic tests using the existing fakes and browser harness. Add a focused regression case when existing coverage misses the changed behavior. Attribute failures to the tested layer and record limitations. A live demo that calls Google needs authorized development credentials and a browser.

Read the requested behavior, the applicable rules for every changed path, the diff, and the relevant test evidence. Check scope, compatibility, security and data handling, dependency direction, and behavioral regressions before style. Give each actionable finding a severity, file and line, observable impact, and rule ID or governing section. Use `git diff --check` and inspect new unstaged files separately. Report scope, checks and outcomes, and unresolved findings.

## Enforcement in this checkout

The project files define real `ProjectReference` dependencies and enable nullable checks. Core startup options validators and MVC antiforgery/model validation run in the application. Core supplies verification and an in-process rate limit. xUnit and Node enforce their assertions when run. `.gitignore` handles ignored paths. Repository instructions rely on the operator or agent, and the dependency policy is reviewed against the actual project references.

The Git tree has no CI workflow, custom policy hooks, architecture test project, or `CODEOWNERS`. Remote branch protection is outside the checkout evidence. See [the audit findings](governance-rule-map.md#control-gaps) for possible follow-up.
