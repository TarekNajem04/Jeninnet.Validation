# One-reference quickstart

`Jeninnet.Validation.Quickstart` is an opt-in meta-package for the documented ASP.NET Core
scenario. It brings the core engine, ASP.NET Core integration, localization packs and bridge, JSON
Schema, OpenAPI, and client-rule export together so the first validator does not require a package
selection pass.

## Install

```bash
dotnet add package Jeninnet.Validation.Quickstart --version 1.0.0-preview.3
```

The focused packages remain available and remain the right choice for library authors and
AOT/trim-sensitive applications. See the [package map](../appendix/02-package-map.md) when you want
to reference only the surfaces you use.

## Register and validate

```csharp
using Jeninnet.Validation;
using Jeninnet.Validation.Abstractions;
using Jeninnet.Validation.AspNetCore;
using Jeninnet.Validation.Fluent;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<CreateOrderValidator>();
builder.Services.AddScoped<IValidator<CreateOrder>, CreateOrderValidator>();

var app = builder.Build();

app.MapPost("/orders", (CreateOrder request, IValidator<CreateOrder> validator) =>
{
    var result = validator.Validate(request);

    return result.IsValid
        ? Results.Ok()
        : Results.ValidationProblem(result.ToProblemErrors());
});

app.Run();

public sealed class CreateOrder
{
    public string? CustomerName { get; set; }
}

public sealed class CreateOrderValidator : Validator<CreateOrder>
{
    protected override void Configure(ValidatorRuleBuilder<CreateOrder> builder) =>
        builder.RuleFor(static order => order.CustomerName, nameof(CreateOrder.CustomerName))
               .NotEmpty();
}
```

One package reference is enough for this fluent-validator scenario. If you use attribute
authoring, also add `Jeninnet.Validation.Analyzers` so the source generator runs.

## Package surface

The meta-package references:

- `Jeninnet.Validation` — engine and fluent API;
- `Jeninnet.Validation.AspNetCore` — minimal API, MVC, ProblemDetails, and host integration;
- `Jeninnet.Validation.Localization` — built-in message packs;
- `Jeninnet.Validation.Localization.AspNetCore` — `IStringLocalizer` and culture bridge;
- `Jeninnet.Validation.JsonSchema` — JSON Schema generation;
- `Jeninnet.Validation.OpenApi` — OpenAPI constraints;
- `Jeninnet.Validation.ClientRules` — client-rule export.

## Target frameworks

The meta-package ships `net10.0` and `net11.0` assets. A `net10.0` application resolves the
`lib/net10.0` asset; a `net11.0` application resolves the `lib/net11.0` asset, whose dependency
graph carries the .NET 11 versions of OpenAPI and `Microsoft.Extensions.*`.

The quickstart marker adds no reflection. AOT/trim-sensitive applications should reference only the
focused packages they need; the [AOT and trimming](../04-operations/02-aot-and-trimming.md) page
records each package position.
