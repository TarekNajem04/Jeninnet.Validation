# Jeninnet.Validation.Rules.Domain

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

Optional domain rule packs for `Jeninnet.Validation`: IBAN, VAT numbers, postal codes, national
identifiers, password strength, UUID, ULID, and an opt-in async uniqueness helper. The structural
rules are offline and never call an external registry or tax service. `UniqueAsync` performs no I/O
itself; it invokes a caller-supplied delegate.

## Requirements

- .NET 10.0 or later.
- C# 15 when consuming the source contracts.

## Installation

```xml
<PackageReference Include="Jeninnet.Validation.Rules.Domain" Version="1.0.0-preview.6" />
```

## Fluent usage

```csharp
using Jeninnet.Validation.Rules;

builder.RuleFor(x => x.Iban, nameof(Account.Iban))
       .Iban("NL");

builder.RuleFor(x => x.VatNumber, nameof(Company.VatNumber))
       .VatNumber("NL");

builder.RuleFor(x => x.PostalCode, nameof(Address.PostalCode))
       .PostalCode("NL");

builder.RuleFor(x => x.Bsn, nameof(Person.Bsn))
       .NationalId("NL");

builder.RuleFor(x => x.Password, nameof(Account.Password))
       .PasswordStrength(PasswordPolicy.Strict);

builder.RuleFor(x => x.RequestId, nameof(Request.RequestId))
       .Uuid();

builder.RuleFor(x => x.EventId, nameof(Event.EventId))
       .Ulid();
```

## Attribute usage

```csharp
using Jeninnet.Validation.Attributes;

[Iban("NL")]
public string? Iban { get; set; }

[VatNumber("NL")]
public string? VatNumber { get; set; }

[PostalCode("NL")]
public string? PostalCode { get; set; }

[NationalId("NL")]
public string? Bsn { get; set; }

[PasswordStrength(PasswordStrengthPreset.Strict)]
public string? Password { get; set; }

[Uuid]
public string? RequestId { get; set; }

[Ulid]
public string? EventId { get; set; }
```

## External checks

```csharp
builder.RuleFor(x => x.Email, nameof(User.Email))
       .UniqueAsync(
           async (email, cancellationToken) =>
               await repository.EmailExistsAsync(email, cancellationToken));
```

The delegate returns `true` when the value already exists. Null/empty values skip by default; the
options control that and per-walk caching. Pass `x => x.OriginalEmail` for update scenarios to skip
unchanged values. Cancellation and infrastructure failures propagate. Results are cached for one
validation walk per delegate instance; a unique index remains the authority. The rule is
server-only in client rules and has no schema representation.

## Supported countries

| Rule | Countries |
|---|---|
| `VatNumber` | `NL`, `DE`, `FR`, `GB`, `BE` |
| `PostalCode` | `NL`, `US`, `DE`, `FR`, `GB`, `BE`, `EG` |
| `NationalId` | `NL` (BSN), `EG`, `US` (SSN) |
| `Iban` | SEPA and the wider IBAN registry; pass a country to pin the prefix and length |

Unsupported countries fail explicitly with `NotSupportedException` when the rule is constructed.
`Iban` without a country validates the checksum and the country-specific length.

## Scope

- Structural validation only: checksum/pattern and date structure. The package does not prove that
  an account, company, or person exists.
- Checksums (IBAN mod 97, BSN elfproef, VAT check digits) stay on the server. JSON Schema/OpenAPI and
  ClientRules carry patterns and lengths; the client runtime marks these rules `serverOnly`.
- Password policies are configurable through `PasswordPolicy`; attributes expose the
  `Basic`/`Strong`/`Strict` presets.
- The Dutch rules cover IBAN, btw-id, postcode, and BSN. BSN and btw-id use the eleven-test.

## AOT position

**AOT-compatible.** See the [package AOT matrix](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/04-operations/02-aot-and-trimming.md#package-matrix).

## Related packages

- [Jeninnet.Validation](https://www.nuget.org/packages/Jeninnet.Validation) — core engine and fluent API.
- [Package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md) — every package and its role.

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).
