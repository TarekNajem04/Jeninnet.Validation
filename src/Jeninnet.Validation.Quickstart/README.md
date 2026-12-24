# Jeninnet.Validation.Quickstart

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

An opt-in one-reference quickstart for the documented ASP.NET Core validation scenario. It brings
the core engine, ASP.NET Core integration, localization packs and bridge, JSON Schema, OpenAPI, and
client-rule export together.

The focused packages remain the default for library authors and AOT/trim-sensitive applications.
Use the [package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md)
when you need a smaller dependency surface.

## Requirements

- .NET 10.0 or later.
- An ASP.NET Core host for the quickstart scenario.

## Installation

```bash
dotnet add package Jeninnet.Validation.Quickstart --version 1.0.0-preview.6
```

## Usage

```csharp
using Jeninnet.Validation;
using Jeninnet.Validation.Abstractions;
using Jeninnet.Validation.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<CreateOrderValidator>();
builder.Services.AddScoped<IValidator<CreateOrder>, CreateOrderValidator>();

var app = builder.Build();

app.MapPost("/orders", (CreateOrder request, IValidator<CreateOrder> validator) =>
{
    var result = validator.Validate(request);
    return result.IsValid ? Results.Ok() : Results.ValidationProblem(result.ToProblemErrors());
});
```

With attribute authoring, also add `Jeninnet.Validation.Analyzers`; the quickstart package does not
change the analyzer contract.

## Included dependencies

- `Jeninnet.Validation`
- `Jeninnet.Validation.AspNetCore`
- `Jeninnet.Validation.Localization`
- `Jeninnet.Validation.Localization.AspNetCore`
- `Jeninnet.Validation.JsonSchema`
- `Jeninnet.Validation.OpenApi`
- `Jeninnet.Validation.ClientRules`

For focused installs, see the [package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md).

## AOT position

**AOT-compatible marker assembly.** The package adds no reflection; the AOT/trim posture of the
host still follows the referenced focused packages. AOT/trim-sensitive applications should reference
only the focused packages they use.

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).
