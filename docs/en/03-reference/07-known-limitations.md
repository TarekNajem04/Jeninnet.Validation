# Known Limitations

These are deliberate boundaries or tracked follow-ups, not surprises.

## Minimal API binding

- `.AddRequestValidation<T>()` validates the first body argument of type `T` for backward
  compatibility. `.AddRequestValidation()` validates every handler parameter with a registered
  validator and prefixes errors with `query.`, `route.`, or `header.` when the binding attribute is
  present.
- Complex `[FromQuery]` models must be bindable by ASP.NET Core (`[AsParameters]` or a parseable
  type); the filter validates the bound object, not the raw query string.
- `IFormFile`, streams, and special framework parameters are ignored by the filter.
- The non-generic filter reads handler parameter metadata and uses cached compiled delegates. Use the
  typed overload when an explicit, trim/AOT-friendly endpoint filter is preferred.
- `[SkipValidation]` on a generated model or member opts out of generated rules; on a minimal API
  handler parameter or an MVC action parameter it skips request validation for that parameter.
  The attribute is also supported on DataAnnotations bridge types and properties.

## Async vs sync adapters

- DataAnnotations is synchronous on `net10.0`; async-only validators throw
  `AsyncValidatorInvokedSynchronouslyException` there. On `net11.0`, the DataAnnotations attributes
  derive from `AsyncValidationAttribute` and run through `Validator.ValidateObjectAsync` /
  `TryValidateObjectAsync`; the synchronous path still throws for async-only validators.
- Blazor validates synchronously by default; enable `UseAsyncValidation` and call
  `JeninnetValidator.ValidateAsync()` from `EditForm.OnSubmit` for async rules.
- Use ASP.NET Core, Minimal API, or MediatR for server-side async rules.
- Sync `Validate` never silently skips async rules.
- `PreValidateAsync` is stricter: synchronous `Validate` throws `InvalidOperationException` because
  the guard cannot run.
- Async Options validation runs on `net10.0` and `net11.0` through
  `IAsyncStartupValidator.ValidateAsync(token)`. This is the only path that awaits async validators
  and the only one that observes cancellation.
- `IOptions<T>.Value`, `IOptionsSnapshot<T>.Value`, and `IOptionsMonitor<T>.CurrentValue` / `Get(name)`
  use synchronous validation. An async-only validator returns `Skip` on both target frameworks, so an
  invalid async-only value is accepted on these paths and the async rules do not run. Synchronous
  validators still run on reload and throw `OptionsValidationException` when the value is invalid.
- Named options use the same per-name synchronous path. A successful `IOptionsMonitor<T>` reload is
  not evidence that async rules passed; call the startup validator or the domain validator's
  `ValidateAsync` when async rules must gate a reload.

## Execution and filtering

- `IncludeProperties` / `ExcludeProperties` work on both fluent member groups and generated rules;
  generated rules expose their member name through `IValidationMemberRule`.
- Property targeting matches ordinal member names; unknown names are a no-op. Nested sub-paths
  target individual leaves (`Address.City`, `Lines[*].Name`); with `OverrideIndexer`, filter on
  the displayed path (`Lines[id-2].Quantity`), and excluding a leaf leaves the containing
  collection or object rule active.
- Nested validation holds one collector while the outer call holds another; the inner call allocates
  one collector for the nesting duration. Bounded by nesting depth; a stack-based pool is future
  work.
- Lifecycle hooks receive `RuleSets` and `FailFast` through `ValidationContext<T>`. Use the
  hook-context overloads for an explicit `RootData`/`ServiceProvider` contract; service resolution
  returns `null` when the caller supplies no provider.
- Per-rule decision traces (`ValidationDiagnosticsOptions.EnableRuleTrace`) are opt-in and only
  enabled when an activity is recorded. They report one event per configured rule with kind,
  member path, decision, and a coarse duration bucket. They never carry property values, messages,
  parameters, or custom state. Predicate bodies and condition inputs remain opaque, nested child
  validators emit events on their own nested activity, and a manually constructed
  `ValidationContext<T>` without engine-provided `RootContextData` is not traced.

## Emptiness and equality semantics

- `NotEmpty` does not treat `0`, `false`, or `default(DateTime)` as empty. It treats `null`,
  whitespace-only strings, empty collections, and `Guid.Empty` as empty. Use `NotDefault()` to
  reject value-type defaults.
- `Equal` and `NotEqual` use `EqualityComparer<T>.Default` unless the fluent overload receives an
  explicit `IEqualityComparer<T>` (for example `StringComparer.OrdinalIgnoreCase`). The attribute
  path always uses the default comparer.
