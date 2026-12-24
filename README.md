# Jeninnet.Validation

[![CI](https://img.shields.io/github/actions/workflow/status/TarekNajem04/Jeninnet.Validation/ci.yml?branch=main&label=CI)](https://github.com/TarekNajem04/Jeninnet.Validation/actions/workflows/ci.yml)
[![Documentation](https://img.shields.io/github/actions/workflow/status/TarekNajem04/Jeninnet.Validation/docs-build.yml?branch=main&label=docs)](https://tareknajem04.github.io/Jeninnet.Validation/)
[![NuGet version](https://img.shields.io/nuget/vpre/Jeninnet.Validation)](https://www.nuget.org/packages/Jeninnet.Validation/)
[![NuGet downloads](https://img.shields.io/nuget/dt/Jeninnet.Validation)](https://www.nuget.org/packages/Jeninnet.Validation/)
[![GitHub release](https://img.shields.io/github/v/release/TarekNajem04/Jeninnet.Validation?include_prereleases)](https://github.com/TarekNajem04/Jeninnet.Validation/releases)
[![License: MIT](https://img.shields.io/github/license/TarekNajem04/Jeninnet.Validation)](LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/TarekNajem04/Jeninnet.Validation)](https://github.com/TarekNajem04/Jeninnet.Validation/stargazers)
[![GitHub contributors](https://img.shields.io/github/contributors/TarekNajem04/Jeninnet.Validation)](https://github.com/TarekNajem04/Jeninnet.Validation/graphs/contributors)

[![SonarQube Cloud](https://sonarcloud.io/images/project_badges/sonarcloud-light.svg)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Reliability Rating](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=reliability_rating)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Security Rating](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=security_rating)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Maintainability Rating](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=sqale_rating)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Technical Debt](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=sqale_index)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

![api stability: baselines ok](badges/api-stability.svg) ![architecture: invariants ok](badges/architecture.svg) ![target framework: net10.0/net11.0](badges/frameworks.svg) ![obsolete members: 0](badges/obsolete.svg) ![public surface: frozen ok](badges/public-surface.svg)

**📖 Documentation:** [tareknajem04.github.io/Jeninnet.Validation](https://tareknajem04.github.io/Jeninnet.Validation/) — the complete reference book, guides, API reference, and samples.

- **Status:** `1.0.0-preview.5` published to NuGet on 2026-12-13; the latest published preview is `1.0.0-preview.5` on [NuGet](https://www.nuget.org/packages/Jeninnet.Validation/1.0.0-preview.5).
- **Documentation:** [Jeninnet.Validation reference book](https://tareknajem04.github.io/Jeninnet.Validation/)
  ([source](docs/en/README.md)) and the
  [Why Jeninnet?](docs/en/01-getting-started/00-why-jeninnet.md) decision page.
- **Target frameworks:** Every shipping library targets `net10.0` and `net11.0`; the analyzer targets `netstandard2.0`; the Migration tool targets `net10.0` (with roll-forward). The `net10.0` asset is the LTS baseline; the `net11.0` asset adds .NET 11-only API surface where it exists. The standard set is defined once as `RuntimeTargetFrameworks` in `Directory.Build.props`: projects that ship it reference `$(RuntimeTargetFrameworks)`, exceptions keep an explicit list with a comment, and an architecture test rejects a hardcoded standard set.
- **Language:** C# 15 (`LangVersion=15.0`), built with the .NET 11 SDK; the `net10.0` assets are
  consumable from .NET 10 applications.
- **Security:** report privately through [GitHub Security Advisories](.github/SECURITY.md); see
  [SECURITY.md](.github/SECURITY.md).
- **Support:** see [SUPPORT.md](.github/SUPPORT.md) and the [documentation](docs/en/README.md).

Jeninnet.Validation is a modular validation framework for .NET. It combines **attribute-driven rule
declaration** with a **Roslyn source generator** to produce efficient, type-safe validators at
compile time. A fully typed fluent API is available for dynamic rules, dependency injection, and
cross-cutting scenarios. Both authoring paths feed one engine and are pinned by executable
conformance tests.

## Documentation

The complete reference book is published at
**[tareknajem04.github.io/Jeninnet.Validation](https://tareknajem04.github.io/Jeninnet.Validation/)**.

| I want to… | Read |
| --- | --- |
| Install and validate my first model | [Getting started](docs/en/01-getting-started/03-quick-start.md) |
| Use the fluent API | [Fluent authoring](docs/en/02-guides/01-fluent-authoring.md) |
| Use attributes and the source generator | [Attribute authoring](docs/en/02-guides/02-attribute-authoring.md) |
| Write a custom rule or extend the rule model | [Custom rules](docs/en/02-guides/07-custom-rules.md) |
| Look up a rule or the public API | [Rule reference](docs/en/03-reference/02-rule-reference.md) · [API reference](docs/en/03-reference/08-api-reference.md) |

## Why Jeninnet?

- **.NET 11 async bridges.** Async DataAnnotations (`ValidateObjectAsync`) and async Options
  validation run on the `net11.0` assets; the `net10.0` baseline remains synchronous.
- **One model → validator + JSON Schema + OpenAPI + client rules.** One compile-time metadata
  pipeline, no hand-maintained second source.
- **Compile-time safety.** 40 `VAL` diagnostics and 11 code fixes reject invalid rule configurations
  before the code runs.
- **AOT + 0 B/op.** No runtime reflection on the validation path; the happy path is allocation-free
  ([benchmarks](docs/en/04-operations/06-benchmarks.md), [audit](docs/en/04-operations/07-allocation-audit.md)).
- **Extensible without forking.** Built-in rules are sealed to keep the hot path devirtualizable and
  the metadata truthful; extend through `Custom`/`CustomAsync`, `RuleTemplate`,
  `SyncValidateRule`/`AsyncValidateRule`, or the rule interfaces
  ([custom rules](docs/en/02-guides/07-custom-rules.md#why-built-in-rules-are-sealed)).
- **63 cultures and real integrations.** Multi-source localization, ICU plural/select, ASP.NET Core,
  MediatR, DataAnnotations, Blazor, GraphQL, gRPC, and desktop `INotifyDataErrorInfo`.
- **Adoption tooling.** The optional `jeninnet` tool reports a readiness score, applies safe
  codemods, and marks every uncertain pattern for review.

## Conceptual model

- **Declarative authoring.** `[Validate]` on a model plus rule attributes; the source generator emits
  a readable partial validator.
- **Fluent authoring.** `Validator<T>` and `ValidatorRuleBuilder<T>` for dynamic rules, conditions,
  and injected services.
- **One execution engine.** Cascade modes, fail-fast, rule sets, include/exclude strategy, lifecycle
  hooks, shared context, and a strict asynchronous contract.
- **Metadata pipeline.** Frozen descriptors feed JSON Schema, OpenAPI constraints, client-rule
  export, and a client evaluator.
- **DI-first, AOT-safe.** `AddValidation()` reads the generated catalog without reflection; explicit
  registration remains available for fluent validators.
- **Localization and integrations.** Message packs and providers are owned by the sibling
  [Jeninnet.Localization](https://github.com/TarekNajem04/Jeninnet.Localization) platform.

## Repository layout

| Area | Contents |
|---|---|
| Runtime (`src/`) | `Jeninnet.Validation`, `Jeninnet.Validation.Abstractions` |
| Build-time (`src/`) | `Jeninnet.Validation.Analyzers` (source generator + misuse analyzers) |
| Integrations (`src/`) | `AspNetCore`, `Extensions.Validation`, `DataAnnotations`, `Blazor`, `Observable`, `MediatR` + result adapters, `GraphQL`, `Grpc` |
| Metadata and clients (`src/`) | `JsonSchema`, `OpenApi`, `OpenApi.Swashbuckle`, `OpenApi.NSwag`, `ClientRules` |
| Localization and domain (`src/`) | `Localization`, `Localization.AspNetCore`, `Rules.Domain`, `Rules.Dynamic`, `Guards`, `Diagnostics`, `Assertions` |
| Tests (`tests/`) | 20 MSTest projects (17 on the net10 baseline plus 3 net11 bridge/OpenAPI suites) covering the engine, analyzers, integrations, architecture, packaging, and the `net10.0`/`net11.0` matrix |
| Samples (`samples/`) | 26 sample projects, including the Clean Architecture and XML-localization samples |
| Templates (`templates/`) | `jeninnet-validator` and `jeninnet-rulepack` `dotnet new` templates |
| Tooling (`scripts/`) | Release gates, build, coverage, Sonar, package, API, localization, badge, template, and cleanup tools; see [`scripts/README.md`](scripts/README.md) |
| Client (`client/`) | Dependency-free JavaScript/TypeScript client evaluator |
| Documentation (`docs/`) | The reference book, DocFX site, and release evidence |

The repository builds **28 packable projects** (28 packages), including the opt-in
`Jeninnet.Validation.Quickstart` meta-package. See the
[package map](docs/en/appendix/02-package-map.md) for the complete list and when to use each package.
For the one-reference ASP.NET Core start, see
[One-reference quickstart](docs/en/01-getting-started/05-quickstart-package.md). Generated folders
such as `bin/`, `obj/`, `artifacts/`, `out/`, `BenchmarkDotNet.Artifacts/`, and `TestResults/` are
ignored; see [`scripts/clean/README.md`](scripts/clean/README.md) before deleting them.

## Quick start

```bash
dotnet add package Jeninnet.Validation --version 1.0.0-preview.6
dotnet add package Jeninnet.Validation.Analyzers --version 1.0.0-preview.6
```

```csharp
namespace MyApp.Models;

using Jeninnet.Validation.Attributes;

[Validate]
public partial class User
{
    [NotEmpty]
    public string? Name { get; set; }

    [NotEmpty, Email]
    public string? Email { get; set; }

    [InclusiveBetween(18, 120)]
    public int Age { get; set; }
}
```

```csharp
using Jeninnet.Validation.Abstractions;
using Jeninnet.Validation.Catalog;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Models;

var services = new ServiceCollection();
services.AddValidation();

using var provider = services.BuildServiceProvider();
var validator = provider.GetRequiredService<IValidator<User>>();
var result = validator.Validate(new User { Name = "", Email = "bad", Age = 10 });

foreach (var error in result.Errors)
{
    Console.WriteLine($"{error.MemberName}: {error.Message ?? error.MessageKey}");
}
```

Synchronous `Validate` is strict: async-only validators throw
`AsyncValidatorInvokedSynchronouslyException`; use `ValidateAsync` for `MustAsync`, `CustomAsync`,
and async conditions.

For the complete walkthrough, see [Quick start](docs/en/01-getting-started/03-quick-start.md),
[Fluent authoring](docs/en/02-guides/01-fluent-authoring.md), and the
[rule reference](docs/en/03-reference/02-rule-reference.md).

## Building and testing

```bash
dotnet build Jeninnet.Validation.slnx -c Release
dotnet test  Jeninnet.Validation.slnx -c Release
dotnet format Jeninnet.Validation.slnx --verify-no-changes --no-restore --exclude samples/Jeninnet.Validation.Analyzers.Sample.Console samples/Jeninnet.Validation.AotSmoke
```

The current suite runs **1,509 tests** across 20 test assemblies on `net10.0` and `net11.0`.
Package validation uses the packed local feed:

```bash
dotnet pack Jeninnet.Validation.slnx -c Release -o artifacts/packages
pwsh scripts/package/check-package-contents.ps1 -PackagesPath artifacts/packages
pwsh scripts/package/check-consumer-smoke.ps1 -PackagesPath artifacts/packages
```

Run the full release gate with one command:

```powershell
pwsh scripts/release/run-release-gates.ps1
```

It writes `artifacts/release/<version>/release-gates.md` and `release-gates.json`, plus one log per
gate. See [`scripts/release/README.md`](scripts/release/README.md) for skip switches and report
details.

## Documentation

| Start here | What it covers |
|---|---|
| [Documentation book](docs/en/README.md) | Full table of contents and reading paths |
| [Introduction](docs/en/01-getting-started/01-introduction.md) | Problem space, authoring models, and design goals |
| [Package map](docs/en/appendix/02-package-map.md) | All packages and when to add each one |
| [One-reference quickstart](docs/en/01-getting-started/05-quickstart-package.md) | Opt-in ASP.NET Core start with one package reference |
| [Core API](docs/en/03-reference/01-core-api.md) | `IValidator<T>`, options, results, and context |
| [Rules](docs/en/03-reference/02-rule-reference.md) | Built-in rules, attributes, and fluent methods |
| [Diagnostics](docs/en/03-reference/03-diagnostics.md) | `VAL` diagnostics and code fixes |
| [Metadata](docs/en/03-reference/04-metadata.md) | Descriptors, JSON Schema, OpenAPI, and client rules |
| [Integrations](docs/en/03-reference/05-integration-packages.md) | ASP.NET Core, MediatR, Blazor, DataAnnotations, GraphQL, gRPC, and more |
| [Compatibility](docs/en/03-reference/06-compatibility-and-versions.md) | Supported runtimes, versioning, and API policy |
| [AOT and trimming](docs/en/04-operations/02-aot-and-trimming.md) | AOT posture and verification |
| [Benchmarks](docs/en/04-operations/06-benchmarks.md) | Performance evidence and methodology |
| [Known limitations](docs/en/03-reference/07-known-limitations.md) | Boundaries to read before adopting |
| [Roadmap](ROADMAP.md) | Release plan by version |
| [Changelog](CHANGELOG.md) | Work grouped by release |

Release notes: [.github/release-notes/v1.0.0-preview.5.md](.github/release-notes/v1.0.0-preview.5.md).

## Using Validation with Jeninnet.CQRS

`Jeninnet.CQRS` is a sibling Jeninnet package that depends on Validation; the dependency direction is
CQRS → Validation. The full runnable example lives in the CQRS repository:

- [Validation × CQRS showcase](https://github.com/TarekNajem04/Jeninnet.CQRS/tree/main/samples/Jeninnet.CQRS.Sample.ValidationShowcase)
- [CQRS validation guide](https://github.com/TarekNajem04/Jeninnet.CQRS/blob/main/docs/guides/validation.md)

## Contributing

The project is in an API stabilization phase; source contributions are limited to maintainers.
Issues, design feedback, documentation fixes, and migration reports are welcome. Read
[CONTRIBUTING.md](CONTRIBUTING.md), [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), and
[SECURITY.md](.github/SECURITY.md) before opening an issue or pull request.

## License

MIT — see [LICENSE](LICENSE). Package dependencies and their licenses are listed in the packaged
package metadata and the repository's dependency manifests.
