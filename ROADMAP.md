# Roadmap

This is the public delivery plan for Jeninnet.Validation. It is organized by **release**, not by
feature. Each release lists what shipped, what remains open, and what moved to a later version.

Legend: **MUST** ships with the release; **SHOULD** is planned but can move at the scope gate;
**LATER** is intentionally deferred. Status values are `Shipped`, `Open`, `Planned`, `Deferred`,
and `Not planned`.

## Release principles

- **SemVer.** Previews use `1.0.0-preview.N`, release candidates use `1.0.0-rc.N`, stable uses
  `1.0.0`; additive features use minor versions; breaking changes require a major version.
- **One product version.** `Directory.Build.props` owns the single solution-wide `<Version>`;
  package projects must not declare their own version. `AssemblyVersion`/`FileVersion` stay numeric.
- **One public API baseline per TFM and package.** A surface change is never silent.
- **Packages, consumers, docs, AOT, and security are release gates**, not afterthoughts.
- **No dependency without a written reason.** BCL and approved `Microsoft.Extensions.*` packages
  come first.
- **No public artifact links to an internal, unpublished document.**
- **Preview and RC counts are not fixed.** Additional `preview.N` or `rc.N` releases can be cut
  when feedback or release-gate evidence requires another pass.

## Status at a glance

| Release line | Status | Scope |
|---|---|---|
| `1.0.0-preview.6` | **Released 2026-12-24** | Post-publication truthfulness, deterministic zero-allocation gate, localization of the preview.5 message keys, dependency/CI governance; release gates and publication last. |
| `1.0.0-preview.5` | **Released 2026-12-13** | Daily-user rule pack, file/age/business formats, form schema, dispatch options, tooling; published to NuGet with all 28 packages. |
| `1.0.0-preview.4` | **Released 2026-12-03** | Opt-in Quickstart meta-package, universal `net10.0`/`net11.0` dual-targeting, CodeQL, dictionary validation, advanced test assertions; full release gates green. |
| `1.0.0-preview.3` | **Released 2026-11-27** | .NET 11 async DataAnnotations and Options bridges, opt-in rule decision trace, central Roslynator setup, release-gate runner, and the clean-feed consumer matrix. |
| `1.0.0-preview.2` | **Released 2026-11-17** | .NET 10 (LTS) baseline restored; .NET 11 bridge packages and OpenAPI keep net11 assets |
| `1.0.0-preview.1` | **Released 2026-11-13** | .NET 11 (STS) first preview; .NET 11 + C# 15 platform and authoring features |
| `1.0.0-rc.1` … `rc.N` | **Conditional** | Release-candidate hardening; release-blocking fixes only |
| `1.0.0` | **Planned** | First stable release |
| `1.1.0-preview.1` … `1.1.0` | **Planned** | Follow-up .NET 11 feedback and additive API review (async bridges promoted to preview.3) |
| Post-1.0 candidates | **Deferred / demand-driven** | Optional features that are not committed |
| Explicit exclusions | **Not planned** | Out-of-scope capabilities |

---

# 1.0.0-preview.6 — Released 2026-12-24

**Goal:** close the gaps the `1.0.0-preview.5` publication exposed — truthful documents, a
deterministic zero-allocation gate on every CI runner, complete localization for the message keys
added in preview.5, and dependency/CI governance — before any new feature surface is considered.

## Planned scope

- [x] **Post-publication truthfulness.** Every public document describes the shipped state
  (`1.0.0-preview.5` published 2026-12-13), and the README-claims gate verifies publication
  statements instead of expecting pre-publication wording.
- [x] **Deterministic zero-allocation gate.** The happy-path allocation test reports the same
  result on the Windows, Ubuntu, and macOS runners so the published hot-path claim is checked
  everywhere instead of failing intermittently on two of them.
- [x] **Localization completeness.** The 18 message keys added in preview.5 are translated in the
  61 culture packs that still fall back to English, with a gate that rejects a future key shipping
  English-only across every pack.
- [x] **Dependency and CI governance.** Open dependency updates land through the same required
  checks as every other change; workflow path filters and the branch ruleset agree on which checks
  a pull request must report.

