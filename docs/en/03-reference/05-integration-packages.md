# Integration Packages

| Package | Main API | Behavior | Lifetime |
|---|---|---|---|
| `Jeninnet.Validation.AspNetCore` | `AddValidationEndpoints`, `AddRequestValidation<T>`, `AddMvcValidation`, `AddValidationInterceptor<T>`, `ToProblemErrors`, `FileHeaderReaders`, `FormFileRuleBuilderExtensions`, `AddFileValidation` | Minimal API filter, MVC filter, validation interceptors (before/after), ProblemDetails, exception handler, `IFormFile` file rules and file-aware filter | Validators scoped/singleton; filter transient; interceptors scoped by default |
| `Jeninnet.Validation.Extensions.Validation` | `AddJeninnetValidation()` / `AddJeninnetValidation<TModel>()`, `AddValidatedOptions<T>()` | `Microsoft.Extensions.Validation` adapter (net10.0 + net11.0); `IValidatableTypeInfo`/`IValidatableParameterInfo` on .NET 11 and `IValidatableInfo` on .NET 10, plus `IValidateOptions<T>`/`IAsyncValidateOptions<T>` and `ValidateOnStart` integration on both targets | Resolver per model; options validator singleton; validators resolved from DI |
| `Jeninnet.Validation.MediatR` | `AddValidationPipeline`, `UseResultAdapter<TResponse>` | Aggregated request validation before handlers; throw/continue/result | Behavior transient; accessor scoped |
| `Jeninnet.Validation.MediatR.ErrorOr` | `UseErrorOrResultAdapter<T>` | Maps failed results to `ErrorOr<T>` with validation metadata | Stateless mapper |
| `Jeninnet.Validation.MediatR.FluentResults` | `UseFluentResultsAdapter<T>` | Maps failed results to `FluentResults.Result<T>` with metadata | Stateless mapper |
| `Jeninnet.Validation.MediatR.CSharpFunctionalExtensions` | `UseCSharpFunctionalExtensionsAdapter<T>` | Maps failed results to `CSharpFunctionalExtensions.Result<T>` | Stateless mapper |
| `Jeninnet.Validation.DataAnnotations` | `[JeninnetValidatable]`, `[JeninnetValidateProperty]`, `JeninnetDataAnnotationsAdapter` | Runs validators in DataAnnotations pipelines, with class-level and member-level attributes; ships net10.0 and net11.0 assets | Validator resolved per validation |
| `Jeninnet.Validation.Blazor` | `<JeninnetValidator TModel>`, `JeninnetStaticSsrValidation` | `EditContext` subscription, sync/async validation, `FieldIdentifier` mapping, and static SSR `data-val-*` rendering | Component per interactive form; helper per static SSR member |
| `Jeninnet.Validation.Observable` | `ObservableValidationAdapter<TModel>` | `INotifyDataErrorInfo` decorator for WPF/MAUI/Avalonia view models | Adapter per view model |
| `Jeninnet.Validation.GraphQL` | `AddJeninnetGraphQLValidation()` | HotChocolate field middleware that validates input objects and maps errors to GraphQL errors | Middleware per schema |
| `Jeninnet.Validation.Grpc` | `AddJeninnetGrpcValidation()`, `ValidationInterceptor` | gRPC unary/server-streaming interceptor with `InvalidArgument` and `BadRequest` details | Interceptor singleton |
| `Jeninnet.Validation.Guards` | `Guard.Against` | Argument guard clauses with caller-argument parameter names; independent of model validation | Stateless |
| `Jeninnet.Validation.JsonSchema` | `ValidationSchemaWriter` | Descriptor → draft 2020-12 schema | Stateless |
| `Jeninnet.Validation.OpenApi` | `AddSchemaConstraintsFromValidators` | Descriptor → OpenAPI schema transformer (`Microsoft.AspNetCore.OpenApi`) | Registry singleton |
| `Jeninnet.Validation.OpenApi.Swashbuckle` | `AddSchemaConstraintsFromValidators` | Descriptor → Swashbuckle `ISchemaFilter` | Registry per filter |
| `Jeninnet.Validation.OpenApi.NSwag` | `AddSchemaConstraintsFromValidators` | Descriptor → NJsonSchema `ISchemaProcessor` (NSwag) | Registry per processor |
| `Jeninnet.Validation.ClientRules` | `ClientRulesWriter` | Descriptor → JSON/TS/JS payload | Stateless |
| `Jeninnet.Validation.Diagnostics` | `AddValidationDiagnostics` | `ActivitySource`/`Meter` signals for validation duration and errors; ProblemDetails enrichment options live in AspNetCore | Singleton sink |
| `Jeninnet.Validation.Rules.Domain` | `Iban`, `VatNumber`, `PostalCode`, `NationalId`, `PasswordStrength`, `Uuid`, `Ulid`, `UniqueAsync` | Optional structural domain rules with server-side checksums and an opt-in async uniqueness helper | Stateless |
| `Jeninnet.Validation.Localization` | `AddDefaultMessagePacks`, `IValidationMessageCatalog` | Message packs for 63 cultures plus runtime overrides/additions | Singleton provider; mutable catalog |
| `Jeninnet.Validation.Localization.AspNetCore` | `AddJeninnetStringLocalizer`, `IValidationMessageResolver` | `IStringLocalizer` → packs → `ValidationError.Message`, with force/default/disable culture control | Resolver singleton; scoped UI-culture lookup |
| `Jeninnet.Validation.Assertions` | `ShouldHaveValidationErrors`, `TestValidate` | Test assertions | Test-time |

