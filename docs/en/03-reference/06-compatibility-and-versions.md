# Compatibility and Versions

## Runtime and toolchain

- **.NET 10.0 (LTS)** is the baseline. Every shipping library targets `net10.0`; the analyzer
  targets `netstandard2.0`.
- **.NET 11.0 (STS)** is additive. Every shipping library also ships `net11.0` assets; the
  DataAnnotations, Extensions.Validation, and OpenAPI packages additionally expose .NET 11-only
  APIs on those assets.
- C# 15, built with the .NET 11 SDK.
- The current preview is `1.0.0-preview.6`, published to NuGet on 2026-12-24. The latest
  published preview is `1.0.0-preview.6`.

## Compatibility matrix

| Surface | Supported |
|---|---|
| .NET | 10.0 (LTS) baseline; 11.0 (STS) additive for every shipping library; analyzer `netstandard2.0` |
| .NET 8.0 / 9.0 | **Not supported.** Both are out of support (.NET 8 in November 2026, .NET 9 in May 2026); the packages ship no assets for them. |
| C# | 15 |
| ASP.NET Core | 10.0 and 11.0 (the package selects the matching target) |
| Microsoft.Extensions.* | 10.0.x on net10; 11.0.x on net11 |
| MediatR | 15.x |
| `Jeninnet.Localization.*` | `1.0.0` (the sibling localization stable line); only required by the localization packages, not by core validation |
| Native AOT / trimming | `Jeninnet.Validation`, `Abstractions`, `Assertions`, `ClientRules`, `Diagnostics`, `Extensions.Validation`, `JsonSchema`, `Localization`, `Rules.Domain` |
| Host integration | `AspNetCore`, `Localization.AspNetCore`, `MediatR`, `OpenApi`, `DataAnnotations`, `Blazor` follow the host’s AOT posture; `DataAnnotations`, `Blazor`, and `Localization.AspNetCore` are not AOT targets |

The repository ships 28 packable packages. See the [package map](../appendix/02-package-map.md).

Async DataAnnotations (`Validator.ValidateObjectAsync`) is a `net11.0` capability. Async Options
(`IAsyncValidateOptions<T>` through `ValidateOnStart`) is available on both `net10.0` and `net11.0`;
the `net10.0` asset uses the 10.0.x options surface and does not reference an 11.x package.

## Target framework selection

- A `net10.0` application resolves the `lib/net10.0` asset.
- A `net11.0` application resolves the `lib/net11.0` asset where one exists, otherwise the
  `lib/net10.0` asset (which is binary-compatible with .NET 11).
- A `net8.0` or `net9.0` application cannot resolve these packages. No assets are shipped for those
  out-of-support frameworks; upgrade to .NET 10 first. The supported-target policy is documented in
  the compatibility reference.
- The OpenAPI adapters use `Microsoft.AspNetCore.OpenApi` 10.0.14 + `Microsoft.OpenApi` 2.x on
  net10, and 11.0.0 + 3.x on net11. Swashbuckle uses 10.3.1 / 11.0.1.

## Versioning

The product version is centralized in `Directory.Build.props`:

```xml
<Version>1.0.0-preview.6</Version>
<FileVersion>1.0.0.0</FileVersion>
<AssemblyVersion>1.0.0.0</AssemblyVersion>
<PackageVersion>$(Version)</PackageVersion>
```

Package projects do not declare their own version. Previews use `1.0.0-preview.N`, release
candidates use `1.0.0-rc.N`, and stable uses `1.0.0`; additional preview or RC releases can be cut
before stable. Additive changes use minor versions; breaking changes require a major version.

`AssemblyVersion` and `FileVersion` stay numeric because they cannot carry a prerelease label. The
NuGet package version is the prerelease value.

## Inheritance behavior

- `[Validate]` on a derived type includes the rules declared on its base classes; a base type
  annotated alone does not generate validators for its derived types.
- `[Validate]` also targets interfaces. Annotated interfaces contribute matching public property
  rules to annotated implementing classes.
- `SetInheritanceValidator` dispatches by exact runtime type by default and skips unregistered
  types. Opt in per map with `UseNearestBaseType()` for the closest registered base class, or with
  `ThrowOnUnregisteredType()` for a configuration error. This is an explicit map, not automatic
  discovery.

## Upgrading previews

1. Read the release notes for the target preview.
2. Update **all** Jeninnet.Validation packages together; mixed preview versions are unsupported.
3. Rebuild with warnings as errors; analyzer IDs and generator output can change between previews.
4. Run the full test suite, including generated/fluent conformance tests.
5. Re-run the AOT publish if you ship trimmed or Native AOT output.
6. Re-generate JSON Schema, OpenAPI, and client rules; the descriptor shape can change.

