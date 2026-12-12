# Diagnostics

The analyzer and source generator report rule misuse at compile time. All diagnostics use the
`VAL` prefix and the `ValidationGenerator` category.

For a page-per-diagnostic learning path with a minimal trigger, compiler output, and either a
tested fix or the reason no automatic fix is safe, see the
[diagnostic gallery](09-diagnostic-gallery/index.md).

## Diagnostic reference

| ID | Severity | Title | Code fix | Fix status |
|---|---|---|---|---|
| `VAL0001` | Error | Invalid rule parameter | Converts the literal to the expected type (Boolean, DateOnly, DateTime, Decimal, Enum, Guid, TimeSpan). | Available |
| `VAL0002` | Error | Rule applied to incompatible property type | — | Intentional — choosing between changing the rule or the member type is a design decision |
| `VAL0003` | Error | Rule parameter type mismatch | — | Intentional — the rule or the literal may be wrong; the intended change is ambiguous |
| `VAL0004` | Warning | Nested validator not found | — | Intentional — the missing nested validator must be authored |
| `VAL0005` | Warning | Collection element validator not found | — | Intentional — the missing element validator must be authored |
| `VAL0006` | Warning | Rule cannot be used on nullable type | Adds `[NotNull]` before the numeric rule. | Available |
| `VAL0007` | Error | Conflicting rules on property | Removes the conflicting rule. | Available |
| `VAL0008` | Error | Unsupported attribute argument type | — | Intentional — the supported argument contract depends on the rule's intended shape |
| `VAL0009` | Error | Invalid rule combination | Removes `[NotEmpty]` or changes `[Length(0, …)]` to `[Length(1, …)]`. | Available |
| `VAL0010` | Error | Rule parameter out of range | Swaps reversed `InclusiveBetween` bounds. | Available |
| `VAL0011` | Info | Consider adding `[NotEmpty]` for string property | Adds `[NotEmpty]`. | Available |
| `VAL0012` | Info | Consider adding `[NotNull]` for nullable property | Adds `[NotNull]`. | Available |
| `VAL0013` | Info | Rule can be simplified | — | Intentional — replacing two rules with one changes the documented rule set |
| `VAL0014` | Warning | Redundant `[NotNull]` attribute | Removes the redundant `[NotNull]`. | Available |
| `VAL0015` | Error | Target property not found | — | Intentional — the intended sibling member name is user intent |
| `VAL0016` | Warning | Synchronous `Validate` on async-only validator | Rewrites the call to `await ValidateAsync(...)`. | Available |
| `VAL0017` | Info | Tautological validation rule | Removes the tautological rule. | Available |
| `VAL0018` | Error | Invalid condition method | — | Intentional — the condition method must be authored or its signature chosen |
| `VAL0019` | Error | Invalid lifecycle hook | — | Intentional — the lifecycle hook must be authored or its signature chosen |
| `VAL0020` | Error | Invalid custom validator | — | Intentional — the custom validator method must be authored or its signature chosen |
| `VAL0021` | Error | Invalid date/time rule value | — | Intentional — the literal is unparseable; the intended date is unknown |
| `VAL0022` | Error | Model shape is not supported | — | Intentional — the model shape must change or move to a fluent validator |
| `VAL0023` | Warning | `RuleFor` member name mismatch | Rewrites the argument to `nameof(Model.Member)`. | Available |
| `VAL0024` | Warning | Collection rule requires a collection | — | Intentional — the target member or the rule must change based on intent |
| `VAL0025` | Warning | Async-only validator in synchronous adapter | — | Intentional — the integration path or the validator must change based on intent |
| `VAL0027` | Error | `[Sanitize]` cannot be applied to the member | — | Intentional — fixing the member setter or removing sanitization is a design decision |
| `VAL0028` | Warning | `[SkipValidation]` conflicts with validation attributes | — | Intentional — removing the skip marker or the attributes depends on intent |
| `VAL0029` | Error | Conditional attribute has an invalid target | — | Intentional — the intended sibling member is user intent |
| `VAL0030` | Error | Conditional attribute value is not supported | — | Intentional — the intended comparison value is user intent |
| `VAL0031` | Error | Conditional attribute is duplicated | — | Intentional — which duplicate to keep is user intent |
| `VAL0032` | Error | Date rule requires a date/time member | — | Intentional — the member type or the rule must change based on intent |
| `VAL0033` | Error | Exclusive range has equal bounds | — | Intentional — widening or switching to inclusive changes semantics |
| `VAL0034` | Error | Invalid multiple-of divisor | — | Intentional — the intended positive divisor is user intent |
| `VAL0035` | Error | Invalid user-defined rule factory | — | Intentional — the factory declaration must be authored |
| `VAL0036` | Error | Invalid user-defined validation attribute | — | Intentional — the attribute shape or argument value is user intent |
| `VAL0037` | Error | Invalid age year count | — | Intentional — the intended non-negative age is user intent |
| `VAL0038` | Error | File rule requires a file-like member | — | Intentional — the member type or the rule must change |
| `VAL0039` | Error | Invalid file rule bounds | — | Intentional — the intended valid range is user intent |
| `VAL0040` | Error | Business format requires a string member | — | Intentional — the member type or the rule must change |
| `VAL0041` | Error | Invalid business format options | — | Intentional — the size limit is user intent |

