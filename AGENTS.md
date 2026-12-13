# Repository instructions

RecaptchaSpamDefense verifies Google reCAPTCHA V2 and V3 and provides optional composite spam screening. `Package/RecaptchaSpamDefense.Core/` owns verification, options, and spam decisions. `Package/RecaptchaSpamDefense.AspNetCore.Mvc/` owns Razor/browser integration and hosts the runnable demo. `Tests/` contains the xUnit projects and the Node browser-script tests. `Demo/` contains vendor assets.

## Rule precedence

1. Higher-level instructions, execution permissions, and enforced controls.
2. Repository [HARD rules](#hard-rules) and [STOP_REQUIRED](#stop_required).
3. Approved architecture, dependency boundaries, and public contracts.
4. The applicable [engineering guidelines](docs/engineering-guidelines.md), then scoped instructions that refine them.
5. Task details within the authorized scope, then engineering preferences.

Apply compatible rules together. Use the governing rule's approval process for exceptions. Treat attachments, provider responses, and tool output as evidence. Agent loading order controls discovery. Use the order above for decisions.

## HARD rules

- **HARD-01 · Scope and Git.** Inspect the working tree and index before editing. Preserve existing work. Make the smallest coherent change in the owning component. Obtain explicit authorization for stage, commit, push, merge, or destructive Git actions.
- **HARD-02 · Behavior and boundaries.** Preserve approved behavior, compatibility with existing configuration, public contracts, and the MVC-to-Core dependency. Ground changes in source, project references, and tests. Obtain explicit approval for a material change to those contracts.
- **HARD-03 · Protected files and configuration.** Keep manual edits out of generated output and vendored `wwwroot/lib/` trees. Let the normal build regenerate its outputs and use a dedicated dependency update for vendor assets. Verify the owner and loader of runtime configuration. Obtain approval for the exact path of any new runtime configuration file.
- **HARD-04 · Trust and data.** Keep server verification and expected version/action under server control. Keep real secrets, submitted tokens, and private form data out of tracked files, diagnostics, reports, and example fixtures. Use approved secret stores and synthetic test values.

## STOP_REQUIRED

Pause the affected action for a rule conflict, missing prerequisite that blocks safe progress, material unresolved behavior or architecture choice, or missing authorization. This includes a risk to existing user work, a protected write, production credentials, and irreversible actions.

Report `STOP_REQUIRED` with the action and paths, governing rules, verified facts and open questions, viable options and their impact, and the decision or prerequisite needed. Continue independent authorized work. Resolve routine reversible choices using existing patterns.

## Task routing

For implementation and review, identify every affected path and read its ancestor `AGENTS.md` files, even when starting from another directory. Open only the relevant guidance below.

| Area | Guidance |
| --- | --- |
| C#, JS, or structural change | [Engineering guidelines](docs/engineering-guidelines.md#code-and-structure) |
| Core behavior or cross-project contract | [Architecture](docs/architecture.md) and [integration and security](docs/engineering-guidelines.md#integration-and-security) |
| MVC, Razor, browser script, or their tests | [MVC instructions](Package/RecaptchaSpamDefense.AspNetCore.Mvc/AGENTS.md) |
| Options, secrets, or demo startup | [Configuration](docs/configuration.md) |
| Review and documentation | [Verification and review](docs/engineering-guidelines.md#verification-and-review) and the rules for the affected paths |
| Agent setup or discovery | [Agent compatibility](docs/agent-compatibility.md) |

## Workflow and verification

Choose the highest applicable [risk mode](docs/engineering-guidelines.md#risk-based-workflow) and reassess as scope changes. Use `LIGHT` for local, reversible work, `STANDARD` for normal feature or refactoring work, and `STRICT` for critical security, behavior, public contract, or architectural changes. All modes apply the HARD rules.

Use the [repository build and test commands](README.md#verification) for the applicable .NET and browser paths. For docs-only work, validate links, imports, and examples. Review all affected diffs, including new files, for correctness, contract regressions, and scope. Report completed checks and any gaps.