- `EmailAddress`, `Phone`, and `Url` default to the historical grammars. Opt-in policies are
  shape checks, not deliverability or carrier checks. Non-default policies are `serverOnly` in
  ClientRules; JSON Schema maps URL policies to `uri`/`uri-reference` and keeps phone advisory.
- `EmailMode.Rfc5322` uses `System.Net.Mail.MailAddress` and rejects display names; it is a pragmatic
  parser, not a full RFC 5322 validator. `EmailMode.Html5` allows a single-label domain.
- `ScalePrecision` counts decimal digits from the invariant string representation. Set
  `ignoreTrailingZeros` (fluent or `IgnoreTrailingZeros = true` on the attribute) to trim trailing
  fractional zeros before counting.
- `IPAddress` accepts IPv4 and IPv6; JSON Schema represents this as `anyOf` with the `ipv4` and
  `ipv6` formats. OpenAPI receives the same `anyOf` shape.

## Domain rules and localization packs

- `Jeninnet.Validation.Rules.Domain` validates structure only. IBAN mod 97, BSN/btw-id elfproef,
  VAT check digits, and Egyptian national-ID date/governorate checks prove shape, not existence.
- Supported countries are explicit: `VatNumber` (`NL`, `DE`, `FR`, `GB`, `BE`), `PostalCode`
  (`NL`, `US`, `DE`, `FR`, `GB`, `BE`, `EG`), `NationalId` (`NL`, `EG`, `US`), and IBAN registry
  countries. Anything else throws `NotSupportedException` when the rule is constructed.
- `PasswordStrength` is a policy check, not a breach-list service. The built-in common-password list
  is deliberately small; use a custom `PasswordPolicy` or a custom rule for a production breach
  corpus. Null and empty passwords are skipped, so pair the rule with `NotEmpty()`.
- Domain rules are `serverOnly` in ClientRules because the checksum implementations are not
  duplicated in the browser runtime. JSON Schema/OpenAPI still expose patterns, formats, and
  `minLength`.
- The built-in `nl` pack is new; like the other non-English/Arabic packs, native-speaker review is
  welcome before the stable release.

## Rule sets and failure policy

- `RuleSets = null` and an empty collection mean **all rules**, including named sets. Use
  `["default"]` to run only ungrouped rules.
- The fluent per-rule `.RuleSet(...)` call is terminal; apply message, condition, and other rule
  modifiers before it. Nested rule sets inside another rule-set callback are not independently
  selectable at the outer call.
- `IncludeAllRuleSets` bypasses include selection but does not bypass `ExcludeRuleSets`.
- `ThrowOnFailures` is delivered after failure hooks run and is independent of `FailFast`;
  `FailFast` controls collection, while `ThrowOnFailures` controls the final delivery.
- Rule-set groups are flattened in descriptors; the original grouped rules appear with a
  `RuleSets` parameter instead of a synthetic `RuleSet` pseudo-rule.

## Inheritance and runtime dispatch

- `SetInheritanceValidator` resolves only the exact runtime type by default. Unregistered types are
  skipped unless the map opts into `UseNearestBaseType()` or `ThrowOnUnregisteredType()`.
  `NearestBaseType` provides partial validation with the closest registered base class and does not
  consult interfaces.
- The generator walks base classes for a `[Validate]` type and merges rules from explicitly
  annotated interfaces. It does not generate validators for derived types that omit `[Validate]`.
- Explicit interface implementations are not matched to interface members by the generator; declare
  the interface member publicly or repeat the rule on the class property.
- Async-only entries in an inheritance map throw `InvalidOperationException` on the synchronous
  path. Use `ValidateAsync`.

## Model shapes and date/time values

- Parsed date/time literals use `CultureInfo.InvariantCulture`; invalid literals fail the build with
  `VAL0021`.
- `[FutureDate]`/`[PastDate]` compare against UTC from `TimeProvider` (`ValidationCallOptions.ServiceProvider`,
  then `TimeProvider.System`). The library never converts values to the server's local time zone;
  normalize input at the boundary when the source is local.
- A null date/time value passes relative-date rules; combine with `[NotNull]` when it is required.
- `MinimumAge`/`MaximumAge` measure completed calendar years against the current UTC date from
  `TimeProvider`, or a fixed `asOf` date on the fluent API. `DateOnly` is used as-is; `DateTime`
  converts `Local` values to UTC and treats `Unspecified` as a calendar date; `DateTimeOffset` uses
  its UTC date. A February 29 birthday is observed on March 1 in non-leap years, and a future birth
  date fails both rules.