The catalog has 40 diagnostics; `VAL0026` is intentionally unused. Eleven have code fixes; the other
twenty-four are intentional omissions because the correct change depends on the author's intent (the
rule, the member type, the member name, or the factory declaration). The `Fix status` column records that decision, and
`scripts/quality/check-analyzer-fix-coverage.ps1` verifies that every diagnostic has a row, every
provider is marked `Available`, and the release-tracking files cover the catalog.

## Fix coverage

| Status | Count |
|---|---:|
| Available | 11 |
| Intentional omission | 24 |
| Missing | 0 |

`VAL0014` (redundant `[NotNull]`) and `VAL0017` (tautological rule) have safe removal fixes. The
remaining omissions are deliberate: for example, `VAL0002`/`VAL0003` require a rule/member design
decision, `VAL0018`–`VAL0020` require a method implementation, `VAL0027`–`VAL0034` and `VAL0037`
require a member or value choice, and `VAL0035`–`VAL0036` require a factory or attribute
declaration. The
analyzer never guesses which change the author intended.

The generator emits `[AsyncOnlyValidator]` when every attribute-driven rule is asynchronous. The
runtime guard throws for async-only validators even when the marker is absent, so `VAL0016` is a
compile-time aid rather than the only protection.

## Common fixes

### `VAL0001` — invalid rule parameter

```csharp
[Before("2026-01-01")]          // string is converted to the member type
public DateOnly ExpiresOn { get; init; }
```

If the value cannot be parsed, the code fix rewrites it to the expected literal type. Prefer
`DateOnly`/`DateTime` members when the rule is date-based.

### `VAL0006` — rule on a nullable type

```csharp
[GreaterThan(0)]                // VAL0006 when the property is int?
public int? Quantity { get; init; }
```

Either make the property non-nullable or add `[NotNull]` before the numeric rule. The code fix
adds the attribute for you.

### `VAL0009` — conflicting rules

```csharp
[NotEmpty, Length(0, 100)]      // NotEmpty implies a minimum length of 1
public string Name { get; set; } = string.Empty;
```

Use `[Length(1, 100)]`, or remove `[NotEmpty]` when the length rule is sufficient.

### `VAL0010` — reversed bounds

```csharp
[InclusiveBetween(100, 0)]      // min > max
public int Score { get; init; }
```

Swap the bounds; the code fix does it automatically.

### `VAL0014` — redundant `[NotNull]`

```csharp
[NotNull]                       // VAL0014: int is already non-nullable
public int Quantity { get; init; }
```

`[NotNull]` only affects nullable members. The code fix removes the redundant attribute while
keeping any sibling validation attributes.

### `VAL0015` — target property not found

```csharp
[PropertyEqual("Password")]     // no Password member on the model
public string ConfirmPassword { get; init; }
```

The comparison attribute takes a property name, not an expression. Use `nameof(...)` in fluent code
and verify the member exists on the same type.

### `VAL0016` — sync call on an async-only validator

```csharp
var result = validator.Validate(request);          // VAL0016
var result = await validator.ValidateAsync(request); // correct
```

