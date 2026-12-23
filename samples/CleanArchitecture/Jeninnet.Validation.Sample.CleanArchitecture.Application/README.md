# Jeninnet.Validation.Sample.CleanArchitecture.Application

The application layer of the Clean Architecture sample: request DTOs, the repository abstraction,
the validators, and the `OrderService` that applies them. Validation runs here — at the
boundary where untrusted input enters — while the domain stays free of validation concerns.

## What it contains

- `DTOs/` — `CreateOrderRequest`, `CreateProductRequest`, and their line DTOs.
- `Interfaces/` — `IProductRepository`.
- `Validators/` — fluent validators for the requests.
- `Services/` — `OrderService`, which validates before creating an order.

## Run it

Run the Web project, which composes this layer:

```bash
dotnet run --project samples/CleanArchitecture/Jeninnet.Validation.Sample.CleanArchitecture.Web
```
