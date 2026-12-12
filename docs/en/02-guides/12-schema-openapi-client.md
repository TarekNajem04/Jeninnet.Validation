# JSON Schema, OpenAPI, and Client Rules

These packages consume the frozen validator descriptor; they never execute validation.

## Descriptors

```csharp
var descriptor = new CreateOrderValidator().Describe();
```

`Describe()` is available on fluent validators and generated validators. It exposes members, rule
kinds, message keys, severities, conditions, and parameters. See [Metadata](../03-reference/04-metadata.md).

## JSON Schema

```csharp
using Jeninnet.Validation.JsonSchema;

var schema = ValidationSchemaWriter.WriteToString(descriptor);
```

The writer emits deterministic JSON Schema (draft 2020-12): `required`, string length/pattern/format,
numeric bounds, array sizes, `enum`, `multipleOf`, and advisory `x-validation-rules` for rules
without a direct mapping.

## Rule-to-schema mapping

| Rule | JSON Schema output |
|---|---|
| `NotNull`, `NotEmpty` | `required`; `NotEmpty` also sets `minLength: 1` or `minItems: 1` when the type is known. |
| `Length(min, max)` | `minLength` / `maxLength`. |
| `ExactLength(n)` | `minLength = maxLength = n`. |
| `Matches(pattern)` | `pattern`. |
| `Contains`, `StartsWith`, `EndsWith` | Escaped `pattern` with the appropriate anchor. |
| `EmailAddress` | `format: "email"` for every email mode. |
| `Url` | `format: "uri"`; `HttpOrHttps` adds `pattern: "^[Hh][Tt][Tt][Pp][Ss]?://"`, and `RelativeOrAbsolute` uses `format: "uri-reference"`. |
| `Phone` | `x-validation-rules` advisory; there is no standard JSON Schema phone format. |
| `IPAddress` | `anyOf` with `format: "ipv4"` and `format: "ipv6"`. |
| `Base64String` | `contentEncoding: "base64"`. |
| `FileExtensions` | `x-file-extensions` (advisory, not a JSON Schema keyword). |
| `Iban`, `VatNumber`, `PostalCode`, `NationalId` | `pattern` from the explicit country; checksums stay server-side. |
| `PasswordStrength` | `minLength` from the policy. |
| `Uuid` | `format: "uuid"`. |
| `Ulid` | `pattern` for 26 Crockford Base32 characters. |
| `Enum` | `x-enum-type` carrying the CLR enum name; values come from the generated model schema. |
| `Nested` | `type: object` plus `$ref` into `$defs`. |
| `ForEach` | `type: array` plus `items` and a `$ref` to the element schema. |
| `Count`, `MinCount`, `MaxCount` | `minItems` / `maxItems`. |
| `GreaterThan`, `GreaterThanOrEqual` | `exclusiveMinimum` / `minimum`. |
| `LessThan`, `LessThanOrEqual` | `exclusiveMaximum` / `maximum`. |
| `InclusiveBetween`, `Range` | `minimum` / `maximum`. |
| `ExclusiveBetween` | `exclusiveMinimum` / `exclusiveMaximum`. |
| `MultipleOf(divisor)` | `multipleOf`. |
| `In` | `enum`. |
| `ScalePrecision` | `multipleOf: 10^-scale`. |
| `After`, `Before` | `format: "date-time"`. |
| `FutureDate`, `PastDate` | `x-validation-rules` advisory; no `format` is claimed because the constraint is relative to the current UTC time. |
| `MinimumAge`, `MaximumAge` | `format: "date"` (`DateOnly`/untyped) or `format: "date-time"` (`DateTime`/`DateTimeOffset`) plus an `x-validation-rules` advisory with `Years`, `IncludeToday`, and `AsOf`. |
| `FileSize`, `ContentType`, `FileSignature`, `ImageDimensions` | `x-validation-rules` advisory only; no binary/content keyword is claimed. |
| `Slug`, `Hostname`, `SemVer` | `pattern` / `format: "hostname"`. |
| `Json`, `Xml`, `CountryCode`, `LanguageCode`, `CurrencyCode`, `Ean13`, `UpcA`, `HexColor` | `x-validation-rules` advisory; tables, parsers, check digits, and option-dependent colors are not claimed as schema keywords. |
| `RequiredIf`, `RequiredUnless`, `ConditionalRange` | Conditional `x-validation-rules` advisory; no unconditional property constraint is emitted. |
| Declarative `RequiredIf` / `RequiredUnless` / `ConditionalRange` | `allOf` with `if/then`; see [Conditional rules](#conditional-rules). |
| `Must`, `Custom`, opaque conditions | `x-validation-rules` advisory entries; opaque entries carry `hasCondition: true`. |
| `Sanitize` | Preprocessing only; it never appears in descriptors or schema output. |

Nested validators produce `$defs` and `$ref`; collection child validators use `items` with the same
composition. Recursive descriptors are guarded and reuse a single definition.

Rules that depend on the current time or on another member are deliberately not promoted to JSON
Schema keywords: `FutureDate`/`PastDate`, dynamic `MinimumAge`/`MaximumAge`, and the
value-conditional attributes stay advisory, so a consumer never reads a claim that the schema cannot
enforce. Age rules still set `format` because the date shape is stable; the relative constraint is
the advisory. The server remains authoritative.

`required` is a presence constraint: it does not encode “non-null” for value types. A nullable
reference type with `[NotNull]` is required, but a non-nullable `int` cannot express “not zero” as
`required`; use a comparison rule for that. The writer therefore omits `required` for non-nullable
value-type members even when `NotNull`/`NotEmpty` is present.

```csharp
var options = new ValidationSchemaOptions
{
    IncludeAdvisoryRules = false
};
```

The package is standalone: no ASP.NET dependency, AOT-safe, and deterministic ordering.

## OpenAPI

```csharp
using Jeninnet.Validation.OpenApi;

builder.Services.AddSchemaConstraintsFromValidators(new CreateOrderValidator());
builder.Services.AddOpenApi(options =>
    options.AddSchemaConstraintsFromValidators());
```

The transformer applies member constraints and required members to OpenAPI schemas. It resolves
descriptor member names through the active `JsonSerializerOptions` and `JsonTypeInfo`, so
`camelCase`, `snake_case`, `kebab-case`, `PascalCase`, and `[JsonPropertyName]` overrides are
supported. A member that cannot be mapped falls back to case-insensitive matching. This name
translation is limited to schema emission; runtime validation errors keep the CLR `MemberName`.

## Client rules

```csharp
using Jeninnet.Validation.ClientRules;

var json = ClientRulesWriter.WriteToString([new CreateOrderValidator()]);
var typescript = ClientRulesWriter.WriteTypeScript([new CreateOrderValidator()]);
var javascript = ClientRulesWriter.WriteJavaScript([new CreateOrderValidator()]);
```

Payload shape:

```json
{
  "schemaVersion": "1.0",
  "validators": [
    {
      "name": "MyApp.Validators.CreateOrderValidator",
      "type": "MyApp.CreateOrder",
      "members": [
        {
          "name": "Email",
          "rules": [
            {
              "rule": "Email",
              "messageKey": "Email",
              "severity": "Error",
              "hasCondition": false,
              "params": {}
            }
          ]
        }
      ]
    }
  ]
}
```

- Default export carries `messageKey` and parameters; set `ClientRulesOptions.MessageResolver` to
  add a resolved `message`, and authored messages also carry `messageIsAuthored: true`.
- `IncludedValidators` allow-lists validators.
- TypeScript output declares interfaces and `export const clientRules`; JavaScript output is an ES
  module.
- The analyzer package enables the build-time catalog automatically through its packaged props
  file and makes `JeninnetEmitClientRules` compiler-visible. Opt out with
  `<JeninnetEmitClientRules>false</JeninnetEmitClientRules>`. The generator emits
  `Jeninnet.Validation.Generated.ClientRulesCatalog` (source file `ClientRulesCatalog.g.cs`) with
  `Json` and `SchemaVersion` constants.
- The dependency-free `@jeninnet/validation-client` ESM runtime evaluates the supported
  synchronous rule subset. Unsupported or conditional rules carry `serverOnly: true`, and the
  result exposes `needsServer` for an explicit server round trip.

### Localized client message catalog

The default rule payload carries `messageKey` only. To make browser messages match the server,
export the canonical templates at build time and serve the document with the rules:

```bash
pwsh scripts/client/export-client-message-catalog.ps1 -Cultures en,ar,fr -OutputPath client-catalog.json
```

```js
import catalog from "./client-catalog.json" with { type: "json" };

const validator = createValidator(rules, { culture: "fr-CA", messages: catalog });
```

The document contains `schemaVersion: 1`, `defaultCulture: "en"`, and an ordinal-sorted `cultures`
map. Export reads `ValidationMessageKeys.cs` and the server `Resources/*.json` packs; it contains no
model values, user values, server-only state, or timestamps. Lookup tries the exact culture, a
case-insensitive match, the language prefix, the default culture, then the key literal. Named
placeholders and the fixed `{0}`/`{1}` aliases use the rule parameters, and `{Count}` comes from the
validated collection. The generated rules catalog stays a separate document.

### Client/server support matrix

The support list is single-sourced in
[`client/rules-manifest.json`](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/client/rules-manifest.json)
and generated into both implementations. The parity fixtures in
[`client/test/fixtures/client-rules-parity.json`](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/client/test/fixtures/client-rules-parity.json)
cover every supported rule and a server-only round trip.

| Classification | Rules | Why |
|---|---|---|
| Supported | `NotNull`, `NotEmpty`, `StringNotEmpty`, `Length`, `ExactLength`, `Regex`, `Email`, `Url`, `IPAddress`, `Phone`, `CreditCard`, `Base64String`, `FileExtensions`, `Contains`, `StartsWith`, `EndsWith`, `Count`, `MinCount`, `MaxCount`, `UniqueItems`, `MultipleOf`, `GreaterThan`, `GreaterThanOrEqual`, `LessThan`, `LessThanOrEqual`, `InclusiveBetween`, `ExclusiveBetween`, `Range`, `In`, `NotIn`, `ScalePrecision`, `After`, `Before` | Synchronous and representable from descriptor parameters. |
| Supported with a fixed `asOf` | `MinimumAge`, `MaximumAge` | The client evaluates calendar age from a constant reference date; dynamic rules remain server-only with `reason: "timeDependent"`. |
| Server-only — conditions | `Conditional` | Conditions are opaque delegates. |
| Server-only — custom/async | `Must`, `MustAsync`, `Custom`, `CustomAsync` | Custom code and async execution cannot run in the browser. |
| Server-only — nested/collection | `Nested`, `NestedValidator`, `ChildRules`, `Include`, `ForEach`, `ForEachElement` | Requires server-side descriptor composition; server errors keep their indexed paths such as `Lines[0].Name`. |
| Server-only — cross-field/dependent | `PropertyEqual`, `PropertyNotEqual`, `PropertyGreaterThan`, `PropertyGreaterThanOrEqual`, `PropertyLessThan`, `PropertyLessThanOrEqual`, `Dependent` | Needs the full model and server order. |
| Server-only — rule sets/templates | `RuleSet`, `RuleTemplate` | Host policy; not an isolated expression. |
| Server-only — domain/reference data | `Iban`, `VatNumber`, `PostalCode`, `NationalId`, `PasswordStrength`, `Uuid`, `Ulid` | Reference data and checksum logic stay on the server. |
| Server-only — remaining/unknown | `Null`, `NotDefault`, `Empty`, `Enum`, `IsEnumName`, `Equal`, `NotEqual`, `FutureDate`, `PastDate`, dynamic `MinimumAge`/`MaximumAge`, `FileSize`, `ContentType`, `FileSignature`, `ImageDimensions`, `Slug`, `Hostname`, `Json`, `Xml`, `SemVer`, `CountryCode`, `LanguageCode`, `CurrencyCode`, `Ean13`, `UpcA`, `HexColor`, `UniqueAsync`, `*` | Outside the expression-friendly subset; unknown rules fail safe. File content uses `reason: "fileContent"`; business formats use `"formatRule"`; external checks use `"externalCheck"`. |

## Form schema

`FormSchemaWriter` projects descriptors into a UI hint document. It reuses the client-rules payload
for every field, so a rule that is `serverOnly` there is never presented as client-enforceable.

```csharp
using Jeninnet.Validation.ClientRules.Forms;

var options = new FormSchemaOptions();
options.Hints["Email"] = new FormFieldHint { Label = "Work email", Input = "email" };
options.Hints["Address.City"] = new FormFieldHint { ReadOnly = true };

var json = FormSchemaWriter.WriteProvidersToString(
    [new CreateOrderValidator()],
    options);
```

```json
{
  "schemaVersion": "1.0",
  "forms": [
    {
      "validator": "MyApp.Validators.CreateOrderValidator",
      "model": "MyApp.CreateOrder",
      "fields": [
        {
          "name": "Email",
          "path": "Email",
          "label": "Work email",
          "input": "email",
          "required": true,
          "readOnly": null,
          "visible": null,
          "serverOnly": false,
          "clientRules": [ { "rule": "NotEmpty", "serverOnly": false, "params": {} } ]
        }
      ]
    }
  ]
}
```

- `input` is inferred from the member type and supported rule kinds (`email`, `url`, `tel`,
  `number`, `checkbox`, `select`, `date`, `time`, `list`, `group`, `text`). A hint overrides it.
- `required` covers only unconditional presence rules. Conditional required rules stay in
  `clientRules` with their `effect` and condition.
- `readOnly` and `visible` come only from `FormSchemaOptions.Hints`; validation rules never invent
  UI state.
- Nested validators become `group` fields; collection validators become `list` fields under `items`.
  Paths use `Address.City` and `Contacts[].Email`, matching server error paths.
- `MaxDepth` (default 8) stops recursion and marks the field server-only with
  `reason: "nestedDepth"`. `serverOnly` is true only when every rule on the field is server-only;
  `serverOnlyReasons` lists the distinct reasons.
- Labels are not localized. `label` is the descriptor display name or a caller hint; resolve
  localization in the UI layer.

A small consumer maps the hint to a control; it must still submit to the server:

```js
const inputType = { email: "email", url: "url", tel: "tel", number: "number" };

function renderField(field) {
  const type = inputType[field.input] ?? "text";
  const required = field.required ? " required" : "";
  const readOnly = field.readOnly ? " readonly" : "";
  return `<label>${field.label ?? field.name}
    <input type="${type}" name="${field.path}"${required}${readOnly}>
  </label>`;
}
```

No Blazor adapter is shipped. The document is framework-neutral; bind it to `EditForm`,
`EditContext`, or any component model in the application.

## Serving the payload

```csharp
app.MapGet("/client-rules", (CreateOrderValidator validator) =>
    Results.Text(ClientRulesWriter.WriteToString([validator]), "application/json"));
```

## Conditional rules

Declarative constant comparisons on `[RequiredIf]`, `[RequiredUnless]`, and `[ConditionalRange]`
are emitted as JSON Schema `allOf` entries with `if/then`:

```json
{
  "allOf": [
    {
      "if": {
        "properties": { "Mode": { "const": "Express" } },
        "required": ["Mode"]
      },
      "then": { "required": ["Name"] }
    }
  ]
}
```

The client payload carries the same condition plus an `effect` (`required` or `range`). Rules whose
condition is an opaque C# predicate, an async rule, or a custom/service-dependent rule remain
`serverOnly: true` and include a stable `reason` such as `conditionOpaque`, `asyncRule`,
`serviceDependency`, or `timeDependent`. The server remains authoritative.

## Limits

- The client receives data, not an engine; the server remains authoritative.
- Only declarative constant comparisons are translated. Opaque delegates, async rules, and
  custom/service-dependent rules stay `serverOnly` with a reason code.
- Custom rules remain advisory; nested and collection child validators are composed when the child
  validator exposes a descriptor.
- OpenAPI applies nested constraints through the registered child descriptors. Register the nested
  validator (or use the generated registry) so its component schema is transformed too.
- The server’s validation remains the source of truth.

## Related

- [Metadata](../03-reference/04-metadata.md)
- [Integration packages](../03-reference/05-integration-packages.md)
