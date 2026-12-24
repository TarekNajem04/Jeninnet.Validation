# Jeninnet.Validation.Assertions

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

Stack-agnostic assertion helpers for the Jeninnet validation framework. Failures throw
`ValidationAssertionException` with the failed expectation and the actual errors, so any test
framework can consume it.

## Requirements

- .NET 10.0 or later.
- C# 15 when consuming the source contracts.

## Installation

```bash
dotnet add package Jeninnet.Validation.Assertions --version 1.0.0-preview.6
```

## Quick start

```csharp
using Jeninnet.Validation.Assertions;

var result = validator.Validate(model);

result.ShouldHaveValidationErrors()
      .WithErrorCount(2)
      .ForMember(nameof(User.Email))
      .ContainsRule(ValidationMessageKeys.EMAIL)
      .ContainingMessage("valid email");

result.ShouldNotHaveValidationErrors();
```

## Validator entry points

```csharp
var test = validator.TestValidate(model);

test.ShouldHaveValidationErrorFor(nameof(User.Email))
    .ContainsRule(ValidationMessageKeys.EMAIL);

test.ShouldNotHaveValidationErrorFor(nameof(User.Age));

var asyncTest = await validator.TestValidateAsync(model, cancellationToken);
asyncTest.ShouldNotHaveValidationErrors();

var adult = validator.TestValidate(model, ["adult"]);
var selected = validator.TestValidate(model, selector);
```

`TestValidate(model, ruleSets)` runs only the named rule sets; `TestValidate(model, selector)` runs
only the rules an `IValidatorSelector` allows. Both throw `ValidationSelectionException` when the
selection matches no rule, so an empty selection never passes silently.

## Matchers

| Method | Scope | Matches |
|---|---|---|
| `WithErrorCount(int)` | result / member | exact error count |
| `ContainingMessage(string)` | result / member | message fragment (ordinal) |
| `ContainsRule(string)` | member | `ValidationError.MessageKey` (ordinal) |
| `WithErrorCode(string)` | result / member | `ValidationError.ErrorCode` (ordinal) |
| `WithSeverity(ValidationErrorSeverity)` | result / member | error severity |
| `WithCustomState(object?)` | member | custom state (`Equals`) |
| `ForMember(string)` | result | narrows to one member and requires at least one error |
| `ShouldNotHaveErrors()` | result | the result is valid |
| `ShouldNotHaveValidationErrorFor(string)` | test result | no errors for the member |

## Failure contract

- Assertions throw `ValidationAssertionException`; the message lists the actual errors
  (member, message key/message, code, severity).
- `TestValidate` / `TestValidateAsync` throw `ArgumentNullException` for a null validator, a
  null model instance, null rule sets, or a null selector, and `ArgumentException` for an empty
  rule-set collection.
- The rule-set and selector overloads throw `NotSupportedException` when the validator does not
  implement `IValidationOptionsValidator<T>`, and `ValidationSelectionException` when the
  selection matches no rule.
- `ValidationResult` is a value type, so there is no null-result path.

## Dependencies

- `Jeninnet.Validation`
- `Jeninnet.Validation.Abstractions`

No test-framework packages, no reflection, and the assembly is built with `IsAotCompatible`.

## AOT position

**AOT-compatible.** See the [25-package AOT matrix](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/04-operations/02-aot-and-trimming.md#package-matrix).

## Related packages

- [Jeninnet.Validation](https://www.nuget.org/packages/Jeninnet.Validation) — core engine and fluent API.
- [Package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md) — every package and its role.

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).
