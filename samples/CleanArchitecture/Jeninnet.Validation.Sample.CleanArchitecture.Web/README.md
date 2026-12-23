# Jeninnet.Validation.Sample.CleanArchitecture.Web

The composition root of the Clean Architecture sample. It wires the validator, the service, and
the in-memory repository together and runs a small end-to-end scenario: a valid order, an invalid
order, and product validation through the same application boundary.

## Run it

```bash
dotnet run --project samples/CleanArchitecture/Jeninnet.Validation.Sample.CleanArchitecture.Web
```

Layers: Domain (entities) → Application (DTOs, validators, `OrderService`) → Infrastructure
(repository), composed here in Web.