```xml
<PackageReference Include="Jeninnet.Validation" Version="1.0.0-preview.6" />
<PackageReference Include="Jeninnet.Validation.AspNetCore" Version="1.0.0-preview.6" />
<PackageReference Include="Jeninnet.Validation.Localization" Version="1.0.0-preview.6" />
```

## Public API baselines

Every packable project commits two files next to its `.csproj`:

| File | Contents |
|---|---|
| `PublicAPI.Shipped.txt` | The reviewed surface that has shipped. |
| `PublicAPI.Unshipped.txt` | Additive APIs staged for the next release. |

Projects whose surface differs by target framework add a per-TFM file such as
`PublicAPI.Unshipped.net11.0.txt` and include it conditionally in the project. The DataAnnotations
project uses this for its `net11.0` async attribute override.

`Microsoft.CodeAnalysis.PublicApiAnalyzers` compares the compiled public surface with those files.
The repository builds with warnings as errors, so an unrecorded API (`RS0016`) or a baseline entry
that no longer exists (`RS0017`) fails `dotnet build` and the `api-baselines` CI job.

- Adding an API is additive: add the code, run `pwsh scripts/api/sync-public-api.ps1`, review the
  `Unshipped` diff, and commit it with the change.
- At release, promote reviewed entries with `pwsh scripts/api/sync-public-api.ps1 -Promote`.
- The DocFX pages and the curated [API reference](08-api-reference.md) are generated from XML
  documentation; the baselines are the compatibility contract, not the documentation.
- `scripts/api/README.md` documents the detailed add/remove workflow, and
  `pwsh scripts/api/test-public-api-gate.ps1` proves the `RS0016`/`RS0017` behavior in a throwaway
  project.

## Binary API surface

The source baselines are complemented by a package-level check:
`pwsh scripts/api/compare-binary-api.ps1` compares the compiled public and protected surface of
the packed packages with the packages published for the baseline release tag, per package and
target framework. It fails on any removed member or changed signature, reports additions
separately, and writes its report and per-package surface dumps under
`artifacts/api-binary-diff/<version>/`. The baseline is always derived from the published packages
(or a local package folder), never hand-written, and is refreshed by moving the baseline tag to the
release that was just published. The release runner runs this as the `binary-api-diff` gate after
packing.

## Obsolete and breaking changes

- Public API changes are never silent.
- Before `1.0.0` no package has shipped, so there are no consumers to migrate: delete
  the member and its baseline entry outright instead of marking it `[Obsolete]`.
- A breaking change is allowed only in a major version. In a minor release, mark the member
  `[Obsolete("Use X instead.", error: false)]`, keep its behavior, add the replacement, and publish
  a migration note.
- Keep the obsolete member for at least one minor release. It remains in `Shipped` because consumers
  can still call it.
- In the next major, remove the member, delete its baseline entry, and update the changelog and
  migration guide. `[Obsolete(..., error: true)]` belongs to that major release branch, not to a
  minor.
- A signature change is a removal plus an addition: follow the same deprecation window and record
  the new signature in `Unshipped`.
- Never delete a baseline entry to hide an accidental change. If the change is not intended, revert
  the source instead.
- Preview packages may still change before `1.0.0`; the baseline gate ensures every preview change
  is reviewed, and the policy becomes strict from `1.0.0`.
- Integration packages are optional and versioned with the product.
- Analyzer diagnostics are part of the developer contract; IDs are stable within a major line,
  severities may change with a note.

## AOT and trimming

The AOT-compatible libraries (`Jeninnet.Validation`, `Abstractions`, `Assertions`, `ClientRules`,
`Diagnostics`, `Extensions.Validation`, `JsonSchema`, `Localization`, `OpenApi`, and `Rules.Domain`)
declare `IsAotCompatible` and build with zero trim/AOT analyzer warnings. Reflection-based assembly scanning is annotated; explicit registration is the AOT-safe
pattern. The NativeAOT smoke harness publishes and runs the engine, JSON Schema, client rules, and
the Microsoft OpenAPI applier with source-generated metadata.

The full 25-package matrix — AOT-compatible, trim-compatible only, reflection-dependent, and
build-time-only positions, with fallbacks — is maintained in
[AOT and trimming](../04-operations/02-aot-and-trimming.md#package-matrix).

## Related

- [Roadmap](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/ROADMAP.md)
- [Known limitations](07-known-limitations.md)
- [AOT and trimming](../04-operations/02-aot-and-trimming.md)
- [Production checklist](../04-operations/08-production-checklist.md)
