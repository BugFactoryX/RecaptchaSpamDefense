# Governance rule map

Migration from the IACore export at `f76aa4491db8086f90770a784084a66dad4a58ea` to RecaptchaSpamDefense at `eeca549973aebe550efa2190351660655019601e`. The source coordinates refer to the `Source/` tree in `IACore-Governance-Export.zip` and to the corresponding entries in its `GOVERNANCE_RULES.md`. The adopted rules live at the linked target locations. This file records the migration decision, including omissions.

## Evidence and decisions

- The starting checkout had one first-party Markdown file (`README.md`) and a vendored jQuery Markdown license. The Git tree had no agent instructions or dedicated governance guides. The working tree and index were clean.
- The old README's `Demo/RecaptchaSpamDefense.Web` run and secrets commands, `_content/…` script URL, and direct verifier call conflicted with the current Web project, Tag Helper, and controllers. The reader-facing text now follows the implemented MVC host, `/recaptcha.js`, and composite spam service.
- The export repeats its root routing in a portable template and platform adapters. The target defines shared rules once, imports them for Claude and points Copilot to them explicitly. The only scoped rules cover the actual MVC path. Documentation supplies architecture and configuration evidence separately.
- A literal import of mandatory `GlobalUsings.cs`, universal braces, independently named option classes, or IACore layer diagrams would have diverged from current project conventions or contracts. Those rules were adapted. The starting checkout contained no separately approved governance rule with an unresolved import conflict.
- The three research PDFs supplied the root/nested and context-loading model, risk-based workflow, STOP decision format, and the distinction between instructions and enforcement. The task scope came from the user's pasted request. IACore and UxAICore example paths, provider selection, credentials and operational actions were source evidence only.
- The archive's hierarchy, workflow, engineering standards, agent instructions, technical enforcement and verification were cross-checked against `Source/`. The inventory, tree, link evidence and migration guide established original scope. The portable template supplied candidates, with dispositions tied back to the original source excerpts.

## Control gaps

The [current controls][controls] can be observed through the project files, application validators, and test suites. Potential follow-up would be separate work with its own acceptance checks. A repository CI build and test workflow could make the local checks repeatable for pull requests. A required status check would depend on approval and actual remote settings. Review ownership for sensitive contract changes can be assessed alongside that setup. Consider a protected-path or dependency check when a measurable risk justifies it.

## Classification

- `PORTABLE` keeps the source requirement's intent and scope.
- `ADAPT_REQUIRED` uses a target-specific equivalent or applies only the relevant part.
- `NOT_APPLICABLE` records absent technology, behavior, or infrastructure.
- `ALREADY_COVERED` points to equivalent pre-existing target behavior or settings.
- `CONFLICT` is reserved for an unresolved collision with an approved target rule.

| Export category | PORTABLE | ADAPT_REQUIRED | NOT_APPLICABLE | ALREADY_COVERED | CONFLICT | Total |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Original rule IDs | 64 | 37 | 19 | 0 | 0 | 120 |
| Rules without IDs | 27 | 18 | 14 | 0 | 0 | 59 |
| Application and operations | 0 | 7 | 40 | 0 | 0 | 47 |
| Tooling and settings | 0 | 11 | 8 | 5 | 0 | 24 |
| Total | 91 | 73 | 81 | 5 | 0 | 250 |

## Original rule IDs