- Dynamic age rules are server-only (`reason: "timeDependent"`); a fixed `asOf` rule is
  client-capable. The browser evaluates the same calendar formula from the value's UTC date, so
  `DateOnly` is the exact-parity representation.
- The `MinimumAge` and `MaximumAge` message templates — like the other message keys added in
  `1.0.0-preview.5` — are still English in 61 of the 62 non-English culture packs; only `ar`
  carries them. Provide a custom `message` or a catalog override when localized text is required
  now; see [Localization packs](#localization-packs).

## File uploads

- File rules are validation helpers, not malware scanning, quarantine, storage, or a streaming
  upload implementation. Rejecting a header is not a substitute for an antivirus boundary.
- `ContentType` trusts the declared media type. It catches mismatches and missing declarations but
  never proves the payload; combine it with `FileSignature`/`ImageDimensions`.
- Header inspection is bounded to 64 KiB. A JPEG whose SOF marker falls after that window, or a
  truncated header, fails validation. A seekable stream is restored; a non-seekable stream may be
  left after the inspected header, so validate before forwarding it.
- Header rules allocate one bounded buffer per validation. The 0 B/op claim applies to `FileSize` and
  `ContentType`, not to signature/dimension inspection.
- `IFormFile` rules and the form-file reader live in `Jeninnet.Validation.AspNetCore`; the core
  package stays free of web references. The endpoint filter validates direct `IFormFile` and
  `IFormFileCollection` parameters when a matching `IValidator<T>` is registered; otherwise it skips
  them. Use `AddFileValidation(options => options.ValidateFormFiles = false)` (or
  `MvcValidationOptions.FileOptions`) for an explicit opt-out.
- `Stream`, `PipeReader`, `HttpContext`, `ClaimsPrincipal`, `CancellationToken`, and
  `[FromServices]` parameters are treated as framework parameters, not models. Validate a model with
  `IFormFile`/`byte[]` properties for file rules. Header rules open the form stream with the bounded
  reader; running several header attributes on one file may read that bounded window more than once.
  The filter never reads the raw request body itself.
- File rules are `serverOnly: true` with `reason: "fileContent"`; JSON Schema keeps them as
  `x-validation-rules` advisories and never claims binary content keywords.

## Business formats

- ISO country, language, and currency tables are generated from the .NET culture data by
  `scripts/formats/generate-format-data.ps1` and committed. They include the regions/cultures known
  to that runtime; uncommon codes or later ISO changes require regenerating the table and reviewing
  the diff. No network lookup is performed.
- `CountryCode` accepts alpha-2/alpha-3 by default; `RegionInfoCheck` is an optional additional
  check. `LanguageCode` accepts two/three-letter codes; no culture fallback is applied unless the
  caller supplies one through a custom rule.
- `Json`/`Xml` check parseability only, not a caller-supplied schema or XML security policy. XML
  prohibits DTDs and external resolvers; both reject trailing content and enforce `MaxBytes`.
- `Ean13`/`UpcA` validate the GS1 check digit; they do not query a product registry.
- `HexColor` accepts `#RGB`, `#RRGGBB`, and `#RRGGBBAA`; alpha/short forms can be disabled.
- All business-format rules are `serverOnly: true` with `reason: "formatRule"`. JSON Schema maps
  `Slug`, `Hostname`, and `SemVer` only; table/parser/checksum/color checks remain advisory.

## External checks

- `UniqueAsync` invokes a caller-supplied delegate; the package contains no repository, EF Core
  dependency, connection management, retry, or background revalidation.
- The delegate returns `true` when the value already exists. Cancellation and infrastructure
  exceptions propagate; a database outage is never reported as "valid".
- Caching is per validation walk (`RootData`), keyed by the delegate instance. It is not global or
  cross-request; another request or a concurrent write can observe a different state.
- A unique index or database constraint remains the authority. Validation is advisory and must not be
  the only uniqueness guarantee.
- Update scenarios can skip unchanged values through `originalValueSelector`; there is no automatic
  change tracking.
- The rule is async-only, fluent-only (delegates cannot be attribute arguments), and server-only in
  client rules with `reason: "externalCheck"`.

- `[Validate]` supports classes, `struct`, and `record struct` models. Validation attributes target
  properties, so fields cannot carry them; static properties are rejected with `VAL0022` rather than
  silently skipped.
- Models must declare a namespace. A global-namespace model is rejected with `VAL0022`; the
  generator does not emit a partial validator.
- Open generic model declarations are rejected with `VAL0022`; use a non-generic model or a fluent
  validator. This avoids ambiguous generated type names and DI registrations.
- A derived type without `[Validate]` has no generated validator even when its base type is
  annotated. Annotate the derived type explicitly or use a fluent validator.
- `SetInheritanceValidator` resolves the exact runtime type by default; an unregistered runtime type
  is skipped. `UseNearestBaseType()` selects the closest registered base class, and
  `ThrowOnUnregisteredType()` turns an unresolved type into `UnregisteredRuntimeTypeException`.
  Neither option consults interfaces; register every accepted concrete type explicitly.
- `[After]` / `[Before]` parse against the property type (`DateTime`, `DateTimeOffset`, `DateOnly`,
  or `TimeOnly`) with `CultureInfo.InvariantCulture`. `TimeOnly` accepts clock values such as
  `"09:30"`; date-carrying strings are rejected. Invalid values produce `VAL0021`; there is no
  `DateTime.Now` fallback.
- `DateTimeOffset` values without an explicit offset are interpreted as UTC during generation so
  builds are deterministic across machines and cultures.

## Collection element rules and path filtering

- `ForEach` with a child validator still skips null elements. Use `ForEachElement(...)` with
  `NotNull()` when a missing element must be reported.
- `IncludeProperties` / `ExcludeProperties` match the displayed member path. `[]` and `[*]` are
  index/key wildcards, an indexless path matches every element, and a numeric index or dictionary
  key targets exactly that entry. `OverrideIndexer` changes the displayed path, so filters must use
  the overridden value.
- Index/key filters apply to rules whose member path carries the index or key (child validators and
  dictionary entries). A direct `ForEachElement`/`ForEach` element rule is a single collection-level
  rule; use a child validator when per-element selection is required.
- `OverrideIndexer` changes error paths and message text only. The Blazor `FieldIdentifierResolver`
  falls back to the root model and full path when the custom indexer is not an integer; it does not
  throw.
- `CollectionIndex` is added to errors produced by collection element and child-element rules. It is
  not added to ordinary member errors.
- Element paths are zero-based and compose through nested collections (`Lines[0].Tags[1]`). Empty
  or relative custom element errors are normalized to the indexed element path; `OverrideIndexer`
  remains display text.

## Input sanitization

- The default `SanitizeMode.InPlace` mutates the model before rules run; `Validate` on a model with
  `[Sanitize]` or registered sanitizers is an explicit preprocessing contract, never silent.
  Sanitizers run even when rule-set filtering selects no rules, because they are preprocessing,
  not rules.
- Members without an accessible non-init setter cannot be sanitized in place; the generator rejects
  them at build time with `VAL0027`, and fluent `.Sanitize()` without a setter throws
  `InvalidOperationException` at configuration time. Use `SanitizeMode.Copy` on a record or record
  struct, or sanitize a writable copy manually.
- `SanitizeMode.Copy` is limited to records and record structs because it emits `with`; ordinary
  classes with `init` setters still fail with `VAL0027`. All `[Sanitize]` attributes on a model must
  use the same mode. Copy sanitization is not deep: nested objects are not copied recursively.
  `Validate` never sanitizes automatically; call `Sanitize`/`SanitizeCopy` first and validate the
  returned copy.
- Only `string` and `IList<string>` members are supported; other member types are rejected with
  `VAL0027`. Collection elements cannot be sanitized inside `ForEachElement`; sanitize the
  collection member itself (for example with `Sanitize.EachElement`).
- Sanitization is whitespace/casing/control-character normalization only. It is not HTML or
  markup sanitization, XSS protection, or output encoding; use a dedicated library for untrusted
  markup.
- There are no asynchronous sanitizers; sanitization is synchronous by design.

## Dynamic messages and names

- Message/name factories are configuration callbacks. They should be pure and cheap; they run when
  an error is emitted, not during rule configuration.
- A `null` or blank factory result falls back to the static override/default message or the
  code-facing member name.
- Dynamic `WithMessage` factories mark the error as authored, like static `WithMessage`; authored
  messages take precedence over a message-pack template for the same `MessageKey`. Dynamic messages
  are exported as `messageIsAuthored: true` in client-rule descriptors.
- `WithName(Func<T, string>)` changes only `{PropertyName}`. Use
  `OverridePropertyName(Func<T, string>)` when `MemberName` itself must change.
- `DisplayNameResolverForInstance` is process-wide when validators are created without a service
  provider. Register `ValidationOptions` through `AddValidation` and pass the request provider
  through `ValidationCallOptions` (ASP.NET Core filters do this automatically) to keep it
  container-scoped; otherwise prefer rule-level dynamic names per request.

## Declarative rule metadata

- Attribute `CustomState` is a string because attribute arguments must be compile-time constants; use
  fluent `WithState` for arbitrary objects.
- The `[Display]` bridge reads only `DisplayAttribute.Name` and `DisplayNameAttribute`; resource
  types, localization, and other `[Display]` properties are not bridged.
- `IValidationRuleDescriptor` gained `ErrorCode`, `DisplayName`, and `CustomState`. This is a
  source-breaking contract change for external implementations; the preview package has no
  compatibility shim.
- Metadata on generated nested/collection rules is applied to the wrapper and therefore to every
  child error; it does not describe the child validator's internal rules separately.

## Declarative conditions and hooks

- Synchronous attribute conditions resolve to methods on the model type. They cannot reference
  external services or arbitrary expressions; use fluent `When` for closures over captured state.
- A property-level `[WhenCondition]`/`[UnlessCondition]` overrides the class-level attribute for that
  property. Multiple conditions on the same scope are not combined.
- `[RequiredIf]`, `[RequiredUnless]`, and `[ConditionalRange]` compare one simple sibling member to a
  compile-time constant. Nested paths, multiple values in one attribute, and arbitrary expressions are
  not supported; use `[WhenCondition]` or fluent `When` for those.
- The generated constant-comparison subset is exported to client rules for early feedback. A
  property-level `[WhenCondition]`/`[UnlessCondition]`, a combined value shortcut, or any other
  opaque condition remains server-only.
- A value shortcut combined with `[WhenCondition]`/`[UnlessCondition]` requires both conditions to
  pass. The effective method condition still follows property-over-class precedence.
- Declarative `PreValidate`/`OnFailure` hooks are static and have no async variants. Use fluent
  `PreValidateAsync`/`OnFailureAsync` when the hook must perform I/O.
- Hook errors added through `ValidationErrorCollector` are merged with rule errors, but a `false`
  pre-validation result always stops rule evaluation.

## Declarative custom validators

- `[CustomValidator]` methods must be static, non-generic, and declared on the type passed to
  `typeof(...)`. Only `ValueTask<T>` async returns are supported; `Task<T>` is not.
- The `IServiceProvider` parameter receives the caller-supplied provider and can be `null` when no
  provider was configured. Methods that require services should accept a nullable parameter or guard
  before use.
- `ValidationResult` errors with an empty member name are attributed to the property or model path;
  explicit member paths are preserved unchanged.
- Class-level `[CustomValidator]` rules and rules added through `AddCustomValidators()` are present
  in the runtime `Describe()` output. Model-level rules appear under `*`; rules without metadata are
  emitted as `Custom` advisories. The build-time `ClientRulesCatalog` remains attribute-only and
  omits runtime-added rules and model-level custom rules; those rules are server-only by design.

## OpenAPI naming policies

The transformer resolves descriptor member names through the active `JsonSerializerOptions` and
`JsonTypeInfo`, so `camelCase`, `snake_case`, `kebab-case`, `PascalCase`, and
`[JsonPropertyName]` are supported. The mapping is cached per `JsonTypeInfo`; a descriptor member
that cannot be mapped falls back to case-insensitive matching. This conversion applies only to the
OpenAPI schema and never changes `ValidationError.MemberName`.

## Schema mapping

- `required` is a presence constraint. Non-nullable value-type members never receive `required`,
  even when `NotNull`/`NotEmpty` is present; a comparison rule expresses non-default values.
- Fluent `NotEmpty` on a string infers `type: string` and `minLength: 1` when the descriptor carries
  the member type; generated `StringNotEmpty` rules always do.
- `IPAddress` maps to `anyOf` `format: "ipv4"` / `format: "ipv6"`.
- `Enum` maps to `x-enum-type` (the CLR enum name); the actual value list comes from the generated
  model schema. It is not expanded into a literal `enum` array.
- Conditional rules (`[RequiredIf]`, `[RequiredUnless]`, `[ConditionalRange]`, and any rule gated by a
  condition) are not emitted as unconditional property constraints. Declarative constant comparisons
  produce JSON Schema `allOf` entries with `if/then`; the client payload carries the same condition
  plus an `effect` (`required` or `range`). Opaque conditions, async rules, and custom/service
  dependent rules remain `serverOnly: true` with a stable `reason`. Enforce all conditional rules on
  the server.
- `FileExtensions` uses the vendor extension `x-file-extensions`, not a JSON Schema keyword.
- `Nested` rules compose through `$defs`/`$ref`; `ForEach` composes through `items`. The child
  validator must expose a descriptor.
- `Must`, `Custom`, and conditional rules remain advisory (`x-validation-rules`). Declarative client
  conditions are translated by the browser evaluator only; they are never turned into schema
  constraints, and opaque C# conditions are not translated into `if/then`.

## Client rules runtime

`ClientRulesWriter` exports rule data. The companion `@jeninnet/validation-client` package evaluates
the supported synchronous subset and returns `needsServer` for anything outside it. The newly
client-capable forms are deliberately narrow:

- Declarative constant comparisons from the generator: `Equal`, `NotEqual`, `GreaterThan`,
  `GreaterThanOrEqual`, `LessThan`, and `LessThanOrEqual`, including the negated form. The operand must
  be a direct readable member of the validated model and the constant a compile-time scalar
  (`null`, boolean, string, `char`, enum, or integral number). Floating-point, decimal, date/time,
  `Guid`, and collection constants remain server-only.
- Direct primitive or string member-to-member comparisons using `PropertyEqual`,
  `PropertyNotEqual`, `PropertyGreaterThan`, `PropertyGreaterThanOrEqual`, `PropertyLessThan`, and
  `PropertyLessThanOrEqual`. Relational comparisons accept numbers and strings; equality also accepts
  booleans and `null`. Nested paths and non-primitive members remain server-only.
- Statically declared synchronous dependencies: a parent rule followed by its synchronous
  dependents. The payload records the parent rule index; a dependent is skipped when its parent fails
  and returns `needsServer` when the parent is unsupported.
- Fixed-`asOf` `MinimumAge`/`MaximumAge`: the client evaluates the same calendar-age formula from
  the value's UTC date. Dynamic age rules and the other relative-date rules remain server-only with
  `reason: "timeDependent"`.

Custom delegates, async rules, service-dependent rules, dynamic relative dates, nested/collection
composition, rule sets/templates, opaque conditions, and malformed metadata are marked
`serverOnly: true` and return `needsServer`. The server remains authoritative, and client messages
are early feedback only.

## Form schema

`FormSchemaWriter` (namespace `Jeninnet.Validation.ClientRules.Forms`) is a UI projection from the
same descriptors, not a wire contract and not a second rule model.

- `input` is a heuristic from the declared member type and supported rule kinds. It is a hint only;
  `FormSchemaOptions.Hints` overrides it, and the consumer chooses the actual control. A custom
  `IValidationMemberDescriptor` implementation that does not expose a member type falls back to
  `text`.
- `required` is true only for an unconditional `NotEmpty`/`NotNull`/`StringNotEmpty`. Conditional
  required rules stay in `clientRules` with their condition and `effect`.
- `readOnly` and `visible` are written only from caller hints. Validation rules do not encode UI
  policy, and absent hints stay `null`.
- Labels come from the descriptor display name or a caller hint; the writer does not localize.
- `MaxDepth` (default 8) stops nested expansion and marks the field server-only with
  `reason: "nestedDepth"`. Field-level `serverOnly` is true only when every rule is server-only;
  rule-level flags remain authoritative.
- Nested and collection composition is described structurally. The client runtime still does not
  evaluate nested validators; those rules remain server-only.
- No Blazor adapter, page generation, CSS, or component code is included. The JSON is
  framework-neutral, and the server remains authoritative.

## Message precedence

`WithMessage` sets `ValidationError.Message` and marks `MessageIsAuthored`; authored messages win
over a message-pack template for the same `MessageKey` when the error is localized. Use a pack
override to change localized default text; the pack remains the fallback for non-authored errors.

## DataAnnotations bridge

- `[JeninnetValidateProperty]` runs only the named member's rules through
  `ValidationCallOptions.IncludeProperties`; it does not reimplement filtering.
- When `[JeninnetValidatable]` is also present, the class-level attribute wins and property-level
  attributes are skipped.
- Unknown member names follow `IncludeProperties` semantics (a no-op), and a custom validator
  without `IValidationOptionsValidator<T>` throws a clear `InvalidOperationException`.
- Nested and indexed paths must match the validator's rule-group member name; a child group is
  targeted as a unit.
- DataAnnotations may skip property-level attributes on null reference values; initialize the
  property or use class-level validation when the member can be null.
- `[SkipValidation]` on the model type or on the validated member makes the bridge return success
  without running the validator; combining it with validation attributes on the same property is
  reported as `VAL0028`.
- Multiple errors are joined into one DataAnnotations message.
- Reflection is used to invoke the generic validator; the bridge is not an AOT target.
- Async rules throw `AsyncValidatorInvokedSynchronouslyException`; reflective invocation unwraps
  `TargetInvocationException` so callers see the original exception.

## GraphQL and gRPC

- The GraphQL middleware validates provided input-object arguments on every field; scalar
  arguments are only validated when a validator is registered for their runtime type.
- GraphQL subscriptions are not specially handled; the same field middleware applies when they run.
- The gRPC interceptor validates unary and server-streaming calls. Client-streaming and
  duplex-streaming calls are not intercepted.
- gRPC status details use the `grpc-status-details-bin` trailer; clients must unpack
  `google.rpc.BadRequest` to read field violations.
- Both packages are optional; Core and Abstractions have no GraphQL or gRPC dependency.

## Localization packs

- The package ships 63 cultures; additional languages follow the contribution path and require a
  native-speaker review before merge.
- As of `1.0.0-preview.5`, 18 message keys (file, age, business-format, and uniqueness rules) are
  still English in 61 of the 62 non-English packs; only `ar` translates them. The catalog test
  enforces key completeness and placeholder parity, not translation coverage, so the gap is visible
  rather than silent, and `jeninnet messages diff` lists the untranslated values.
- Culture packs preserve script and region subtags (`zh-Hans`, `pt-BR`), while the pipeline still
  resolves regional requests such as `fr-FR` through the neutral `fr` pack.
- `ar`, `he`, `ur`, and `fa` contain RTL text; the package does not set UI direction.
- The catalog test enforces key completeness and placeholder consistency with English. A missing key or
  changed placeholder fails the test rather than falling back silently.
- `jeninnet messages extract|diff|validate` provides the same checks for authoring, duplicate keys, and
  untranslated values. No compile-time diagnostic is emitted because custom message keys are valid and
  culture packs are data files; the CLI and `check-message-keys.ps1` are the gates.
- `AddDefaultMessagePacks` exposes a mutable `IValidationMessageCatalog` for runtime additions,
  overrides, and removals. It is process-local and in-memory; changes do not survive a restart or
  propagate to other instances. Use the sibling `ILocalizationStore` for persistent or shared
  messages.
- `AddValidation` never replaces `IStringLocalizerFactory`. Register an `ILocalizationStore` and call
  `JeninnetLocalizationExtensions.AddLocalization(services)` explicitly when you want store-backed
  `IStringLocalizer` support.

## Localization bridge

- The ASP.NET Core bridge resolves `IStringLocalizer[error.MessageKey]` first, then the registered
  message packs, then `ValidationError.Message`. A missing resource is detected through
  `LocalizedString.ResourceNotFound`, so a localizer that echoes the key does not hide the pack.
- `IStringLocalizer` has no culture parameter. The bridge scopes `CultureInfo.CurrentUICulture` to
  the lookup and restores it immediately; `CultureInfo.CurrentCulture` is never changed.
- `ForceCulture` wins over an explicitly passed culture. `DefaultCulture` applies only when no
  culture is supplied and no force culture is configured.
- `DisableLocalization` skips only the resx source; the pack and message fallback remain.
- The store-backed factory from `Jeninnet.Localization.Core` requires an `ILocalizationStore`;
  register a store provider when that factory is active.
- `AddValidation()` registers the message pipeline but never activates or replaces a store-backed
  `IStringLocalizerFactory`; register the store and call `AddLocalization` explicitly when you want
  that bridge. This keeps container validation working when no localization provider is configured.
- Resx templates use the named placeholders from the packs (`{PropertyName}`, `{Min}`, ...).
  Positional `IStringLocalizer[key, args]` formatting is not used.
- The package is not an AOT target; `IStringLocalizer`/resource-manager lookups are reflection-based.

## MediatR result adapters

- Adapters are separate optional packages; `Jeninnet.Validation.MediatR` has no dependency on
  ErrorOr, FluentResults, or CSharpFunctionalExtensions.
- `MediatRValidationFailureStrategy.Result` requires a configured mapper; otherwise the behavior
  throws an actionable `InvalidOperationException`.
- ErrorOr and FluentResults preserve member name, severity, code, message key, parameters, and
  custom state in metadata. CSharpFunctionalExtensions stores only a string, so custom state and
  message parameters are omitted.
- `Throw` and `Continue` remain available and unchanged.

## Blazor

- `EditContext.OnValidationRequested` is synchronous. Async validation uses the explicit
  `JeninnetValidator.ValidateAsync()` path from `EditForm.OnSubmit`; `EditContext.Validate()` in
  async mode throws a guidance exception rather than blocking.
- `EditContext.ValidateAsync` exists on .NET 11; the package’s supported async path is the explicit
  `JeninnetValidator.ValidateAsync()` call from `EditForm.OnSubmit`, which also works on the
  `net10.0` baseline.
- `FieldChangedDebounce` requires async mode; no delay is applied by default.
- `SkipIfModelStateValid` is the double-validation toggle: it skips an unchanged, already-valid
  model.
- The path resolver supports arrays and `IList`; other collection shapes fall back to the root.

## Observable UI (WPF, MAUI, Avalonia)

- `ObservableValidationAdapter<TModel>` tracks `PropertyChanged` on the root model. For nested
  object changes, call `Validate()`/`ValidateAsync()` or forward the nested event.
- `ValidateOnPropertyChanged` and `SkipIfValid` require the model to implement
  `INotifyPropertyChanged`.
- `MinimumSeverity` filters the errors exposed through `GetErrors`/`HasErrors`; `Validate()`
  still returns the model's unfiltered validity.
- The adapter is a decorator and does not reference a UI framework; it is not an AOT target.

## Metadata and emission

- Generated descriptors are built from the runtime rule lists on first `Describe()` and cached per
  instance. Rules added by `AddCustomValidators()` are included, but every validator instance pays
  the one-time descriptor build; this is the trade-off that keeps custom rules visible.
- Rules with no metadata provider appear as `Custom` advisories with a `Reason` and `Type`; they are
  never discarded silently. Use `ConfigureDescriptor` to add explicit metadata.
- The build-time `ClientRulesCatalog` covers attribute-driven rules only. Runtime `ClientRulesWriter`
  and JSON Schema use the descriptor and include custom/configured entries.
- Nested/child validators are advisory in schema/client output.
- Descriptors expose static custom state, never delegates or predicates.
- Conditional wrappers are flattened to their inner rules with `HasCondition = true`; rule-set and
  dependent wrappers add `RuleSets` and `Dependent` parameters.

## Registration and AOT

- Packages ship `net10.0`/`net11.0` assets only. `net8.0` and `net9.0` are out of support and have no
  assets; upgrade to .NET 10. See [compatibility](06-compatibility-and-versions.md#target-framework-selection).
- `AddGeneratedValidators` (assembly and `Type[]` overloads) uses reflection and is annotated
  `[RequiresUnreferencedCode]`. Use the generated registry
  (`AddGeneratedValidatorsFromThisAssembly`) or explicit registration for trimming and Native AOT.
- Generated module initializers in every assembly feed the same central catalog, so `AddValidation()`
  registers validators from several assemblies without per-assembly calls or assembly scanning. A
  type from a validator assembly must be referenced before the call so its module initializer has
  run.
- The generated registry is emitted only when the compilation references
  `Microsoft.Extensions.DependencyInjection`.
- Integration packages follow their host’s AOT posture; DataAnnotations, Blazor, and Observable UI
  are not AOT targets.
- Benchmarks and samples are outside the runtime AOT claim; the assertions package is
  AOT-compatible but test-only.

## Microsoft.Extensions.Validation boundary (net11 GA)

`Jeninnet.Validation.Extensions.Validation` is a resolver adapter for the platform validation
pipeline, not a replacement. On `net11.0` the platform owns metadata discovery and the source
generator, nested object/collection traversal, `MaxDepth`, Blazor `EditForm` async submit and static
SSR, minimal API ProblemDetails, `[SkipValidation]`, and `.DisableValidation()`.

The bridge adds explicit `AddJeninnetValidation<TModel>()` / `AddJeninnetValidation(...)`
registration, resolves `IValidator<TModel>` from `ValidateContext.ServiceProvider`, and maps
`ValidationResult` errors to the platform's `ValidationError` (`Name`, `Path`, `ErrorMessage`,
`Container`). `TryFindProperty` returns false: property-level metadata remains with the platform or
the DataAnnotations bridge.

Jeninnet rule messages stay under the validator's control: authored message first, then message key,
then error code. The platform `LocalizerProvider` localizes platform display names and
DataAnnotations messages; the bridge does not run Jeninnet rule messages through it. MVC and Razor
Pages are outside the platform package; use `Jeninnet.Validation.AspNetCore` there.

## Related

- [Compatibility and versions](06-compatibility-and-versions.md)
- [Troubleshooting](../04-operations/04-troubleshooting.md)
- [Production checklist](../04-operations/08-production-checklist.md)