Async-only validators throw `AsyncValidatorInvokedSynchronouslyException` at runtime. Use the async
path or add a synchronous rule.

### `VAL0017` — tautological rule

```csharp
[MinimumLength(0)]              // VAL0017: every string has length >= 0
public string Name { get; set; } = string.Empty;
```

The rule is always satisfied. The code fix removes the attribute; keep it only when the explicit
range is useful documentation and suppress the diagnostic locally with a reason.

### `VAL0018` — invalid condition method

```csharp
[WhenCondition("IsActive")]     // method is missing or has the wrong signature
public string? Reason { get; init; }
```

The method must be accessible and return `bool` with `(T instance)` or
`(T instance, ValidationContext<T> context)`. Both instance and static methods are supported. Rename
the method or change its signature; unsupported overloads are not selected implicitly.

### `VAL0019` — invalid lifecycle hook

```csharp
[PreValidate("BeforeValidate")] // must be static and return bool
public sealed class Order { /* ... */ }
```

`PreValidate` accepts `(T, ValidationContext<T>)`, `(T, ValidationContext<T>,
ValidationErrorCollector)`, or the same forms with a `ValidationHookContext` inserted before the
optional collector, and must return `bool`. `OnFailure` accepts `(ValidationResult)` or
`(ValidationResult, ValidationHookContext)` and must return `void`. Both hooks must be static.

### `VAL0020` — invalid custom validator

```csharp
[CustomValidator(typeof(Rules), "Validate")] // method is missing or has the wrong signature
public string? Name { get; init; }
```

The method must be static and match one of the supported signatures. Synchronous rules return
`bool` or `ValidationResult` and accept `(TValue value)` or `(TValue value, IServiceProvider
services)`. Async rules set `IsAsync = true`, return `ValueTask<bool>` or
`ValueTask<ValidationResult>`, and end with a `CancellationToken` parameter. Rename the method or
change its signature; unsupported overloads are not selected implicitly.

### `VAL0021` — invalid date/time rule value

```csharp
[After("not-a-date")]
public DateOnly StartDate { get; init; } // VAL0021
```

The value must parse under `CultureInfo.InvariantCulture` as the property type (`DateTime`,
`DateTimeOffset`, `DateOnly`, or `TimeOnly`). The generator never substitutes `DateTime.Now` for an
invalid value. Fix the literal or the property type.

### `VAL0022` — model shape is not supported

```csharp
[Validate]
public sealed class Box<T> { /* ... */ } // VAL0022: generic model

[Validate]
public sealed class GlobalModel { /* ... */ } // VAL0022: no namespace

[Validate]
public sealed class StaticModel
{
    [NotEmpty]
    public static string? Name { get; set; } // VAL0022: static property
}
```

The source generator emits a closed, non-generic validator class in an explicit namespace and reads
instance properties. Use a non-generic model with a namespace and instance properties, or use a
fluent validator for the unsupported shape.

### `VAL0023` — RuleFor member name mismatch

```csharp
builder.RuleFor(x => x.Name, "Email"); // VAL0023 when Email is another member
```

Pass the member name selected by the expression. The analyzer only reports provable mismatches: the
name must be a compile-time constant and must match a real property or field on the model. Custom
paths such as `"Contact.Email"` and free-form names are left alone. The code fix rewrites the
argument to `nameof(Model.Name)`.

### `VAL0024` — collection rule on a non-collection

```csharp
builder.RuleFor(x => x.Name, nameof(Model.Name)).MinCount(1); // VAL0024
[Count(1, 5)] public int CountValue { get; set; }              // VAL0024
```

`Count`, `MinCount`, and `MaxCount` are cardinality rules; apply them to arrays or
`IEnumerable<T>` members, not strings or scalar values. The analyzer stays silent for `object`,
`dynamic`, and unconstrained type parameters because their runtime value can be a collection.

### `VAL0025` — async-only validator in a synchronous adapter

```csharp
[AsyncOnlyValidator]
public sealed class AsyncValidator : Validator<Order> { /* async-only rules */ }

[JeninnetValidatable(typeof(AsyncValidator))] // VAL0025
public sealed class Order { /* ... */ }
```

