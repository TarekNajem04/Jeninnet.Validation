# Introduction

Jeninnet.Validation is a validation framework for .NET applications targeting .NET 10 (LTS) and
.NET 11 (STS). It offers two authoring styles over a single execution engine:

- **Fluent authoring** — derive from `Validator<T>` and declare rules with `RuleFor`.
- **Attribute authoring** — annotate a model with `[Validate]`, `[NotEmpty]`, `[Length]`, and let
  the Roslyn source generator emit the validator at compile time.

Both styles produce the same `IValidator<T>` contract, the same `ValidationResult`, and the same
error model. The engine is deterministic, allocation-free on the happy path, and designed for
trimming and Native AOT.

## Why a validation framework at all?

Validation is a cross-cutting concern that touches every boundary of an application: HTTP
endpoints, message handlers, background jobs, and domain services. When it is scattered across
controllers, DTOs, and ad-hoc `if` statements, three things happen:

1. **Rules drift.** The same invariant is reimplemented in several places, and they disagree.
2. **Metadata is lost.** JSON Schema, OpenAPI, and client-side rules are maintained by hand and
   fall out of sync with the server.
3. **Performance degrades.** Runtime reflection and per-request allocation become the bottleneck.

Jeninnet.Validation addresses all three by making the validator the single source of truth and
deriving everything else — schema, OpenAPI constraints, client rules, localized messages — from
the same compile-time metadata.

## What the library gives you

- A complete rule surface: presence, comparison, string shape, date/time, collections, nesting,
  property comparison, and custom predicates.
- Rule sets, per-rule conditions, dependent rules, cascade modes, and fail-fast.
- Lifecycle hooks (`PreValidate`, `OnFailure`) and a shared validation context.
- Frozen validator descriptors that power JSON Schema, OpenAPI, and client-rule export.
- Optional integrations: ASP.NET Core, MediatR, DataAnnotations, Blazor, GraphQL, and gRPC.
- Built-in message packs for 40 cultures through the sibling localization platform.
- AOT-compatible by construction: no runtime reflection on the validation path.

## What it does not do

- It does not rewrite C# expressions into JavaScript. Client rules are data; the server remains
  authoritative.
- It does not replace the host's model binding or built-in validation pipeline; it plugs into
  them.
- It does not provide a form builder or UI controls.
- It does not force a particular architecture. It is usable from a minimal API, an MVC controller,
  a MediatR handler, or a console application.

## Authoring styles

| Style | Best for | Entry point |
|---|---|---|
| Fluent | Dynamic rules, conditions, injected services, tests | `Validator<T>` + `ValidatorRuleBuilder<T>` |
| Attribute | Declarative models, source-generated validators | `[Validate]` + rule attributes |

Both feed the same engine and are pinned by executable conformance tests, so behaviour is
identical regardless of how a rule was declared.

## Project status

The current preview is `1.0.0-preview.3`, implemented on the release branch; it is not yet
published. The latest published preview is `1.0.0-preview.2`. The public surface can still
change before `1.0.0`.

See [Compatibility and versions](../03-reference/06-compatibility-and-versions.md) and the
[roadmap](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/ROADMAP.md).

## Where to go next

- [Installation](02-installation.md)
- [Quick start](03-quick-start.md)
- [Mental model](04-mental-model.md)
- [One-reference quickstart](05-quickstart-package.md)
