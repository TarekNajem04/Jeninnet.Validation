# Dynamic Rules (JSON)

`Jeninnet.Validation.Rules.Dynamic` builds validators from documented JSON rule definitions using
explicit property accessors. It reuses the core `CompositeValidator<T>` runtime and does not use
runtime reflection.

## Install

```bash
dotnet add package Jeninnet.Validation.Rules.Dynamic
```

## Define rules

Register explicit accessors, then build a validator from JSON:

```csharp
using Jeninnet.Validation.Rules.Dynamic;

var registry = new DynamicRuleRegistry<Customer>()
    .Property(x => x.Name, nameof(Customer.Name))
    .Property(x => x.Age, nameof(Customer.Age));

const string json = """
{
  "rules": [
    { "property": "Name", "kind": "NotEmpty" },
    { "property": "Name", "kind": "MaximumLength", "max": 100 },
    { "property": "Age", "kind": "InclusiveBetween", "from": 0, "to": 120 }
  ]
}
""";

IValidator<Customer> validator = registry.BuildValidator(json);
var result = validator.Validate(new Customer { Name = "", Age = -1 });
```

## Supported MVP rule kinds

String properties: `NotNull`, `NotEmpty`, `MaximumLength`/`MaxLength`, `MinimumLength`/`MinLength`,
`Length`, `ExactLength`, `Email`, `Regex`/`Matches` (`pattern`), `Url`, `CreditCard`.

Comparable/numeric properties: `NotNull`, `Equal`/`NotEqual` (`value`), `GreaterThan`,
`GreaterThanOrEqual`, `LessThan`, `LessThanOrEqual` (`value` or `threshold`),
`InclusiveBetween`, `ExclusiveBetween` (`from`/`to` or `min`/`max`).

## Behavior

- Property accessors are explicit; unknown properties fail fast during build.
- Unknown rule kinds fail fast during build.
- Rules are evaluated through the normal validation runtime; no reflection or dynamic code.
- JSON is the MVP input format. YAML can be added later if demand is clear.

## Boundaries

Dynamic rules are opt-in and separate from compiled, attribute, and fluent validators. Use compiled
validators for hot paths and stable contracts; use dynamic rules when rule sets must be loaded from
configuration or reviewed outside C# code.