The DataAnnotations adapter calls the synchronous `Validate` API, which throws
`AsyncValidatorInvokedSynchronouslyException` for an async-only validator. Use an async integration
path or add a synchronous rule. The analyzer proves this only where the validator type is part of
the attribute (`[JeninnetValidatable]` and `[JeninnetValidateProperty]`); DI/Blazor/Observable
paths remain protected by `VAL0016` and the runtime guard.

### `VAL0027` — `[Sanitize]` cannot be applied to the member

```csharp
public sealed class Order
{
    [Sanitize(Trim = true)]
    public string Code { get; init; } // VAL0027: init-only setter
}
```

Sanitization writes the cleaned value back in place, so the member needs an accessible non-init
setter and must be a `string` or `IList<string>` member. An unknown `Culture` name fails the same
way. Give the member a setter, sanitize a writable copy, or remove the attribute. The fluent
equivalent (`.Sanitize()` without a setter) throws `InvalidOperationException` at configuration
time instead.

### `VAL0028` — `[SkipValidation]` combined with validation attributes

```csharp
[Validate]
public sealed class Order
{
    [SkipValidation, NotEmpty]     // VAL0028: intent is ambiguous
    public string? Code { get; set; }
}
```

`[SkipValidation]` drops every rule for the property, so the accompanying attributes never run.
Remove the validation attributes to opt out deliberately, or remove `[SkipValidation]` to keep
them. The warning does not change the outcome: the property is still excluded from the generated
validator.

### `VAL0029` — invalid conditional target

```csharp
[Validate]
public sealed class Order
{
    [RequiredIf("Missing", 1)]          // VAL0029: member not found
    public string? Code { get; init; }

    [RequiredIf(nameof(Code), 1)]       // VAL0029: self-reference
    public string? Code2 { get; init; }
}
```

`[RequiredIf]`, `[RequiredUnless]`, and `[ConditionalRange]` take a simple member name on the same
model. The member must exist and have a getter the generated validator can read (public, internal,
or protected-internal; not static). Use `nameof(...)` and a readable sibling member.

### `VAL0030` — unsupported conditional value

```csharp
public bool IsActive { get; set; }

[RequiredIf(nameof(IsActive), "yes")]   // VAL0030: Boolean member, string value
public string? Reason { get; set; }
```

The constant must match the sibling member's type: string for strings, Boolean for Booleans,
numeric for numeric types, enum or numeric for enums, and a parseable string for date/time,
`Guid`, and `TimeSpan`. Integral members reject fractional constants. Attribute arguments are
compile-time constants by C# rules, so a non-constant expression fails at the language level.

### `VAL0031` — duplicate conditional attribute

```csharp
[RequiredIf(nameof(IsActive), true)]
[RequiredIf(nameof(IsActive), false)]   // VAL0031: same attribute, same target
public string? Reason { get; set; }
```

The same conditional attribute type may target a given member only once. Combine the conditions
into one attribute with the intended value, or use different targets. Different conditional
attribute types may target the same member; their conditions are combined with AND.

### `VAL0032` — date rule on an unsupported member

```csharp
[FutureDate]
public string? When { get; init; } // VAL0032: string is not a date/time type
```

`[FutureDate]`, `[PastDate]`, `[MinimumAge]`, and `[MaximumAge]` support `DateTime`,
`DateTimeOffset`, and `DateOnly` (including nullable variants). Change the member type or use a
custom/fluent rule for other types. `TimeOnly` is not supported because it has no date component.

### `VAL0033` — exclusive range with equal bounds

```csharp
[ExclusiveBetween(5, 5)]        // VAL0033: an exclusive range can never match
public int Score { get; init; }
```

An exclusive range requires `min < max`. Widen one of the bounds, or use `[InclusiveBetween]` when
a single value is the intended range. Reversed bounds are reported as `VAL0010` instead; the
generator rejects both before the generated validator can run. The fluent
`ExclusiveBetween(5, 5)` call throws `ArgumentException` at configuration time for the same reason.

### `VAL0034` — invalid multiple-of divisor

```csharp
[MultipleOf(0)]               // VAL0034: divisor must be positive and finite
public decimal Amount { get; init; }
```

`MultipleOf` accepts a positive, finite decimal divisor. Zero, negative, `NaN`, and infinite
literals are rejected at build time; the same rule applies to the fluent overload.