## Version snapshot

| Dimension | Status |
|---|---|
| Version | `1.0.0-preview.6` (central, `Directory.Build.props`) |
| Build | **Verified:** 0 warnings / 0 errors on a Release build |
| Tests | **Verified:** 1,509/1,509 across 20 test assemblies on `net10.0` and `net11.0` |
| Packages | **Verified:** 28 packable packages; contents, budget, versions, consumer smoke and matrix green |
| Public API | Additive only: reviewed `Unshipped` entries with explicit diff approvals; the binary surface gate is green |
| Release gates | **Verified locally:** 33 gates, 0 failed (3 skipped by switch), report under `artifacts/release/1.0.0-preview.6/` |
| Sonar | **Verified locally:** quality gate OK, 0 open issues, 82.0% new-code coverage, 0.0% duplicated lines |

## Release gates

- [x] Version alignment, release notes, and the full release-gate runner on `1.0.0-preview.6`.
- [x] Tag, GitHub Release, and all 28 packages published to NuGet.

---

# 1.0.0-preview.5 — Released 2026-12-13

**Goal:** ship the daily-user validation pack, close the release-confidence work, and keep the
`net10.0` baseline and additive `net11.0` assets unchanged.

## Completed on this branch

- [x] **File-upload validation pack.** `FileSize`, `ContentType`, `FileSignature`, and
  `ImageDimensions` for `byte[]`, `Stream`, `FileInfo`, and `IFormFile`; file-aware ASP.NET Core
  filters and `AddFileValidation`.
- [x] **Age and date-of-birth rules.** `MinimumAge`/`MaximumAge` with UTC `TimeProvider`, fixed
  `DateOnly` reference dates, and a documented leap-day policy.
- [x] **Business formats.** `Slug`, `Hostname`, `Json`, `Xml`, `SemVer`, `CountryCode`,
  `LanguageCode`, `CurrencyCode`, `Ean13`, `UpcA`, and `HexColor`.
- [x] **External checks.** `UniqueAsync` with a per-walk cache, update-skip support, and
  server-only client metadata.
- [x] **Conditional schema parity.** Declarative `Equal` conditions map to JSON Schema
  `allOf`/`if/then` and client `effect`/`reason`.
- [x] **Authoring and diagnostics.** `jeninnet messages`, `jeninnet doctor`, rule/test coverage,
  leaf-level property targeting, format policy options, and copy sanitization.
- [x] **Polymorphic dispatch.** Opt-in nearest-base fallback and fail-fast unregistered types;
  exact-type dispatch remains the default.
- [x] **Form schema.** Descriptor-driven `FormSchemaWriter` in `ClientRules.Forms`.
- [x] **Release confidence.** Test hardening, OpenAPI transformer correction, Schema/OpenAPI audit,
  diagnostic-count truthfulness, sanitize generator edges, and the `MultipleOf` fix.

## Scope decisions

- The `net8.0`/`net9.0` reach evaluation was rejected: both frameworks are out of support,
  and the current dependency graph cannot produce honest assets. `net10.0`/`net11.0` remain the only
  targets.
- Publication completed on 2026-12-13: the release commit was tagged `v1.0.0-preview.5`, the
  GitHub Release was published as a pre-release, and all 28 packages were indexed on NuGet.

## Version snapshot

| Dimension | Status |
|---|---|
| Version | `1.0.0-preview.5` (central, `Directory.Build.props`) |
| Target frameworks | `net10.0` baseline + `net11.0` additive for every shipping library; analyzer `netstandard2.0`; Migration `net10.0` |
| Build | **Verified:** 0 warnings / 0 errors on a clean Release build |
| Tests | **Verified:** 1,496/1,496 across 20 test assemblies on `net10.0` and `net11.0` |
| Packages | **Verified:** 28 packable packages; contents, budget, consumer smoke, and consumer matrix |
| Public API | **Verified:** 28 package baselines; reviewed additive changes |
| Release gates | **Verified locally:** 31 gates — 29 passed, 2 reported-only (coverage/sonar), report under `artifacts/release/1.0.0-preview.5/` |

---

