# Jeninnet.Validation.Guards

Allocation-conscious guard clauses for method arguments. Guards are a separate concern from
model validation: they fail fast at the boundary of a method and return the guarded value for
chaining.

## Requirements

- .NET 10.0 or later.

## Installation

```bash
dotnet add package Jeninnet.Validation.Guards --version 1.0.0-preview.4
```

## Usage

```csharp
using Jeninnet.Validation.Guards;

public sealed class OrderService {
    public OrderService(IOrderRepository repository) {
        Repository = Guard.Against.Null(repository);
    }

    public IOrderRepository Repository { get; }

    public void ApplyDiscount(decimal rate) {
        Guard.Against.OutOfRange(rate, 0m, 1m);
    }

    public Order Find(string id) {
        Guard.Against.NullOrWhiteSpace(id);
        return Repository.Find(id) ?? throw new InvalidOperationException("Order not found.");
    }
}
```

Every guard derives the parameter name from the caller argument expression, so the exception
reports the caller's parameter name without a nameof argument:

```csharp
OrderService service = null!;
Guard.Against.Null(service);
// ArgumentNullException: service
```

## Available guards

| Guard | Fails when |
|---|---|
| `Null` | A reference or nullable value is `null`. |
| `NullOrEmpty(string)` | A string is `null` or empty. |
| `NullOrWhiteSpace(string)` | A string is `null`, empty, or white space. |
| `NullOrEmptyCollection` | A collection is `null` or has no elements. |
| `OutOfRange` | A comparable value is outside an inclusive range. |
| `Negative` | A comparable value is less than zero. |
| `NegativeOrZero` | A comparable value is zero or less. |
| `Default` | A value equals the default of its type. |
| `Empty(Guid)` | A GUID is `Guid.Empty`. |
| `InvalidInput` | A supplied invalid-input condition is `true`. |

## Design notes

- Guards use `CallerArgumentExpression`, so they are trim- and AOT-safe and do not reflect.
- Guards do not allocate for passing arguments; only failure paths allocate exception messages.
- Return values support fluent composition: `Guard.Against.Null(value).Use(value)`.
