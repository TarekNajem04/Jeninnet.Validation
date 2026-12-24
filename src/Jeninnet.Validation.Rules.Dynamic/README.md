# Jeninnet.Validation.Rules.Dynamic

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

Optional dynamic rule engine for `Jeninnet.Validation`. It builds validators from documented JSON
rule definitions using explicit property accessors. No runtime reflection and no dynamic code.

## Status

Preview MVP. JSON input only; YAML can be added later.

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