# 1.0.0-preview.4 — Released 2026-12-03

**Goal:** keep the `1.0.0-preview.4` release scope intact while closing the remaining preview
gates and adding the opt-in Quickstart meta-package and universal .NET 10/.NET 11 dual-targeting.
Release gates passed on a clean commit; tag `v1.0.0-preview.4` published via GitHub Actions.

## Completed on this branch

- [x] **Opt-in Quickstart meta-package.** `Jeninnet.Validation.Quickstart` (26th package)
  bundles the core engine, ASP.NET Core integration, localization, JSON Schema, OpenAPI, and
  client rules for the documented ASP.NET Core scenario; analyzers stay explicit.
- [x] **Dual-target every shipping library.** All 24 libraries now ship `net10.0` and
  `net11.0` assets (was 5). Quickstart gained a proper `net11.0` dependency group, resolving the
  original NU1605 downgrade. `Analyzers` stays `netstandard2.0`; `Migration` stays `net10.0`.
- [x] **CodeQL workflow.** `.github/workflows/codeql.yml` (manual build mode, .NET 11 SDK + .NET 10 runtime, triggers on `main`/PR/schedule).
- [x] **Analyzer hygiene.** S4136 overload grouping fixed in `CompositeValidator`; intentional
  `VAL0011`/`VAL0012` sample diagnostics restored for analyzer-package testing.
- [x] **Documentation refresh.** README, book introduction, compatibility, package map, AOT matrix,
  and operations docs updated to reflect universal dual-targeting and Quickstart.
- [x] **Release gates.** Full gate run: 31 gates, 29 passed, 2 reported-only (coverage/sonar);
  1,250/1,250 tests; 0 warnings/0 errors; `dotnet format` clean.

## Version snapshot

| Dimension | Status |
|---|---|
| Version | `1.0.0-preview.4` (central, `Directory.Build.props`) |
| Target frameworks | `net10.0` baseline + `net11.0` additive for all 26 shipping libraries; analyzer `netstandard2.0`; Migration `net10.0` |
| Build | **Verified:** 0 warnings / 0 errors on a clean Release build |
| Tests | **Verified:** 1,250/1,250 across 20 test assemblies on `net10.0` and `net11.0` |
| Packages | **Verified:** 28 packable packages; contents, budget, consumer smoke, and consumer matrix (28 x 2 frameworks, 10 scenarios) |
| Public API | **Verified:** 28 package baselines; 207 approved additive changes (net10.0 + net11.0 mirrors) |
| Release gates | **Verified locally:** 31 gates — 29 passed, 2 reported-only |


---

# 1.0.0-preview.3 — Released 2026-11-27

**Goal:** ship the two .NET 11 async bridges promoted from `1.1.0`, keep the `net10.0` baseline
unchanged, and close the preview release gates. Tagged `v1.0.0-preview.3` and published to NuGet
on 2026-11-27.

**Scope re-cut (2026-11-23):** a maintainer value review promoted async DataAnnotations and async
Options into this release. The post-1.0 candidates remain deferred. No other feature is added
without another explicit re-cut.

## Completed in this version

- [x] **Async DataAnnotations bridge.** `JeninnetValidatableAttribute` and
  `JeninnetValidatePropertyAttribute` use `AsyncValidationAttribute` on `net11.0`;
  `Validator.ValidateObjectAsync`/`TryValidateObjectAsync` run async-only validators, including
  scoped resolution and cancellation. `net10.0` remains synchronous.
- [x] **Async Options validation.** `AddValidatedOptions<T>()` registers the async options validator
  on `net11.0`; asynchronous startup runs async-only validators, including named options and
  cancellation. `net10.0` remains synchronous.
- [x] **Central Roslynator setup.** Roslynator 5.0.1 is versioned once and referenced once for every
  C# project; nine RCS diagnostics were fixed without suppressions.

## Version snapshot

