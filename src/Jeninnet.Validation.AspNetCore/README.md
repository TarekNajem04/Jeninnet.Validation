# Jeninnet.Validation.AspNetCore

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

ASP.NET Core integration for `Jeninnet.Validation`:

- **Minimal APIs:** `.AddRequestValidation<T>()` body filter,
  `.AddRequestValidation()` for body/query/route/header parameters, and
  `ValidationResult.ToProblemErrors()`.
- **MVC / Razor Pages:** `AddMvcValidation()` auto-validation filter with
  `[SkipJeninnetValidation]` and `[JeninnetValidationRuleSets(...)]`.
- **Interceptors:** `AddValidationInterceptor<T>()` observes or replaces validation in both
  pipelines (`BeforeValidationAsync`/`AfterValidationAsync`).
- **ProblemDetails:** `ValidationException` → 400 handler and privacy-preserving
  error-code/severity options. Model-level errors use the `$` key; the shared
  `ValidationErrorProjection` keeps field, code, and severity aligned with gRPC details.

## Requirements

- .NET 10.0 or later.
- C# 15 when consuming the source contracts.

## Installation

```bash
dotnet add package Jeninnet.Validation.AspNetCore --version 1.0.0-preview.6
```

## Minimal API

```csharp
builder.Services.AddValidationEndpoints();

app.MapPost("/users", (CreateUserRequest request) => ...)
   .AddRequestValidation<CreateUserRequest>();
```

The non-generic `.AddRequestValidation()` inspects the handler parameters and validates body,
query, route, and header arguments that have registered validators. Error keys are prefixed with
`query.`, `route.`, or `header.`; body errors keep their member names. Use
`[SkipJeninnetValidation]`/`[DisableValidation]` on an endpoint or parameter and
`[JeninnetValidationRuleSets]` to select rule sets.

## Validation interceptors

`IValidationInterceptor` hooks into request validation for both minimal APIs and MVC:

```csharp
builder.Services.AddValidationInterceptor<AuditValidationInterceptor>();

public sealed class AuditValidationInterceptor : IValidationInterceptor
{
    public ValueTask<ValidationResult?> BeforeValidationAsync(
        ValidationInterceptorContext context,
        CancellationToken cancellationToken = default)
        => ValueTask.FromResult<ValidationResult?>(null);

    public ValueTask<ValidationResult> AfterValidationAsync(
        ValidationInterceptorContext context,
        ValidationResult result,
        CancellationToken cancellationToken = default)
        => ValueTask.FromResult(result);
}
```

Interceptors run in registration order. A non-null `BeforeValidationAsync` result skips the
validator, still runs every `AfterValidationAsync`, and becomes the response (400 when invalid,
the handler/action when valid). `AfterValidationAsync` may return a replacement result. The default
registration lifetime is scoped; pass `ServiceLifetime` to override. With no interceptor registered
the filters take their original path. Interceptor exceptions become `ValidationException` with the
interceptor name; `OperationCanceledException` is rethrown.

## MVC

```csharp
builder.Services.AddMvcValidation();

[SkipJeninnetValidation]
public IActionResult Health() => Ok();
```

The package is an integration shell; `Jeninnet.Validation` and
`Jeninnet.Validation.Abstractions` remain free of ASP.NET Core references.

## File uploads

`IFormFile` uses the same rule surface as BCL file inputs:

```csharp
public sealed class UploadRequest
{
    [FileSize(Min = 1, Max = 5_000_000)]
    [ContentType("image/png", "image/jpeg")]
    [FileSignature(FileFormat.Png, FileFormat.Jpeg)]
    [ImageDimensions(MinWidth = 64, MaxWidth = 4096, MinHeight = 64, MaxHeight = 4096)]
    public IFormFile? Image { get; set; }
}
```

The package provides `FormFileRuleBuilderExtensions` for fluent `IFormFile` rules and
`FileHeaderReaders.ReadFormFileAsync`, which opens the form stream, reads at most 64 KiB, and honors
cancellation. The core package keeps the BCL rules and stays web-free. Declared content type is not
proof of payload; combine it with signature/dimension checks. File rules are server-only in client
rules; see the core rule reference for the full trust model.

`AddRequestValidation()` also validates direct `IFormFile`/`IFormFileCollection` parameters when a
matching `IValidator<IFormFile>`/`IValidator<IFormFileCollection>` is registered. Framework
parameters (`HttpContext`, `ClaimsPrincipal`, `CancellationToken`, `Stream`, `[FromServices]`, etc.)
are skipped. Opt out with:

```csharp
builder.Services.AddFileValidation(options => options.ValidateFormFiles = false);
```

MVC uses `MvcValidationOptions.FileOptions` for the same behavior. The filter never reads the raw
request body; header rules use the form file stream from the binder.

## AOT position

**Reflection-dependent.** See the [25-package AOT matrix](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/04-operations/02-aot-and-trimming.md#package-matrix).

## Related packages

- [Jeninnet.Validation](https://www.nuget.org/packages/Jeninnet.Validation) — core engine and fluent API.
- [Package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md) — every package and its role.

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).
