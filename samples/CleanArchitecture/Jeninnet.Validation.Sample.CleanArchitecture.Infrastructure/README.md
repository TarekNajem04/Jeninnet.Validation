# Jeninnet.Validation.Sample.CleanArchitecture.Infrastructure

The infrastructure layer of the Clean Architecture sample. It implements the application layer's
repository abstraction with an in-memory store, showing where persistence adapters belong:
behind an interface, wired by the composition root.

## What it contains

- `InMemoryProductRepository` — a thread-safe in-memory `IProductRepository`.

## Run it

Run the Web project, which registers this implementation:

```bash
dotnet run --project samples/CleanArchitecture/Jeninnet.Validation.Sample.CleanArchitecture.Web
```