| Dimension | Status |
|---|---|
| Version | `1.0.0-preview.3` (central, `Directory.Build.props`) |
| Target frameworks | `net10.0` baseline for every shipping library; `net11.0` additive assets for `DataAnnotations`, `Extensions.Validation`, and the three OpenAPI adapters; analyzer `netstandard2.0`; Migration `net10.0` |
| Build | **Verified:** 0 warnings / 0 errors on a clean Release build |
| Tests | **Verified:** 1,142/1,142 at the release-prepared commit `f274bbd`; test-only commits followed before the merge |
| Format/docs | **Verified:** `dotnet format`, doc links, README claims, Arabic text, source headers, docfx metadata/build, and API reference |
| Packages | **Verified:** 25 packable packages at the tag; contents, central-version alignment, and local-feed dry run |
| Public API | **Verified:** baselines for all 25 packable projects, including the per-TFM net11 DataAnnotations override |
| Release gates | **Verified locally:** 31 gates — 29 passed, 2 reported-only (coverage/sonar) at the release-prepared commit |
| API freeze | **Verified:** diff against `v1.0.0-preview.2`; 1 approved additive API, 0 removals, 0 signature changes |
| Coverage | **Local SonarQube:** 81.6% coverage, 0.0% duplicated lines, 0 open issues; client JavaScript coverage imported via LCOV |

## Open gates

- [x] **MUST — Build, test, format, headers, docs, AOT, package, and consumer evidence.** Verified on
  the preview.3 branch.
- [x] **MUST — Release gate runner.** Local run green with 31 gates: 29 passed and 2 reported-only
  external gates; the publish workflow uploads `release-gates-1.0.0-preview.3` from
  `scripts/release/run-release-gates.ps1`.
- [x] **MUST — Local coverage/Sonar evidence.** Local SonarQube at `c35344c`: 81.6% coverage,
  0.0% duplicated lines, 0 open issues; client JavaScript coverage is imported via LCOV.
- [ ] **MUST — CI SonarCloud/ReportGenerator** on the release commit; run after the branch is
  pushed and before NuGet publication, then fix any workflow findings.
- [x] **SHOULD — Examples matrix.** The runnable samples cover core, advanced, async, integration,
  localization, diagnostics, and client-rule scenarios.
- [x] **MUST — Version alignment.** Central and package versions agreed at the release-prepared
  commit; the tag and published packages were created at publication on 2026-11-27.
- [x] **MUST — Preview.3 publication.** `1.0.0-preview.3` was pushed to NuGet and tagged on
  2026-11-27.
- [x] **SHOULD — Release notes** with the preview delta.
- [ ] **SHOULD — Template package.** Publish `Jeninnet.Validation.Templates` after the preview feed
  is live.

---

# 1.0.0-preview.2 — Released 2026-11-17

**Goal:** restore.NET 10 (LTS) as the baseline target while keeping.NET 11 (STS) as an additive
target for the packages that expose.NET 11-only APIs. The first preview shipped `net11.0` only;
this preview makes the same feature set consumable from.NET 10 without changing the public API.
It was published to NuGet on 2026-11-17.

## Version snapshot

| Dimension | Status |
|---|---|
| Version | `1.0.0-preview.2` (central, `Directory.Build.props`) |
| Target frameworks | `net10.0` baseline for every shipping library; `net11.0` added for `DataAnnotations`, `Extensions.Validation`, and the three OpenAPI adapters; analyzer `netstandard2.0` |
| Language | C# 15 (`LangVersion=15.0`); SDK pinned to.NET `11.0.100` |
| Build | **Verified:** 0 errors, 0 warnings |
| Tests | **Verified:** 1,038/1,038 passing across `net10.0` and `net11.0` (997 on the net10 baseline) |
| Analyzers | **Verified:** clean; diagnostics `VAL0001`–`VAL0034` (`VAL0026` unused) |
| AOT/trimming | **Verified:** shipping libraries `IsAotCompatible`; NativeAOT smoke publishes and runs in CI |
| Packages | **Verified:** 25 packable packages; package contents and dual-TFM consumer smoke verified |
| Public API | **Verified:** 25 package baselines with the `RS0016`/`RS0017` gate |
| Coverage | **Pending:** re-run SonarCloud and ReportGenerator on the preview.2 release commit |
| Localization | **Available:** 63 cultures; sibling `Jeninnet.Localization.*` packages are on `1.0.0` |

