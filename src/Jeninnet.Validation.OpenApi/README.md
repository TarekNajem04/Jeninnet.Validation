# Jeninnet.Validation.OpenApi

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

Applies `Jeninnet.Validation` descriptor constraints to ASP.NET Core OpenAPI
schemas.

## Requirements

- .NET 10.0 or later (the package ships `lib/net10.0` and `lib/net11.0` assets).
- C# 15 when consuming the source contracts.
- On net10 the adapter uses `Microsoft.AspNetCore.OpenApi` 10.0.14 and `Microsoft.OpenApi` 2.x;
  on net11 it uses 11.0.0 and `Microsoft.OpenApi` 3.x.

## Installation

```bash
dotnet add package Jeninnet.Validation.OpenApi --version 1.0.0-preview.6
```

## Usage

```csharp
builder.Services.AddSchemaConstraintsFromValidators(new UserValidator());
builder.Services.AddOpenApi(options => options.AddSchemaConstraintsFromValidators());
```

`AddSchemaConstraintsFromValidators(IServiceCollection, params IValidationDescriptorProvider[])`
registers the descriptor registry and the schema transformer for the default
`v1` document. Use the `OpenApiOptions` overload to attach it to a custom
document.

## Mapping

The transformer applies the same mapping as `Jeninnet.Validation.JsonSchema`:
required members, string length/pattern/format, numeric bounds, array sizes,
`enum`, `multipleOf`, and nested collection item constraints. Nested objects
are composed from their child descriptors when those validators are registered
in the same `ValidationSchemaRegistry`. `Enum` rules add an `x-enum-type`
extension.

Member names are resolved through the containing model's `JsonTypeInfo` from the active
`JsonSerializerOptions`, including `camelCase`, `snake_case`, `kebab-case`, `PascalCase`,
and `[JsonPropertyName]`. The transformer resolves the containing model from
`JsonPropertyInfo.DeclaringType`, so per-member constraints are projected for the context
ASP.NET Core actually supplies (the property type's `JsonTypeInfo` plus the model's
`JsonPropertyInfo`). The mapping is cached per type metadata. Rules without
a direct OpenAPI equivalent remain available through the descriptor and are not
silently dropped from validation.

The adapter is covered by normalized conformance snapshots shared with
Swashbuckle, NSwag, and the JSON Schema writer. The difference table and approval
workflow are documented in
[Integration Packages](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/03-reference/05-integration-packages.md#adapter-conformance-snapshots).

## AOT position

**AOT-compatible.** See the [25-package AOT matrix](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/04-operations/02-aot-and-trimming.md#package-matrix).

## Related packages

- [Jeninnet.Validation](https://www.nuget.org/packages/Jeninnet.Validation) — core engine and fluent API.
- [Package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md) — every package and its role.

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).
