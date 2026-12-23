# Jeninnet.Validation.Sample.CleanArchitecture.Domain

The innermost layer of the Clean Architecture sample: pure domain entities with no framework or
validation references. It shows what the domain looks like when validation lives at the
application boundary instead of inside the model.

## What it contains

- `Product` and `Order` entities.
- `Money` value object.

## Related projects

- Application: use cases, DTOs, and validators.
- Infrastructure: repository implementations.
- Web: the composition root that runs the demo.