## Completed in this version

### Platform and build

- [x] **MUST —.NET 10 baseline.** Every shipping library targets `net10.0`; the analyzer stays on
  `netstandard2.0`.
- [x] **MUST —.NET 11 assets.** Every shipping library now ships both `lib/net10.0` and
  `lib/net11.0`; the DataAnnotations, Extensions.Validation, and OpenAPI packages additionally
  expose.NET 11-only APIs on their `net11.0` assets.
- [x] **MUST — Per-target package versions.** OpenAPI uses Microsoft.AspNetCore.OpenApi 10.0.14 +
  Microsoft.OpenApi 2.x on net10, and 11.0.0 + 3.x on net11; Swashbuckle uses 10.3.1 / 11.0.1.
- [x] **MUST — Per-target output paths.** `AppendTargetFrameworkToOutputPath=true` prevents net10
  and net11 dependency assets from mixing in one output folder.
- [x] **MUST — Dual-TFM tests.** Bridge tests and OpenAPI adapter tests run on both targets; the
  rest of the suite runs on the net10 baseline.
- [x] **MUST — Central versioning and package set.** 25 packable packages with no per-project
  versions.

### Engine, rules, and execution

- [x] Attribute-driven generation and fluent authoring share one engine and executable conformance tests.
- [x] Rule sets, rule/property include-exclude, class- and rule-level cascade, fail-fast, and
  `ValidationCallOptions`.
- [x] Per-rule `When`/`WhenAsync`/`Unless`/`UnlessAsync`, `ApplyConditionTo`, and dependent rules.
- [x] Lifecycle hooks (`PreValidate`, `PreValidateAsync`, `OnFailure`, `OnFailureAsync`).
- [x] Shared `ValidationContext<T>` with `Root`, pooled `RootData`, and `ServiceProvider`.
- [x] Custom/custom-async rules with context and multi-error emission.
- [x] Collection counts, `ForEach`/`Where`/`WhereAsync`, and collection element rules.
- [x] Dedicated format rules (`ExactLength`, `Base64String`, `FileExtensions`), `UniqueItems`, and
  `MultipleOf`.
- [x] Inheritance/polymorphism, rule templates, input sanitization, `[Flags]` enums, and full
  property-chain helpers.
- [x] Strict-async guard and `VAL0016`; synchronous validation never silently drops async rules.

### Integrations

- [x] ASP.NET Core minimal API, MVC auto-validation, endpoint filters, binding sources,
  interceptors, and ProblemDetails mapping.
- [x] MediatR pipeline and `ErrorOr`/`FluentResults`/`CSharpFunctionalExtensions` result adapters.
- [x] DataAnnotations class/property bridges.
- [x] Blazor `EditContext` adapter with async submit, debounce, and static SSR client validation.
- [x] `ObservableValidationAdapter<TModel>` (`INotifyDataErrorInfo`) for WPF/MAUI/Avalonia.
- [x] Microsoft.Extensions.Validation bridge with net10 + net11 assets.
- [x] HotChocolate GraphQL middleware and gRPC server interceptor.
- [x] ASP.NET Core `IStringLocalizer`/resx bridge with explicit culture control.
- [x] Optional observability (`ActivitySource`/`Meter`) and opt-in ProblemDetails enrichment.

### Metadata, schemas, and clients

- [x] Frozen validator descriptors and `Describe()` for fluent and generated validators.
- [x] Deterministic JSON Schema (draft 2020-12) generation with nested `$defs`/`$ref`.
- [x] OpenAPI constraints, naming-policy awareness, Swashbuckle adapter, and NSwag adapter.
- [x] Client-rule export (JSON/TypeScript/JavaScript) and a dependency-free client evaluator.
- [x] Generated client catalog with server fallback.

### Localization

- [x] Built-in packs for 63 cultures with key/placeholder consistency and RTL support.
- [x] Runtime `IValidationMessageCatalog` for culture/message additions, overrides, and removals.
- [x] Unified message placeholders, authored-message precedence, and ICU plural/select opt-in.
- [x] Localized domain rule packs (IBAN, VAT, postal code, national ID, password strength, UUID,
  ULID, Dutch BSN/btw/postcode).

