# Jeninnet.Validation.Rules.Dynamic

Optional dynamic rule engine for `Jeninnet.Validation`. It builds validators from documented JSON
rule definitions using explicit property accessors. No runtime reflection and no dynamic code.

## Status

Preview MVP (P4-018). JSON input only; YAML can be added later.

## Usage

```csharp
using Jeninnet.Validation.Rules.Dynamic;

var registry = new DynamicRuleRegistry<Customer>()
    .Property(x => x.Name, nameof(Customer.Name))
    .Property(x => x.Age, nameof(Customer.Age));

var json = """
{
  "rules": [
    { "property": "Name", "kind": "NotEmpty" },
    { "property": "Name", "kind": "MaximumLength", "max": 100 },
    { "property": "Age", "kind": "InclusiveBetween", "from": 0, "to": 120 }
  ]
}
""";

IValidator<Customer> validator = registry.BuildValidator(json);
var result = validator.Validate(new Customer());
```

## Notes

- Rules are reviewable config; they do not replace compiled validators for hot paths.
- Unknown rule kinds fail fast during build.
- Property accessors are explicit; the engine does not use reflection.