| Source ID | IACore source | Subject | Disposition | Target | Reason |
| --- | --- | --- | --- | --- | --- |
| `GOV-001` | `docs/engineering-guidelines.md:L9` | Compliance from the start | `PORTABLE` | [Risk workflow][workflow] | Apply current rules early and handle deviations and rule changes explicitly. |
| `GOV-002` | `docs/engineering-guidelines.md:L10` | Existing deviations | `PORTABLE` | [Risk workflow][workflow] | Apply current rules early and handle deviations and rule changes explicitly. |
| `GOV-003` | `docs/engineering-guidelines.md:L14` | Rule changes | `PORTABLE` | [Risk workflow][workflow] | Apply current rules early and handle deviations and rule changes explicitly. |
| `GOV-004` | `docs/engineering-guidelines.md:L15` | Governance tooling | `PORTABLE` | [Control gaps][gaps] | Keep enforcement tooling proportionate and give it a separate approved scope. |
| `GOV-007` | `docs/engineering-guidelines.md:L33-L41` | Risk and approval | `PORTABLE` | [Risk workflow][workflow] | Choose and reassess the highest applicable risk mode. |
| `GOV-008` | `docs/engineering-guidelines.md:L45` | Blocked actions | `PORTABLE` | [STOP_REQUIRED][stop] | Record evidence, scope, decision, and viable options for blocked work. |
| `METHOD-001` | `docs/engineering-guidelines.md:L49` | Member order | `ADAPT_REQUIRED` | [Code and structure][code] | Keep coherent member, signature, and brace conventions in the owning file. The target uses mixed brace and wrap styles. |
| `METHOD-002` | `docs/engineering-guidelines.md:L50` | Private methods | `PORTABLE` | [Code and structure][code] | Extract or add types only for a real responsibility or reuse need. |
| `METHOD-003` | `docs/engineering-guidelines.md:L51` | Signature formatting | `ADAPT_REQUIRED` | [Code and structure][code] | Keep coherent member, signature, and brace conventions in the owning file. The target uses mixed brace and wrap styles. |
| `METHOD-004` | `docs/engineering-guidelines.md:L52` | Control flow | `ADAPT_REQUIRED` | [Code and structure][code] | Keep coherent member, signature, and brace conventions in the owning file. The target uses mixed brace and wrap styles. |
| `METHOD-005` | `docs/engineering-guidelines.md:L53` | Abstractions | `PORTABLE` | [Code and structure][code] | Extract or add types only for a real responsibility or reuse need. |
| `METHOD-006` | `docs/engineering-guidelines.md:L54` | Nested types | `PORTABLE` | [Code and structure][code] | Keep private implementation details local and justify partials and delegates by their actual role. |
| `METHOD-007` | `docs/engineering-guidelines.md:L55` | Partial classes | `PORTABLE` | [Code and structure][code] | Keep private implementation details local and justify partials and delegates by their actual role. |
| `METHOD-008` | `docs/engineering-guidelines.md:L56` | Delegate parameters | `PORTABLE` | [Code and structure][code] | Keep private implementation details local and justify partials and delegates by their actual role. |
| `METHOD-009` | `docs/engineering-guidelines.md:L57` | Discard assignments and return values | `ADAPT_REQUIRED` | [Code and structure][code] | Require meaningful uses and observed tasks, with no repository-wide syntactic ban on every discard. |
| `METHOD-010` | `docs/engineering-guidelines.md:L58` | Explicit side effects | `PORTABLE` | [Integration and security][integration] | Let the owner run validation and state changes explicitly. |
| `USING-001` | `docs/engineering-guidelines.md:L70` | Centralized GlobalUsings | `ADAPT_REQUIRED` | [Code and structure][code] | Core has shared imports. MVC and tests use local and SDK implicit imports. Review affected imports without imposing the source layout. |
| `USING-002` | `docs/engineering-guidelines.md:L71` | Local using restrictions | `ADAPT_REQUIRED` | [Code and structure][code] | Core has shared imports. MVC and tests use local and SDK implicit imports. Review affected imports without imposing the source layout. |
| `USING-003` | `docs/engineering-guidelines.md:L72` | Import organization | `ADAPT_REQUIRED` | [Code and structure][code] | Core has shared imports. MVC and tests use local and SDK implicit imports. Review affected imports without imposing the source layout. |
| `USING-004` | `docs/engineering-guidelines.md:L73` | Project ownership | `PORTABLE` | [Code and structure][code] | The owning project handles imports and justifies new references. |
| `USING-005` | `docs/engineering-guidelines.md:L74` | Import validation and review | `ADAPT_REQUIRED` | [Code and structure][code] | Core has shared imports. MVC and tests use local and SDK implicit imports. Review affected imports without imposing the source layout. |
| `NULL-001` | `docs/engineering-guidelines.md:L78` | Required values | `PORTABLE` | [Code and structure][code] | Use nullable and empty states only when the contract gives them meaning. |
| `NULL-002` | `docs/engineering-guidelines.md:L79` | Return values | `PORTABLE` | [Code and structure][code] | Use nullable and empty states only when the contract gives them meaning. |
| `NULL-003` | `docs/engineering-guidelines.md:L80` | Defaults and errors | `PORTABLE` | [Code and structure][code] | Use nullable and empty states only when the contract gives them meaning. |
| `COLL-001` | `docs/engineering-guidelines.md:L91` | Typed Collections | `PORTABLE` | [Code and structure][code] | Preserve collection semantics and readability, and justify specialized structures against actual needs. |
| `COLL-002` | `docs/engineering-guidelines.md:L92` | Dictionary Justification | `PORTABLE` | [Code and structure][code] | Preserve collection semantics and readability, and justify specialized structures against actual needs. |
| `COLL-003` | `docs/engineering-guidelines.md:L93` | Complex Collection Structures | `PORTABLE` | [Code and structure][code] | Preserve collection semantics and readability, and justify specialized structures against actual needs. |
| `COLL-004` | `docs/engineering-guidelines.md:L94` | Model Reuse | `PORTABLE` | [Code and structure][code] | Preserve collection semantics and readability, and justify specialized structures against actual needs. |
| `COLL-005` | `docs/engineering-guidelines.md:L95` | Readable Collection Operations | `PORTABLE` | [Code and structure][code] | Preserve collection semantics and readability, and justify specialized structures against actual needs. |
| `COLL-006` | `docs/engineering-guidelines.md:L96` | Proportional Complexity | `PORTABLE` | [Code and structure][code] | Preserve collection semantics and readability, and justify specialized structures against actual needs. |
| `COLL-007` | `docs/engineering-guidelines.md:L97` | Collection Code Review | `PORTABLE` | [Code and structure][code] | Preserve collection semantics and readability, and justify specialized structures against actual needs. |
| `TYPE-001` | `docs/engineering-guidelines.md:L101` | Strongly typed business values | `PORTABLE` | [Code and structure][code] | Prefer appropriate named types, wire conversions, meaningful constants, and actual value usage. |
| `TYPE-002` | `docs/engineering-guidelines.md:L102` | Magic strings | `PORTABLE` | [Code and structure][code] | Prefer appropriate named types, wire conversions, meaningful constants, and actual value usage. |
| `TYPE-003` | `docs/engineering-guidelines.md:L103` | Constants | `PORTABLE` | [Code and structure][code] | Prefer appropriate named types, wire conversions, meaningful constants, and actual value usage. |
| `TYPE-004` | `docs/engineering-guidelines.md:L104` | External contracts | `PORTABLE` | [Code and structure][code] | Prefer appropriate named types, wire conversions, meaningful constants, and actual value usage. |
| `TYPE-005` | `docs/engineering-guidelines.md:L105` | Error handling | `ADAPT_REQUIRED` | [Code and structure][code] | Preserve typed spam reasons and wire error values separately from display text. A localization subsystem is absent. |
| `TYPE-006` | `docs/engineering-guidelines.md:L106` | Magic numbers | `PORTABLE` | [Code and structure][code] | Prefer appropriate named types, wire conversions, meaningful constants, and actual value usage. |
| `TYPE-007` | `docs/engineering-guidelines.md:L107` | Proportional typing | `PORTABLE` | [Code and structure][code] | Prefer appropriate named types, wire conversions, meaningful constants, and actual value usage. |
| `TYPE-008` | `docs/engineering-guidelines.md:L108` | Review checklist | `ADAPT_REQUIRED` | [Code and structure][code] | Preserve typed spam reasons and wire error values separately from display text. A localization subsystem is absent. |
| `TYPE-009` | `docs/engineering-guidelines.md:L109` | Meaningful variable and field usage | `PORTABLE` | [Code and structure][code] | Prefer appropriate named types, wire conversions, meaningful constants, and actual value usage. |
| `ASYNC-001` | `docs/engineering-guidelines.md:L113-L116` | Async Execution | `PORTABLE` | [Integration and security][integration] | Preserve asynchronous ownership, cancellation, bounded completion, and disposal. |
| `ASYNC-002` | `docs/engineering-guidelines.md:L117` | CancellationToken Propagation | `PORTABLE` | [Integration and security][integration] | Preserve asynchronous ownership, cancellation, bounded completion, and disposal. |
| `ASYNC-003` | `docs/engineering-guidelines.md:L118` | Critical Finalization & Cleanup | `PORTABLE` | [Integration and security][integration] | Preserve asynchronous ownership, cancellation, bounded completion, and disposal. |
| `ASYNC-004` | `docs/engineering-guidelines.md:L119` | Timeout Management | `PORTABLE` | [Integration and security][integration] | Preserve asynchronous ownership, cancellation, bounded completion, and disposal. |
| `ASYNC-005` | `docs/engineering-guidelines.md:L120` | Cancellation & Exception Handling | `PORTABLE` | [Integration and security][integration] | Preserve asynchronous ownership, cancellation, bounded completion, and disposal. |
| `ASYNC-006` | `docs/engineering-guidelines.md:L121` | Resource Lifetime | `PORTABLE` | [Integration and security][integration] | Preserve asynchronous ownership, cancellation, bounded completion, and disposal. |
| `ARCH-001` | `docs/engineering-guidelines.md:L127` | Dependency direction | `ADAPT_REQUIRED` | [Architecture][architecture] | Apply the actual MVC-to-Core reference and Core ownership without adding separate architecture projects. |
| `ARCH-002` | `docs/engineering-guidelines.md:L128` | Business logic and composition ownership | `ADAPT_REQUIRED` | [Architecture][architecture] | Apply the actual MVC-to-Core reference and Core ownership without adding separate architecture projects. |
| `ARCH-003` | `docs/engineering-guidelines.md:L129` | Architectural boundaries | `PORTABLE` | [Code and structure][code] | Limit layers to real responsibilities and keep entry points and business decisions with their owners. |
| `ARCH-004` | `docs/engineering-guidelines.md:L130` | Application entry points | `PORTABLE` | [Code and structure][code] | Limit layers to real responsibilities and keep entry points and business decisions with their owners. |
| `ARCH-005` | `docs/engineering-guidelines.md:L132` | Shared ownership | `PORTABLE` | [Code and structure][code] | Limit layers to real responsibilities and keep entry points and business decisions with their owners. |
| `DTO-001` | `docs/engineering-guidelines.md:L139` | Typed boundary contracts | `ADAPT_REQUIRED` | [Code and structure][code] | Preserve the typed verification and spam contracts. Keep primitive and framework values where they already represent a complete contract. |
| `DTO-002` | `docs/engineering-guidelines.md:L140` | Business response models | `ADAPT_REQUIRED` | [Code and structure][code] | Preserve the typed verification and spam contracts. Keep primitive and framework values where they already represent a complete contract. |
| `DTO-003` | `docs/engineering-guidelines.md:L141` | Scope | `PORTABLE` | [Code and structure][code] | Use natural private types and keep explicit conversions at their actual boundary. |
| `MAP-001` | `docs/engineering-guidelines.md:L147` | Explicit conversion | `PORTABLE` | [Code and structure][code] | Use natural private types and keep explicit conversions at their actual boundary. |
| `MAP-002` | `docs/engineering-guidelines.md:L148` | Mapper responsibilities | `PORTABLE` | [Code and structure][code] | Use natural private types and keep explicit conversions at their actual boundary. |
| `MAP-003` | `docs/engineering-guidelines.md:L149` | Framework approval | `PORTABLE` | [Integration and security][integration] | Require approval for a mapping framework. |
| `CLIENT-001` | `docs/engineering-guidelines.md:L153` | Typed provider models | `ADAPT_REQUIRED` | [Integration and security][integration] | Retain the form-encoded Google request and typed reply. The protocol does not require streaming model shapes. |
| `CLIENT-002` | `docs/engineering-guidelines.md:L154` | Provider boundary | `PORTABLE` | [Integration and security][integration] | Isolate transport and provider models at the existing boundary. |
| `CLIENT-003` | `docs/engineering-guidelines.md:L155` | Client responsibilities | `PORTABLE` | [Integration and security][integration] | Isolate transport and provider models at the existing boundary. |
| `CLIENT-004` | `docs/engineering-guidelines.md:L156` | Protocol Models | `ADAPT_REQUIRED` | [Integration and security][integration] | Retain the form-encoded Google request and typed reply. The protocol does not require streaming model shapes. |
| `CLIENT-005` | `docs/engineering-guidelines.md:L157` | HTTP Client Management | `ADAPT_REQUIRED` | [Integration and security][integration] | Reuse the current typed DI client and configured-in-code Google endpoint and timeout. |
| `CLIENT-006` | `docs/engineering-guidelines.md:L158` | Streaming & SSE | `NOT_APPLICABLE` | — | The Google client receives a single JSON response. No streaming or SSE integration exists. |
| `CLIENT-007` | `docs/engineering-guidelines.md:L159` | External Error Handling | `ADAPT_REQUIRED` | [Integration and security][integration] | Preserve caller cancellation and the existing verification failure outcome. |
| `CLIENT-008` | `docs/engineering-guidelines.md:L160` | Retry & Resilience | `PORTABLE` | [Integration and security][integration] | Establish retry safety and honor cancellation, including treatment of consumed tokens. |
| `CLIENT-009` | `docs/engineering-guidelines.md:L161` | Provider Isolation | `ADAPT_REQUIRED` | [Integration and security][integration] | Google is the repository's integration. Keep its wire details with the existing client. |
| `CONFIG-001` | `docs/engineering-guidelines.md:L170` | New files | `ADAPT_REQUIRED` | [HARD rules][hard] | Keep exact-path approval for a new runtime configuration file. Use the existing host and loader. |
| `CONFIG-002` | `docs/engineering-guidelines.md:L171` | Ownership | `ADAPT_REQUIRED` | [Configuration][configuration] | Document ASP.NET Core host files and the Core options loader instead of the IACore layout. |
| `CONFIG-003` | `docs/engineering-guidelines.md:L172` | Consolidation | `PORTABLE` | [Integration and security][integration] | Reuse the owning section when it serves the same lifecycle and access scope. |
| `CONFIG-004` | `docs/engineering-guidelines.md:L173` | Separation and approval | `ADAPT_REQUIRED` | [Integration and security][integration] | Justify separate runtime configuration and honor existing JSON layout, values, and loader behavior. |
| `CONFIG-005` | `docs/engineering-guidelines.md:L174` | JSON format | `ADAPT_REQUIRED` | [Integration and security][integration] | Justify separate runtime configuration and honor existing JSON layout, values, and loader behavior. |
| `CONFIG-006` | `docs/engineering-guidelines.md:L175` | Visual Studio nesting | `NOT_APPLICABLE` | — | The target has no solution file-nesting policy or dedicated nesting configuration. |
| `CONFIG-007` | `docs/engineering-guidelines.md:L176` | Sections | `PORTABLE` | [Integration and security][integration] | Reuse the owning section when it serves the same lifecycle and access scope. |
| `CONFIG-008` | `docs/engineering-guidelines.md:L177` | Security | `PORTABLE` | [Integration and security][integration] | Protect settings and diagnostics that carry secrets. |
| `CONFIG-009` | `docs/engineering-guidelines.md:L178` | Typed section names | `ADAPT_REQUIRED` | [Configuration][configuration] | Reuse the real option classes and section constants. Preserve named options, historical names, and startup validation. |
| `CONFIG-010` | `docs/engineering-guidelines.md:L179` | Typed DI binding | `ADAPT_REQUIRED` | [Configuration][configuration] | Reuse the real option classes and section constants. Preserve named options, historical names, and startup validation. |
| `CONFIG-011` | `docs/engineering-guidelines.md:L180` | Options model convention | `ADAPT_REQUIRED` | [Configuration][configuration] | Reuse the real option classes and section constants. Preserve named options, historical names, and startup validation. |
| `ELASTIC-001` | `docs/engineering-guidelines.md:L209` | Index and document compatibility | `NOT_APPLICABLE` | — | No Elasticsearch, catalog mapping, seed, or search semantics exist in this target. |
| `SEARCH-008` | `docs/engineering-guidelines.md:L213-L217` | Prior approval for search semantics | `NOT_APPLICABLE` | — | No Elasticsearch, catalog mapping, seed, or search semantics exist in this target. |
| `DB-001` | `docs/engineering-guidelines.md:L221` | Read-only DataAccess | `NOT_APPLICABLE` | — | No database, generated DataAccess, connector repository, or stored procedures exist here. |
| `DB-002` | `docs/engineering-guidelines.md:L222` | Stored procedure definitions | `NOT_APPLICABLE` | — | No database, generated DataAccess, connector repository, or stored procedures exist here. |
| `SEC-001` | `docs/engineering-guidelines.md:L226` | Secrets & Credentials | `ADAPT_REQUIRED` | [HARD rules][hard] | Apply the rule to Google developer secrets, placeholders, synthetic fixtures, and public versus server-only values. |
| `SEC-002` | `docs/engineering-guidelines.md:L227` | Credential Ownership | `ADAPT_REQUIRED` | [HARD rules][hard] | Apply the rule to Google developer secrets, placeholders, synthetic fixtures, and public versus server-only values. |
| `SEC-003` | `docs/engineering-guidelines.md:L228` | OAuth & Session Security | `NOT_APPLICABLE` | — | The target has no OAuth or session credential flow. |
| `SEC-004` | `docs/engineering-guidelines.md:L229` | Sensitive Logging | `PORTABLE` | [Integration and security][integration] | Keep sensitive data and raw bodies out of logs, reports, and public errors. |
| `SEC-005` | `docs/engineering-guidelines.md:L230` | AI Data Boundaries | `ADAPT_REQUIRED` | [Integration and security][integration] | Apply least data and trusted validation to coding tools, browser input, and provider responses. The target has no runtime model authority. |
| `SEC-006` | `docs/engineering-guidelines.md:L231` | Untrusted Model Output | `ADAPT_REQUIRED` | [Integration and security][integration] | Apply least data and trusted validation to coding tools, browser input, and provider responses. The target has no runtime model authority. |
| `SEC-007` | `docs/engineering-guidelines.md:L232` | Trust Boundary & Authorization | `ADAPT_REQUIRED` | [Integration and security][integration] | Apply least data and trusted validation to coding tools, browser input, and provider responses. The target has no runtime model authority. |
| `AI-001` | `docs/engineering-guidelines.md:L240` | Interpretation and authority | `NOT_APPLICABLE` | — | The target has no runtime LLM, prompts, model output routing, or natural-language search. |
| `AI-002` | `docs/engineering-guidelines.md:L241` | Natural-language regressions | `NOT_APPLICABLE` | — | The target has no runtime LLM, prompts, model output routing, or natural-language search. |
| `AI-003` | `docs/engineering-guidelines.md:L245` | Effective instructions | `NOT_APPLICABLE` | — | The target has no runtime LLM, prompts, model output routing, or natural-language search. |
| `AI-004` | `docs/engineering-guidelines.md:L246` | Prompt changes | `NOT_APPLICABLE` | — | The target has no runtime LLM, prompts, model output routing, or natural-language search. |
| `MCP-001` | `docs/engineering-guidelines.md:L252` | Registration and tool contracts | `NOT_APPLICABLE` | — | The target has no application MCP tool surface or benchmark admission. |
| `MCP-002` | `docs/engineering-guidelines.md:L253` | Tool effects and trust | `NOT_APPLICABLE` | — | The target has no application MCP tool surface or benchmark admission. |
| `MCP-003` | `docs/engineering-guidelines.md:L254` | Run admission and ownership | `NOT_APPLICABLE` | — | The target has no application MCP tool surface or benchmark admission. |
| `BENCH-001` | `docs/engineering-guidelines.md:L258` | Measurement boundary | `NOT_APPLICABLE` | — | The target has no benchmark runner, fixtures, evaluator, or checkpoint store. |
| `BENCH-002` | `docs/engineering-guidelines.md:L259` | Comparable evidence | `NOT_APPLICABLE` | — | The target has no benchmark runner, fixtures, evaluator, or checkpoint store. |
| `BENCH-003` | `docs/engineering-guidelines.md:L260` | Run and sample integrity | `NOT_APPLICABLE` | — | The target has no benchmark runner, fixtures, evaluator, or checkpoint store. |
| `BENCH-004` | `docs/engineering-guidelines.md:L261` | Controlled execution and artifacts | `NOT_APPLICABLE` | — | The target has no benchmark runner, fixtures, evaluator, or checkpoint store. |
| `MCP-004` | `docs/engineering-guidelines.md:L265` | Prompt and extraction evidence | `NOT_APPLICABLE` | — | The target has no application MCP tool surface or benchmark admission. |
| `STRUCT-001` | `docs/engineering-guidelines.md:L272` | Functional Organization | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `STRUCT-002` | `docs/engineering-guidelines.md:L273` | Root Folder Discipline | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `STRUCT-003` | `docs/engineering-guidelines.md:L274` | Hierarchical Organization | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `STRUCT-004` | `docs/engineering-guidelines.md:L275` | Folder Justification | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `STRUCT-005` | `docs/engineering-guidelines.md:L276` | Logical Cohesion | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `STRUCT-006` | `docs/engineering-guidelines.md:L277` | Naming & Namespace Consistency | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `STRUCT-007` | `docs/engineering-guidelines.md:L278` | Proportional Complexity | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `STRUCT-008` | `docs/engineering-guidelines.md:L279` | Structural Planning & Review | `PORTABLE` | [Code and structure][code] | Organize by actual responsibilities and assess affected structure and references in proportion to change. |
| `REF-001` | `docs/engineering-guidelines.md:L285` | Project & Solution References | `PORTABLE` | [Code and structure][code] | Check solution, project, caller, and DI references as applicable. |
| `REF-002` | `docs/engineering-guidelines.md:L286` | Namespace & GlobalUsings Integrity | `ADAPT_REQUIRED` | [Code and structure][code] | Check real global/local imports, configuration paths, and web assets. The target has no packaged prompts. |
| `REF-003` | `docs/engineering-guidelines.md:L287` | Code Reference Integrity | `PORTABLE` | [Code and structure][code] | Check solution, project, caller, and DI references as applicable. |
| `REF-004` | `docs/engineering-guidelines.md:L288` | Dependency Injection Integrity | `PORTABLE` | [Code and structure][code] | Check solution, project, caller, and DI references as applicable. |
| `REF-005` | `docs/engineering-guidelines.md:L289` | Configuration & Resource Integrity | `ADAPT_REQUIRED` | [Code and structure][code] | Check real global/local imports, configuration paths, and web assets. The target has no packaged prompts. |
| `REF-006` | `docs/engineering-guidelines.md:L290` | Documentation & Structural Verification | `PORTABLE` | [Verification and review][verification] | Verify all affected references, documentation, and build evidence. |
| `GOV-009` | `docs/engineering-guidelines.md:L295` | Canonical rules and scoped loading | `ADAPT_REQUIRED` | [Agent compatibility][agents] | Use one shared root and guide with thin adapters, including a scoped Claude import for MVC. |
| `GOV-005` | `docs/engineering-guidelines.md:L302` | Compliance checks | `PORTABLE` | [Verification and review][verification] | Review against applicable rules and cite the ID or governing section. |
| `GOV-006` | `docs/engineering-guidelines.md:L303` | Rule integrity | `PORTABLE` | [Risk workflow][workflow] | Apply current rules early and handle deviations and rule changes explicitly. |
| `TEST-001` | `docs/engineering-guidelines.md:L326` | Coverage | `ADAPT_REQUIRED` | [Verification and review][verification] | Cover the actual Core, MVC, and browser behavior and attribute results to the tested layer. Model, catalog, and benchmark evidence do not apply. |
| `TEST-002` | `docs/engineering-guidelines.md:L327-L338` | Outcome attribution | `ADAPT_REQUIRED` | [Verification and review][verification] | Cover the actual Core, MVC, and browser behavior and attribute results to the tested layer. Model, catalog, and benchmark evidence do not apply. |
| `TEST-003` | `docs/engineering-guidelines.md:L342` | Evidence boundaries | `ADAPT_REQUIRED` | [Verification and review][verification] | Cover the actual Core, MVC, and browser behavior and attribute results to the tested layer. Model, catalog, and benchmark evidence do not apply. |