### Quality, tooling, and documentation

- [x] 33 diagnostics and code fixes; analyzer family phase 1 + 2.
- [x] `Jeninnet.Validation.Assertions` test helpers.
- [x] `jeninnet migrate` CLI with readiness score and golden migration tests.
- [x] Public API baselines, DocFX API reference, and compatibility policy.
- [x] AOT/trimming evidence, allocation audit, and benchmark evidence.
- [x] Architecture tests, coverage gate, vulnerability gate, package content checks, and consumer
  smoke tests.
- [x] 26 sample projects, the `jeninnet-validator` template, and the documentation book.
- [x] README, package READMEs, ROADMAP, CHANGELOG, release notes, and migration tooling.

## Open release gates

- [x] **MUST — Preview.1 publication.** `1.0.0-preview.1` was pushed to NuGet and tagged on 2026-11-13.
- [x] **MUST — Preview.2 publication.** `1.0.0-preview.2` was pushed to NuGet and tagged on 2026-11-17.
- [ ] **MUST — Release checklist.** Record the build/test matrix, docs, AOT, package validation and
  dependency budget, consumer validation, vulnerability scan, and installation smoke test.
- [ ] **SHOULD — Consumer validation.** Validate the published packages from a clean consumer feed
  on both `net10.0` and `net11.0` before the preview announcement.
- [ ] **SHOULD — Template package.** Publish `Jeninnet.Validation.Templates` once the preview feed is
  live; the repo-local `dotnet new install` path is tested.

## Moved out of this version (historical; async bridges promoted on 2026-11-23)

- **Promoted to `1.0.0-preview.3` (2026-11-23) — Async DataAnnotations bridge.**
  `AsyncValidationAttribute`, `IAsyncValidatableObject`, and `Validator.ValidateObjectAsync` support.
- **Promoted to `1.0.0-preview.3` (2026-11-23) — Async Options validation.**
  `IAsyncStartupValidator`/`IAsyncValidateOptions<T>` support.
- **Post-1.0 candidates (deferred, demand-driven):** ReactiveUI/ReactiveValidation integration,
  custom-attribute source generation, and client message packs.

---

# Later release lines

Detailed checklists for `preview.4`, `rc`, `1.0.0`, `1.1.0`, and post-1.0 candidates are
maintained separately and are not part of this preview commitment. The public commitments remain:

- **`1.0.0-preview.4 … preview.N`:** preview fixes plus the 2026-11-30 scope re-cuts for
  reflection-free generated-validator registration, user-defined attribute source generation,
  client-side conditions and dependent rules, localized client message packs, migration codemod
  coverage expansion, the repo-local reusable rule-pack authoring template, lifecycle hook context
  with root data and service access, index-aware collection member paths, the opt-in Quickstart
  meta-package, and dual-targeting every shipping library for .NET 10 and .NET 11; plus CodeQL
  security scanning and documentation refresh; no other new features.
- **`1.0.0-rc.1 … rc.N`:** API freeze and release-blocking fixes only.
- **`1.0.0` stable:** full quality gate, long-run benchmark, SBOM/checksums/signing decision,
  mutation evaluation, and the curated example matrix.
- **`1.1.0`:** follow-up additive .NET 11 work; the two original async bridges already ship in
  `1.0.0-preview.4`.
- **Post-1.0:** demand-driven candidates only; no commitment.

---

## Release gates (every release)

- Build: 0 warnings / 0 errors; `dotnet format` clean.
- Tests: the full suite green on every supported TFM.
- Sonar: coverage above 80% on the runtime scope, zero duplicated lines, zero open issues.
- AOT: shipping libraries trim/AOT clean; the smoke harness publishes and runs.
- Packages: every packable project produces a valid package with README, license, and SourceLink.
- Documentation: links, README claims, Arabic text, and package READMEs verified.
- Version: tag, central version, and package version agree; previews use `1.0.0-preview.N` and
  release candidates use `1.0.0-rc.N`.

---

*Localization providers, translation services, and localization storage backends are owned by the
sibling Jeninnet.Localization repository and are intentionally out of scope here.*