### `VAL0035` — invalid user-defined rule factory

```csharp
[ValidationAttributeRuleFactory(typeof(string))] // VAL0035: not a factory class
public sealed class CodeAttribute : ValidationAttribute;
```

The marker's `Type` must name a public, non-generic, non-abstract class with a public parameterless
constructor. The class must implement `IValidationAttributeRuleFactory` and expose a public instance
`CreateRule(ValidationAttributeRuleContext)` that returns `UserDefinedRuleDefinition`. Author the
factory to match that contract; there is no reflection fallback.

### `VAL0036` — invalid user-defined validation attribute

```csharp
[ValidationAttributeRuleFactory(typeof(Factory))]
public sealed class CodesAttribute : Attribute { // VAL0036: must derive from ValidationAttribute
    public CodesAttribute(params string[] codes) => Codes = codes;

    public string[] Codes { get; }
}
```

A marked attribute must derive from `Jeninnet.Validation.Attributes.ValidationAttribute`. Its
constructor and named arguments must be compile-time constants that the generator can emit; arrays,
`typeof(...)`, and error values are rejected. Change the attribute to a single constant per argument,
or move the non-constant data into the factory.

### `VAL0037` — invalid age year count

```csharp
[MinimumAge(-1)] // VAL0037: the year count must be non-negative
public DateOnly BirthDate { get; init; }
```

`[MinimumAge]` and `[MaximumAge]` require a non-negative integer year count. The rule measures
completed calendar years; use a fixed `asOf` fluent overload when the reference date must be stable
across calls. The generated validator is not emitted for an invalid count, so the build fails
instead of deferring the error to configuration time.

### `VAL0038` — file rule on an unsupported member

```csharp
[FileSignature(FileFormat.Png)]
public string? Image { get; init; } // VAL0038: string is not a file payload
```

`[FileSize]`, `[FileSignature]`, and `[ImageDimensions]` support `byte[]`, `Stream`, `FileInfo`, and
`IFormFile` (nullable variants included). `[ContentType]` is limited to `IFormFile` because BCL inputs
do not carry a declared content type. Change the member type or use a custom/fluent rule for a
different representation.

### `VAL0039` — invalid file rule bounds

```csharp
[FileSize(Min = 10, Max = 1)] // VAL0039: reversed size range
public byte[]? Bytes { get; init; }
```

File-size bounds must be non-negative and ordered. Image dimensions must be positive and ordered.
The generated validator is not emitted for an invalid range; the fluent constructors throw
`ArgumentOutOfRangeException` at configuration time for the same reason.

### `VAL0040` — business format on a non-string member

```csharp
[Slug]
public int Value { get; init; } // VAL0040: slug is a textual format
```

Slug, hostname, JSON/XML, SemVer, ISO code, barcode, and hex-color rules require a `string` member
(nullable included). Change the member type or validate the formatted representation with a
custom/fluent rule.

### `VAL0041` — invalid business format options

```csharp
[JsonFormat(MaxBytes = 0)] // VAL0041: the size limit must be positive
public string? Payload { get; init; }
```

JSON/XML size limits must be positive. The runtime rule rejects the same configuration with
`ArgumentOutOfRangeException`.

`VAL0029`–`VAL0041` are errors and always block the build.

## Suppression

Suppress at the narrowest scope and explain why:

```csharp
#pragma warning disable VAL0016 // Sync path is guarded by an integration adapter.
var result = validator.Validate(request);
#pragma warning restore VAL0016
```

Prefer fixing the call site. Suppressing `VAL0002`, `VAL0007`, or `VAL0009` usually hides a real
configuration error.

## Treat warnings as errors

The repository builds with warnings as errors. If your application does the same, `VAL0004`,
`VAL0005`, `VAL0006`, `VAL0014`, `VAL0016`, `VAL0023`, `VAL0024`, `VAL0025`, `VAL0027`, and
`VAL0028` become build blockers. Fix them rather than lowering the severity; each one points at a
rule that would behave differently at runtime.

## Related

- [Attribute authoring](../02-guides/02-attribute-authoring.md)
- [Rule reference](02-rule-reference.md)
- [Known limitations](07-known-limitations.md)
