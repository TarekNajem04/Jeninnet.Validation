# Jeninnet Validation Rule Pack

This template creates a reusable validation rule pack for `Jeninnet.Validation`.

## Generate

```bash
dotnet new install ./templates/jeninnet-rulepack
dotnet new jeninnet-rulepack -n MyCompany.Validation -o src/MyCompany.Validation
```

The generated folder contains:

- `src/` — a packable class library with generator wiring, namespaced message keys, culture
  resources, package metadata, and public API baselines;
- `tests/` — generated/fluent parity tests and message-key/resource parity tests;
- `samples/` — a separate console consumer that resolves the generated validator through
  `AddValidation()` without manual registration.

The template targets .NET 10 and references `Jeninnet.Validation` `1.0.0-preview.3`. It is a
repository-local template, not a shipped NuGet package.

## Build and verify

```bash
dotnet restore src/MyCompany.Validation/MyCompany.Validation.csproj
dotnet build src/MyCompany.Validation/MyCompany.Validation.csproj -c Release --no-restore
dotnet test tests/MyCompany.Validation.Tests/MyCompany.Validation.Tests.csproj -c Release
dotnet pack src/MyCompany.Validation/MyCompany.Validation.csproj -c Release --no-build --no-restore -o ../../artifacts/packages
dotnet run --project samples/MyCompany.Validation.Consumer/MyCompany.Validation.Consumer.csproj -c Release
```

Pass `-p:Version=<product-version> -p:PackageVersion=<product-version>` when the pack must align
with a central product version. The generated project never declares its own `<Version>`.

## Rule-pack contract

- `[Validate]` models emit generated validators through the repository source generator.
- Consumer registration uses `AddValidation()`; no assembly scanning or explicit validator
  registration is required.
- Pack-owned keys are dot-delimited and namespaced, for example `MyCompany.Validation.ReferencePrefix`.
- `Resources/en.json` and `Resources/ar.json` are embedded and checked against the key constants.
- `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` are committed and enforced by
  `Microsoft.CodeAnalysis.PublicApiAnalyzers`.
- The pack is `IsAotCompatible` and uses only compile-time generator wiring.
- `RS0026` is suppressed only because generated validator overloads intentionally use optional
  cancellation tokens; the generated project records that justification.

## Uninstall

```bash
dotnet new uninstall Jeninnet.Validation.RulePackTemplate
```