## Rules without IDs

| IACore source | Subject | Disposition | Target | Reason |
| --- | --- | --- | --- | --- |
| `AGENTS.md:L7-L15` | Elsőbbség és kivételek | `PORTABLE` | [Authority][authority] | Apply shared authority order and keep the loader order separate. |
| `AGENTS.md:L19-L31` | Feladatrouting és örökölt szabályok | `ADAPT_REQUIRED` | [Task routing][routing] | Route .NET, Google, and browser tasks and reviews through all affected ancestors. |
| `AGENTS.md:L37` | Forrás, scope, contract (HARD) | `PORTABLE` | [HARD rules][hard] | Preserve approved scope, existing work, public behavior, and explicitly authorized Git actions. |
| `AGENTS.md:L38` | Pontos új konfigurációs útvonal (HARD) | `ADAPT_REQUIRED` | [HARD rules][hard] | Limit exact-path approval to runtime configuration and apply the actual protected assets and trust boundaries. |
| `AGENTS.md:L39` | Engedélyezett erőforrások és külön kapuk (HARD) | `ADAPT_REQUIRED` | [HARD rules][hard] | Limit exact-path approval to runtime configuration and apply the actual protected assets and trust boundaries. |
| `AGENTS.md:L40` | Git és felhasználói munka (HARD) | `PORTABLE` | [HARD rules][hard] | Preserve approved scope, existing work, public behavior, and explicitly authorized Git actions. |
| `AGENTS.md:L41` | Kanonikus dokumentáció és ellenőrzés (HARD) | `PORTABLE` | [Verification and review][verification] | Update the owning documentation and report actual checks. |
| `AGENTS.md:L45-L53` | STOP_REQUIRED feltételei és eljárása | `PORTABLE` | [STOP_REQUIRED][stop] | Preserve material STOP triggers, evidence, and continuation of independent work. |
| `AGENTS.md:L3` | Függőségek és felelősségek | `ADAPT_REQUIRED` | [Architecture][architecture] | Describe the actual MVC-to-Core direction and owners. |
| `AGENTS.md:L33` | Promptregresszió bizonyítéka | `NOT_APPLICABLE` | — | There is no runtime prompt or extraction regression path. |
| `docs/engineering-guidelines.md:L3` | Kanonikus részletek és editorconfig | `ADAPT_REQUIRED` | [Code and structure][code] | Use the canonical guide and the target's observed file conventions, with no committed editor configuration. |
| `docs/engineering-guidelines.md:L19` | Tervezés és jóváhagyás | `PORTABLE` | [Risk workflow][workflow] | Proportion planning and developer decisions to actual impact. |
| `docs/engineering-guidelines.md:L21` | Strukturális terv routing | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L23` | Async és importok tervezése | `ADAPT_REQUIRED` | [Integration and security][integration] | Trace cancellation, existing imports, and real options. There is no Elasticsearch planning branch. |
| `docs/engineering-guidelines.md:L25` | Eredmények és mellékhatások terve | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L27` | Kollekcióválasztás terve | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L29` | Konfiguráció és index hatáselemzése | `ADAPT_REQUIRED` | [Integration and security][integration] | Trace cancellation, existing imports, and real options. There is no Elasticsearch planning branch. |
| `docs/engineering-guidelines.md:L84` | Beszédes név | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L85` | LINQ routing | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L165` | Publikus DI-belépési pont | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L166` | DI sorrend és élettartam | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L182` | Meglévő konfigurációs variánsok csoportosítása | `NOT_APPLICABLE` | — | The repository lacks source-style Visual Studio file nesting. |
| `docs/engineering-guidelines.md:L266` | Változatlan benchmark-feltételek | `NOT_APPLICABLE` | — | No prompt optimization or benchmark fixtures exist here. |
| `docs/engineering-guidelines.md:L270` | Mappaszervezés hatóköre és konfigurációs routing | `ADAPT_REQUIRED` | [Code and structure][code] | Apply the layout guidance to the actual solution and options paths. |
| `docs/engineering-guidelines.md:L283` | Strukturális hatáselemzés | `PORTABLE` | [Code and structure][code] | Use the existing structure and types, explicit result and DI ownership, and clear collection operations. |
| `docs/engineering-guidelines.md:L294` | Tényleges forrásra épülő dokumentáció | `PORTABLE` | [Verification and review][verification] | Base documentation on source evidence and check the whole diff, including new paths. |
| `docs/engineering-guidelines.md:L296` | Nested szabályok és runtime prompt scope | `ADAPT_REQUIRED` | [Task routing][routing] | Keep scoped rules for the MVC boundary. No runtime prompt scope exists in the target. |
| `docs/engineering-guidelines.md:L300` | Ellenőrzési nyom és valódi enforcement | `PORTABLE` | [Verification and review][verification] | Base documentation on source evidence and check the whole diff, including new paths. |
| `docs/engineering-guidelines.md:L352` | Új enforcement jóváhagyása | `PORTABLE` | [Control gaps][gaps] | Scope proposed new enforcement separately. |
| `docs/engineering-guidelines.md:L238` | AI-tulajdonosi határ | `NOT_APPLICABLE` | — | Neither model/module ownership nor vehicle catalog contracts exist here. |
| `docs/engineering-guidelines.md:L305` | Build, teszt és startup ellenőrzés | `ADAPT_REQUIRED` | [README verification][readme] | Use the target solution, .NET tests, and Node harness. |
| `docs/engineering-guidelines.md:L340` | Járműazonosító ellenőrzésének bizonyítéka | `NOT_APPLICABLE` | — | Neither model/module ownership nor vehicle catalog contracts exist here. |
| `docs/engineering-guidelines.md:L304` | Teljes diff | `PORTABLE` | [Verification and review][verification] | Base documentation on source evidence and check the whole diff, including new paths. |
| `docs/engineering-guidelines.md:L306` | Megváltozott mappa | `PORTABLE` | [Verification and review][verification] | Base documentation on source evidence and check the whole diff, including new paths. |
| `docs/engineering-guidelines.md:L307` | Konfiguráció | `ADAPT_REQUIRED` | [Configuration][configuration] | Verify named binding, validation, compatibility, and ownership with actual MVC host paths and types. |
| `docs/engineering-guidelines.md:L308` | Elasticsearch | `NOT_APPLICABLE` | — | There is no Elasticsearch verification or review scope. |
| `docs/engineering-guidelines.md:L309` | Integráció, async vagy security | `ADAPT_REQUIRED` | [Verification and review][verification] | Verify request cancellation, transport failure, token handling, options, and safe data flow. No stream/session branch exists. |
| `docs/engineering-guidelines.md:L310` | C# importok | `ADAPT_REQUIRED` | [Code and structure][code] | Inspect SDK, Core shared, and local imports in all affected projects. |
| `docs/engineering-guidelines.md:L311` | Kollekció | `PORTABLE` | [Verification and review][verification] | Review the relevant contracts, collection/code semantics, and structural effects. Provide actionable findings and evidence. |
| `docs/engineering-guidelines.md:L312` | C# használati checklist | `PORTABLE` | [Verification and review][verification] | Review the relevant contracts, collection/code semantics, and structural effects. Provide actionable findings and evidence. |
| `docs/engineering-guidelines.md:L313` | MCP, Benchmark | `NOT_APPLICABLE` | — | No application MCP or benchmark workflow or review surface exists. |
| `docs/engineering-guidelines.md:L314` | Architektúra és contract review | `PORTABLE` | [Verification and review][verification] | Review the relevant contracts, collection/code semantics, and structural effects. Provide actionable findings and evidence. |
| `docs/engineering-guidelines.md:L315` | Mappaszervezés review | `PORTABLE` | [Verification and review][verification] | Review the relevant contracts, collection/code semantics, and structural effects. Provide actionable findings and evidence. |
| `docs/engineering-guidelines.md:L316` | Konfiguráció review | `ADAPT_REQUIRED` | [Configuration][configuration] | Verify named binding, validation, compatibility, and ownership with actual MVC host paths and types. |
| `docs/engineering-guidelines.md:L317` | Keresés review | `NOT_APPLICABLE` | — | There is no Elasticsearch verification or review scope. |
| `docs/engineering-guidelines.md:L318` | Async, integráció és security review | `ADAPT_REQUIRED` | [Verification and review][verification] | Verify request cancellation, transport failure, token handling, options, and safe data flow. No stream/session branch exists. |
| `docs/engineering-guidelines.md:L319` | Importreview | `ADAPT_REQUIRED` | [Code and structure][code] | Inspect SDK, Core shared, and local imports in all affected projects. |
| `docs/engineering-guidelines.md:L320` | MCP és Benchmark review | `NOT_APPLICABLE` | — | No application MCP or benchmark workflow or review surface exists. |
| `docs/engineering-guidelines.md:L321` | Review finding | `PORTABLE` | [Verification and review][verification] | Review the relevant contracts, collection/code semantics, and structural effects. Provide actionable findings and evidence. |
| `docs/engineering-guidelines.md:L322` | Végső jelentés | `PORTABLE` | [Verification and review][verification] | Review the relevant contracts, collection/code semantics, and structural effects. Provide actionable findings and evidence. |
| `CLAUDE.md:L3-L5` | Közös utasítások importja és routing | `PORTABLE` | [Claude adapter][claude] | Reuse the actual common Markdown import. |
| `.github/copilot-instructions.md:L3` | Közös routing implementációhoz és review-hoz | `PORTABLE` | [Copilot adapter][copilot] | Use an explicit read request for implementation and review rather than copying the rule text. |
| `Application/AICore.Modules/AGENTS.md:L3` | Gyökérutasítás alkalmazása | `ADAPT_REQUIRED` | [MVC scope][mvc] | Preserve parent instructions for the real MVC subtree. |
| `Application/AICore.Modules/AGENTS.md:L5` | Stateless és session útvonal | `NOT_APPLICABLE` | — | No session-backed LLM execution, effective prompt, or search gate exists. |
| `Application/AICore.Modules/AGENTS.md:L6` | Effektív prompt és parser | `NOT_APPLICABLE` | — | No session-backed LLM execution, effective prompt, or search gate exists. |
| `Application/AICore.Modules/AGENTS.md:L7` | Keresési gate | `NOT_APPLICABLE` | — | No session-backed LLM execution, effective prompt, or search gate exists. |
| `Tools/AICore.Benchmark/AGENTS.md:L3` | Gyökérutasítás alkalmazása | `ADAPT_REQUIRED` | [MVC scope][mvc] | Preserve parent instructions for the real MVC subtree. |
| `Tools/AICore.Benchmark/AGENTS.md:L5` | CLI és MCP érintettsége | `NOT_APPLICABLE` | — | There is no shared benchmark CLI, MCP adapter, or evaluator and resume contract. |
| `Tools/AICore.Benchmark/AGENTS.md:L6` | Fixture, evaluator, score és resume | `NOT_APPLICABLE` | — | There is no shared benchmark CLI, MCP adapter, or evaluator and resume contract. |

## Application and operations

| IACore source | Subject | Disposition | Target | Reason |
| --- | --- | --- | --- | --- |
| `README.md:L61-L131` | OAuth-alapú setup és visszaellenőrzés | `NOT_APPLICABLE` | — | OAuth login, account provisioning, token lifecycle and model discovery belong to IACore. |
| `README.md:L144-L149` | Benchmark és jóváhagyás | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `README.md:L153` | Mentett, összevethető promptbizonyíték | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `README.md:L177-L207` | Lokális build, provision és startup | `ADAPT_REQUIRED` | [Demo flow][demo] | Retain local setup using the real MVC host and its development Google keys. |
| `docs/architecture.md:L70-L84` | Katalógus és session felelősségi határok | `NOT_APPLICABLE` | — | The target has no catalog/session persistence, session API, SignalR hub, or saved conversations. |
| `docs/architecture.md:L86-L88` | Benchmark és MCP felelősségi határok | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/configuration.md:L5-L18` | Fájl- és loaderownership, terítés | `ADAPT_REQUIRED` | [Configuration][configuration] | Document the actual host's appsettings, launch profiles, and options instead of shared IACore runtime files and culture IDs. |
| `docs/configuration.md:L24-L27` | Cím- és kultúrabeállítás | `ADAPT_REQUIRED` | [Configuration][configuration] | Document the actual host's appsettings, launch profiles, and options instead of shared IACore runtime files and culture IDs. |
| `docs/configuration.md:L31-L44` | Védett helyi storage és migráció | `NOT_APPLICABLE` | — | No file-based store, data root, or storage migration exists. |
| `docs/configuration.md:L48-L73` | Session scope, kulcsok, költség, backup | `NOT_APPLICABLE` | — | The target has no catalog/session persistence, session API, SignalR hub, or saved conversations. |
| `docs/configuration.md:L77-L99` | Jóváhagyott katalógus és seed művelet | `NOT_APPLICABLE` | — | No Elasticsearch indices, seed, catalog matching, or dedicated Elasticsearch provision exists. |
| `docs/configuration.md:L105-L107` | Modul- és providerkapcsolatok | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/configuration.md:L109-L127` | Connection contract és titokforrás | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/configuration.md:L129-L133` | OAuth connection ellenőrzése | `NOT_APPLICABLE` | — | OAuth login, account provisioning, token lifecycle and model discovery belong to IACore. |
| `docs/configuration.md:L137-L139` | Engedélyezett és szűrt diagnosztika | `ADAPT_REQUIRED` | [Integration and security][integration] | Carry over minimized diagnostics using the target HTTP/verification boundary, without inventing a chat correlation contract. |
| `docs/configuration.md:L143-L149` | Kompatibilitási azonosítók migrációja | `NOT_APPLICABLE` | — | No Elasticsearch indices, seed, catalog matching, or dedicated Elasticsearch provision exists. |
| `docs/benchmarking.md:L3-L5` | Transport és konfiguráció tulajdonlása | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/benchmarking.md:L9-L23` | CLI admission, állapot és restore | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/benchmarking.md:L27-L33` | Fixture-ek, evaluator, katalógusbizonyíték | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/benchmarking.md:L37-L48` | V2 célállapot és futtatási terv | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/benchmarking.md:L52-L72` | MCP discovery, approval és runtime gate | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/benchmarking.md:L76-L80` | Eredménykönyvtár, restore és publikálás | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/benchmarking.md:L93-L101` | Mérési revízió, összehasonlíthatóság és folytatás | `NOT_APPLICABLE` | — | The target has no MCP/benchmark runtime, workload profiles, evidence artifacts or resume state. |
| `docs/ai/modules.md:L7-L11` | Legacy intent és katalógusevidencia | `NOT_APPLICABLE` | — | No Elasticsearch indices, seed, catalog matching, or dedicated Elasticsearch provision exists. |
| `docs/ai/modules.md:L28-L38` | Keresés, metadata és tárolt kritériumok | `NOT_APPLICABLE` | — | No Elasticsearch indices, seed, catalog matching, or dedicated Elasticsearch provision exists. |
| `docs/ai/modules.md:L42` | Egyedi modul ID | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/modules.md:L43` | LLM contract és executor | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/modules.md:L44` | Promptcsomagolás és ellenőrzés | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/modules.md:L45` | Kulcsolt DI és connection | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/modules.md:L46` | Új modul verifikálása | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/orchestration.md:L50-L52` | Kiválasztás, hitelesítés, kontextus és hibaút | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/llm-providers.md:L41-L45` | Provider connection és technikai tulajdonlás | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/llm-providers.md:L49-L53` | OpenAI külső contract és string-határok | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/ai/llm-providers.md:L57` | OAuth mód feltételei | `NOT_APPLICABLE` | — | OAuth login, account provisioning, token lifecycle and model discovery belong to IACore. |
| `docs/ai/llm-providers.md:L76-L82` | OAuth élettartam, lezárás, storage és discovery | `NOT_APPLICABLE` | — | OAuth login, account provisioning, token lifecycle and model discovery belong to IACore. |
| `docs/ai/llm-providers.md:L86-L88` | Ollama transport, hibák és credential | `NOT_APPLICABLE` | — | LLM adapter, provider connections, module IDs, prompts, keyed services, and chat execution are absent. |
| `docs/api-reference.md:L27-L44` | Session access és REST contract | `NOT_APPLICABLE` | — | The target has no catalog/session persistence, session API, SignalR hub, or saved conversations. |
| `docs/api-reference.md:L48-L67` | SignalR input, response és exportolt revízió | `NOT_APPLICABLE` | — | The target has no catalog/session persistence, session API, SignalR hub, or saved conversations. |
| `docs/api-reference.md:L71-L88` | Stateful idempotencia, jogosultság és receipt | `NOT_APPLICABLE` | — | The target has no catalog/session persistence, session API, SignalR hub, or saved conversations. |
| `docs/api-reference.md:L90-L122` | Hibakódok és cancellation contract | `ADAPT_REQUIRED` | [Verification and review][verification] | Preserve the target's typed reasons and failure/cancellation checks using its current contracts, without importing hub error codes. |
| `docs/getting-started.md:L3-L13` | Dedikált demo provision, TLS és least privilege | `NOT_APPLICABLE` | — | No Elasticsearch indices, seed, catalog matching, or dedicated Elasticsearch provision exists. |
| `docs/getting-started.md:L15-L42` | Publish, helyi előfeltételek és konfiguráció | `ADAPT_REQUIRED` | [Demo flow][demo] | Transpose operational startup checks to the real demo and its local HTTP flow, with existing integration tests as repeatable evidence. |
| `docs/getting-started.md:L44-L88` | Izolált runtime és helyi ellenőrzés | `NOT_APPLICABLE` | — | The Isolated and machine-wide runtime maintenance instructions identify the source workstation and approved operations only. |
| `docs/getting-started.md:L90-L107` | Interaktív session előfeltételei | `NOT_APPLICABLE` | — | The target has no catalog/session persistence, session API, SignalR hub, or saved conversations. |
| `docs/getting-started.md:L109-L130` | Lokális smoke és hibakeresés | `ADAPT_REQUIRED` | [Demo flow][demo] | Transpose operational startup checks to the real demo and its local HTTP flow, with existing integration tests as repeatable evidence. |
| `docs/getting-started.md:L132-L140` | Session regressziók és lokális futtatás | `NOT_APPLICABLE` | — | The target has no catalog/session persistence, session API, SignalR hub, or saved conversations. |
| `docs/getting-started.md:L142-L146` | Machine-wide runtime külön üzemeltetési feladat | `NOT_APPLICABLE` | — | The Isolated and machine-wide runtime maintenance instructions identify the source workstation and approved operations only. |