## Registration rules

- Register validators as `IValidator<T>` (scoped or singleton); they are thread-safe.
- Integration packages resolve validators from DI; missing validators bypass or throw depending on
  the adapter (ASP.NET Core/Blazor bypass, DataAnnotations throws when it cannot construct one).
- MediatR, ASP.NET Core, the Blazor async submit path, and the Observable adapter with
  `UseAsyncValidation` use the async path; DataAnnotations and the default Blazor/Observable paths
  are synchronous.
- MediatR result adapters are separate optional packages; the core MediatR package does not
  reference any result library. `MediatRValidationFailureStrategy.Result` requires a configured
  mapper.
- The ASP.NET Core localization bridge is a reader, not an `IInnerMessageProvider`; keep the
  exactly-one-provider rule when combining it with `AddDefaultMessagePacks`.
- Property-level `[JeninnetValidateProperty]` requires a validator that implements
  `IValidationOptionsValidator<T>` (all built-in and generated validators do).
- GraphQL rule sets require `IValidationOptionsValidator<T>`; gRPC rule sets use the same
  validator contract. Missing validators bypass validation in both adapters.
- `AddJeninnetValidation<TModel>()` is the AOT-safe registration; the non-generic overload scans
  existing `IValidator<T>` registrations, so call it after registering validators.
- `AddValidatedOptions<T>()` requires a registered `IValidator<T>` and validates options at startup.
  On `net10.0` the path is synchronous. On `net11.0` the registration also exposes the async
  validator, so async-only validators run through the async startup path; complete host startup
  before accessing those options synchronously.
- Models using `[JeninnetValidatable]` are skipped by the `Microsoft.Extensions.Validation` bridge
  to avoid double validation through the DataAnnotations bridge.
- Schema/OpenAPI/client packages never execute validation.

## OpenAPI adapters

All three adapters read the same `ValidationSchemaRegistry` built from `IValidationDescriptorProvider`
validators, so the constraints match the JSON Schema and client-rule emitters:

```csharp
// Microsoft.AspNetCore.OpenApi (ASP.NET Core 10/11+)
builder.Services.AddSchemaConstraintsFromValidators(new CreateOrderValidator());

// Swashbuckle
builder.Services.AddSwaggerGen(options =>
    options.AddSchemaConstraintsFromValidators(new CreateOrderValidator()));

// NSwag
builder.Services.AddOpenApiDocument(settings =>
    settings.AddSchemaConstraintsFromValidators(new CreateOrderValidator()));
```

The Swashbuckle and NSwag adapters preserve an existing schema type (for example `integer`) and
only add constraints the validator declares. Nested models are covered when the nested type has its
own validator; rules that cannot be represented in OpenAPI (conditional, async, custom predicates)
remain server-side only. `[JsonPropertyName]` and the application's JSON naming policy are honored.

### Adapter conformance snapshots

The adapter test project generates normalized snapshots for Microsoft OpenAPI, Swashbuckle, NSwag,
and the JSON Schema writer. The snapshots are committed under
`tests/Jeninnet.Validation.OpenApi.Adapters.Tests/Snapshots/`; `approved.json` contains their SHA-256
hashes. A changed snapshot fails the test until the diff is reviewed and the approval is regenerated
with `UPDATE_OPENAPI_SNAPSHOTS=1`.

Known differences are intentional and normalized before comparison:

| Difference | Decision | Rationale |
|---|---|---|
| Numeric type spelling (`integer` vs `number`) and formats (`int32`, `double`) | Normalized to `number`; numeric formats are not constraints | Swashbuckle/NSwag preserve the host schema type; JSON Schema and the Microsoft applier use the mapped numeric type |
| Nested objects and collections | Compared by logical CLR type and nested constraints | Microsoft OpenAPI inlines composed descriptors; Swashbuckle/NSwag use `$ref`; JSON Schema uses `$defs`/`$ref` |
| JSON member names | Compared by CLR member name; full snapshots record `jsonName` | OpenAPI adapters honor serializer naming; the JSON Schema writer has no serializer context |
| Conditional, custom, and async rules | OpenAPI adapters emit no structural constraint; JSON Schema may emit advisory `x-validation-rules` | Conditions/custom code are server-authoritative and cannot be inferred into a schema |
| Exclusive bounds | Normalized to the numeric exclusive value | Microsoft.OpenApi/Swashbuckle use exclusive strings; NJsonSchema uses a value plus `IsExclusiveMinimum`/`IsExclusiveMaximum` flags |
| `Enum` type | Compared through `x-enum-type` | The CLR enum name is metadata; the value list comes from the generated model schema |

## Using Validation with Jeninnet.CQRS

`Jeninnet.CQRS` is a sibling Jeninnet package that depends on Validation; the dependency direction
is CQRS → Validation, never the reverse. Register `AddCqrsValidationBehavior()` in the CQRS host and
use `AddRequestValidation<T>()` on minimal-API endpoints when the endpoint adapter is needed.

The full runnable example lives in the CQRS repository so Validation does not take a CQRS package
dependency:

- [Validation × CQRS showcase](https://github.com/TarekNajem04/Jeninnet.CQRS/tree/main/samples/Jeninnet.CQRS.Sample.ValidationShowcase)
- [CQRS validation guide](https://github.com/TarekNajem04/Jeninnet.CQRS/blob/main/docs/guides/validation.md)
- [Cross-product samples decision](https://github.com/TarekNajem04/Jeninnet.CQRS/blob/main/docs/adr/ADR-0012-shared-jeninnet-samples.md)

## Related

- [ASP.NET Core](../02-guides/08-aspnet-core.md)
- [MediatR](../02-guides/09-mediatr.md)
- [DataAnnotations](../02-guides/10-dataannotations.md)
- [Blazor](../02-guides/11-blazor.md)
- [INotifyDataErrorInfo](../02-guides/21-inotify-data-error-info.md)
- [HotChocolate GraphQL](../02-guides/22-graphql.md)
- [gRPC](../02-guides/23-grpc.md)
- [Localization](../02-guides/13-localization.md)
