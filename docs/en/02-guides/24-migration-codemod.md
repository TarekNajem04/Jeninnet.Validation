# Migration Codemod

The `Jeninnet.Validation.Migration` tool moves existing validator code onto `Validator<T>` and
Jeninnet attributes. It matches source API names syntactically; it does not resolve project
references or remove old package dependencies. Every rewrite is idempotent: running `apply` a
second time changes nothing.

## Install and inspect

```bash
dotnet tool install --global Jeninnet.Validation.Migration --version 1.0.0-preview.4
jeninnet migrate analyze ./src --format markdown --output migration-report.md
```

`analyze` always exits `0`. The report lists converted items, items that need review, and a
readiness score. It includes the file and line for every finding.

## Safe conversions

The codemod converts these patterns:

- `AbstractValidator<T>` → `Validator<T>` with rules moved into `Configure(ValidatorRuleBuilder<T>)`.
- A single-argument `RuleFor(x => x.Member)` gains the explicit member name Jeninnet requires.
- A validator constructor that only builds rules becomes `Configure`. A constructor with injected
  dependencies keeps its assignments; rule statements move to `Configure` when they do not capture
  constructor-local state.
- `.WithErrorCode(` → `.WithCode(`.
- `[Required]` → `[NotNull]` with a review note. Use `[NotEmpty]` when empty strings must fail.
- Simple `[StringLength]`, `[EmailAddress]`, and `[Range]` attributes map to `[MaximumLength]`,
  `[Email]`, and `[InclusiveBetween]`. Multiple attributes in one list convert together.
- Explicit `RuleSet("Name", () => { ... })` bodies become `builder.RuleSet("Name", rules => { ... })`,
  with each inner rule using the rule-set builder.

Anything else stays untouched with a `// TODO(Jeninnet):` marker and a report entry. In particular,
`Custom(`, `Transform(`, complex selectors, constructor initializers, and malformed rule sets are
reported rather than guessed. Resolve each marker by hand, then remove it.

## Apply

```bash
jeninnet migrate apply ./src --dry-run   # print changes; write nothing
jeninnet migrate apply ./src             # rewrite files in place
jeninnet migrate apply ./src --check     # exit 1 when files would change; write nothing
```

After rewriting, review the diff, remove the old validation package references, and remove any
unused `using` directives. The tool never edits project files or package references.

## CI gate

Use `analyze --check` on source that has not yet been rewritten to fail a build while conversions or
review items remain:

```bash
jeninnet migrate analyze ./src --check
```

It exits `1` when files would change or the tool reports a finding, and `0` otherwise. A common
sequence is to run this check before migration, run `apply` locally, resolve every TODO, and commit
the migrated source. After `apply`, existing `TODO(Jeninnet)` markers suppress repeat findings, so
the check is not a replacement for reviewing and removing those markers. `analyze` without
`--check` remains informational and exits `0`.

## Rule suggestions

`jeninnet suggest` infers deterministic, review-required rule candidates from JSON samples. It never
modifies existing source and never applies suggestions automatically.

```bash
jeninnet suggest --samples samples.json --type User --format csharp
jeninnet suggest --samples samples.json --type User --format markdown --output suggest-report.md
jeninnet suggest --samples samples.json --check
```

Input is a JSON object or array of objects. The tool inspects observed property presence,
nullability, string length, numeric ranges, email/GUID-like strings, and nested object/array
shapes. Every emitted rule is annotated with a `// TODO(Jeninnet): review suggested rule - ...`
marker and should be reviewed before use. The tool makes no network or LLM calls.

## Related

- [Fluent authoring](01-fluent-authoring.md)
- [Attribute authoring](02-attribute-authoring.md)
- [Rule sets and cascade](04-rule-sets-and-cascade.md)