## Tooling and settings

| IACore source | Subject | Disposition | Target | Reason |
| --- | --- | --- | --- | --- |
| `.editorconfig:L1` | root | `NOT_APPLICABLE` | — | No committed .editorconfig governs this checkout and no editor root setting was migrated. |
| `.editorconfig:L4` | charset | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L5` | insert_final_newline | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L8` | indent_style | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L9` | trim_trailing_whitespace | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L12` | indent_size | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L15` | indent_size | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L16` | dotnet_sort_system_directives_first | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L17` | csharp_prefer_braces | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.editorconfig:L18` | csharp_style_namespace_declarations | `ADAPT_REQUIRED` | [Code and structure][code] | Use UTF-8, final newline, and observed project/file conventions through documentation and review. No formatter configuration was imported. |
| `.codex/config.toml:L1-L5` | MCP host indítása | `NOT_APPLICABLE` | — | No project MCP server, tool allowlist, or benchmark approval configuration exists. |
| `.codex/config.toml:L6-L10` | MCP tool-allowlist | `NOT_APPLICABLE` | — | No project MCP server, tool allowlist, or benchmark approval configuration exists. |
| `.codex/config.toml:L12-L13` | Start kliensjóváhagyás | `NOT_APPLICABLE` | — | No project MCP server, tool allowlist, or benchmark approval configuration exists. |
| `.codex/config.toml:L15-L16` | Resume kliensjóváhagyás | `NOT_APPLICABLE` | — | No project MCP server, tool allowlist, or benchmark approval configuration exists. |
| `Directory.Build.props:L3` | Célkeretrendszer | `ALREADY_COVERED` | [Enforcement][controls] | All four project files already target net10.0 and enable nullable checks. |
| `Directory.Build.props:L4` | Nullable fordítóbeállítás | `ALREADY_COVERED` | [Enforcement][controls] | All four project files already target net10.0 and enable nullable checks. |
| `Directory.Build.props:L5` | Implicit importok | `ADAPT_REQUIRED` | [Code and structure][code] | The target enables ImplicitUsings in every project and preserves the existing setup. |
| `Directory.Packages.props:L3` | Központi csomagverzió | `NOT_APPLICABLE` | — | The target uses per-project package references and has no committed central version or NuGet source-mapping configuration. |
| `NuGet.Config:L3-L25` | Csomagforrás és mapping | `NOT_APPLICABLE` | — | The target uses per-project package references and has no committed central version or NuGet source-mapping configuration. |
| `.gitignore:L12` | Git ignore minta | `NOT_APPLICABLE` | — | No .env file or loader is used. Placeholders and existing secret mechanisms cover the documented workflow. |
| `.gitignore:L57` | Git ignore minta | `ALREADY_COVERED` | [Git ignore rules][ignore] | The target already ignores this pattern in its existing .gitignore. |
| `.gitignore:L89` | Git ignore minta | `ADAPT_REQUIRED` | [Git ignore rules][ignore] | Use the target's existing artifacts/, bin/, and obj/ rules instead of adding the IACore .artifacts/ spelling. |
| `.gitignore:L270` | Git ignore minta | `ALREADY_COVERED` | [Git ignore rules][ignore] | The target already ignores this pattern in its existing .gitignore. |
| `.gitignore:L271` | Git ignore minta | `ALREADY_COVERED` | [Git ignore rules][ignore] | The target already ignores this pattern in its existing .gitignore. |

[authority]: ../AGENTS.md#rule-precedence
[hard]: ../AGENTS.md#hard-rules
[stop]: ../AGENTS.md#stop_required
[routing]: ../AGENTS.md#task-routing
[workflow]: engineering-guidelines.md#risk-based-workflow
[code]: engineering-guidelines.md#code-and-structure
[integration]: engineering-guidelines.md#integration-and-security
[verification]: engineering-guidelines.md#verification-and-review
[controls]: engineering-guidelines.md#enforcement-in-this-checkout
[gaps]: #control-gaps
[architecture]: architecture.md
[configuration]: configuration.md
[readme]: ../README.md#verification
[demo]: ../README.md#demo-flow
[mvc]: ../Package/RecaptchaSpamDefense.AspNetCore.Mvc/AGENTS.md
[agents]: agent-compatibility.md
[claude]: ../CLAUDE.md
[copilot]: ../.github/copilot-instructions.md
[ignore]: ../.gitignore
