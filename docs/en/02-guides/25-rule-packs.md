# Reusable rule packs

A rule pack is a packable class library that carries validators, custom rules, message keys, and
culture resources for reuse across applications. Use the `jeninnet-rulepack` template when a rule
set needs its own versioned package boundary.

> **Scope.** The template is a repository-local `dotnet new` template. It does not publish a
> package, create a feed, or change the product version by itself.

## When to create a pack

Create a pack when the same rules apply to more than one host and the rules need to ship with their
own message keys, tests, and API baseline. Keep application-specific rules in the application.

## Generate a pack

Install the template from a repository checkout and create a pack:

```bash
dotnet new install ./templates/jeninnet-rulepack
dotnet new jeninnet-rulepack -n MyCompany.Validation -o src/MyCompany.Validation \
  --productVersion 1.0.0-preview.4 \
  --repositoryUrl https://github.com/your-org/your-repository
```

`--productVersion` sets the referenced `Jeninnet.Validation` package version and must match the
version used when the pack is packed. The generated pack never declares its own `<Version>`;
pass `-p:Version=<version> -p:PackageVersion=<version>` when packing.

The generated output contains:

- `src/MyCompany.Validation/` — the packable class library, sample model, generated validator,
  fluent parity validator, custom attribute/factory, namespaced message keys, and culture files;
- `tests/MyCompany.Validation.Tests/` — generated/fluent parity and resource parity tests;
- `samples/MyCompany.Validation.Consumer/` — a separate console application that consumes the
  pack through `AddValidation()` with no manual validator registration.

## What the template establishes

### Compile-time validators

Mark models with `[Validate("MyCompany.Validation.Validators")]`. The analyzer emits the validator
and the generated registration into the pack at build time. There is no runtime assembly scanning
or reflection-based discovery.

Custom attributes can supply user-defined rules through `IValidationAttributeRuleFactory` and
`ValidationAttributeRuleContext`. The factory returns a `UserDefinedRuleDefinition`; the generated
validator carries the rule, message key, severity, and metadata into the catalog.

### Message keys

Pack-owned keys are dot-delimited and namespaced with the pack prefix, for example
`MyCompany.Validation.ReferencePrefix`. The key is exposed through a generated/public constant and
must exist in each embedded culture resource. The template tests enforce that parity.

### Public API baselines

`PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` are committed in the pack and enforced by
`Microsoft.CodeAnalysis.PublicApiAnalyzers`. The initial unshipped baseline includes the sample
public model, validator, attribute, factory, message-key constant, and generated validator surface.
When the pack's public surface changes, update the baseline in the same change.

The generated pack suppresses `RS0026` only because the validator generator intentionally emits
`ValidateAsync`/`ValidateAndThrowAsync` overloads with optional cancellation tokens. That
suppression is documented in the generated project so the exception remains reviewable.

### AOT posture

The pack sets `IsAotCompatible`. Generated registration uses a module initializer and the generated
validator catalog; no reflection path is introduced. Keep user-defined rules in compile-time
factories so the pack remains trim-safe.

### Version alignment

The generated root contains its own `Directory.Build.props`, `Directory.Build.targets`,
`Directory.Packages.props`, and `.editorconfig` so the output is self-contained and does not inherit
the repository's target wiring. The product version is a template parameter, not a hardcoded
`<Version>` in the pack project.

## Build and verify

```bash
dotnet restore src/MyCompany.Validation/MyCompany.Validation.csproj
dotnet build src/MyCompany.Validation/MyCompany.Validation.csproj -c Release --no-restore
dotnet test tests/MyCompany.Validation.Tests/MyCompany.Validation.Tests.csproj -c Release
dotnet pack src/MyCompany.Validation/MyCompany.Validation.csproj -c Release --no-build --no-restore -o ../../artifacts/packages
dotnet run --project samples/MyCompany.Validation.Consumer/MyCompany.Validation.Consumer.csproj -c Release
```

The repository release gate runs the same checks from `scripts/templates/verify-rulepack-template.ps1`
against freshly generated output in an isolated template hive. Raw generated projects stay under
`artifacts/` and are not added to the solution.

## Consume a pack

A consumer installs the generated package (or references the pack project), touches a pack type
before `AddValidation()`, then resolves the validator from the provider:

```csharp
_ = typeof(ReferenceRequest);

using var provider = new ServiceCollection().AddValidation().BuildServiceProvider();
var validator = provider.GetRequiredService<IValidator<ReferenceRequest>>();
```

Touching a pack type ensures the generated module initializer has run. No validator is registered
manually.

## Related

- [Template list](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/templates/README.md)
- [Custom rules](07-custom-rules.md)
- [Dependency injection and lifetimes](17-dependency-injection.md)
- [AOT and trimming](../04-operations/02-aot-and-trimming.md)
