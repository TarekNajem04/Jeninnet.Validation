# Jeninnet.Validation.Migration

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

Migration assistant and diagnostics tool for `Jeninnet.Validation`. It scans C# sources for
supported validator and attribute patterns, reports what converts cleanly and what needs a human,
applies safe idempotent codemods, and can suggest a review-required validator skeleton from JSON
samples. It also provides read-only project diagnostics (`doctor`) and rule-to-test coverage
reporting (`coverage`). Anything it does not understand is left untouched with an explicit
`// TODO(Jeninnet):` marker and a report entry — never a silent semantic change.

## Requirements

- .NET 10.0 or later.
- C# 15 when consuming the source contracts.

## Installation

```bash
dotnet tool install --global Jeninnet.Validation.Migration --version 1.0.0-preview.6
```

## Analyze

```bash
jeninnet migrate analyze ./src --format markdown --output migration-report.md
jeninnet migrate analyze ./src --format json --output migration-report.json
```

The report lists convertible validators and rules, attributes that convert with review notes,
unsupported patterns, and follow-ups (for example removing replaced validation package references).
It also prints a **migration readiness score** — the share of findings the codemod can apply
without human review — and how many files are fully convertible. `analyze` always exits `0`; add
`--check` to fail when any item is still pending (CI gate).

## Apply

```bash
jeninnet migrate apply ./src --dry-run   # prints what would change, writes nothing
jeninnet migrate apply ./src             # rewrites files in place
jeninnet migrate apply ./src --check     # exits 1 when files would change, writes nothing
```

Safe conversions include the source validator base class → `Validator<T>` with `Configure`,
single-argument `RuleFor(x => x.Name)` → `RuleFor(x => x.Name, nameof(T.Name))`, constructor-only
validators → `Configure` (including constructors with injected dependencies whose rules do not
capture constructor-local state), `.WithErrorCode(` → `.WithCode(`, `RuleSet(...)` bodies →
`builder.RuleSet(...)`, and simple `[Required]`, `[StringLength]`, `[EmailAddress]`, and `[Range]`
attributes → Jeninnet equivalents with review TODOs.

`Custom(`, `Transform(`, complex selectors, constructor initializers, and other unknown patterns
are left in place with a `// TODO(Jeninnet):` marker and a report entry. Running `apply` twice
changes nothing the second time.

## Suggest

```bash
jeninnet suggest --samples samples.json --type User --format csharp
jeninnet suggest --samples samples.json --type User --format markdown --output suggest-report.md
jeninnet suggest --samples samples.json --type User --format json --output suggest-report.json
jeninnet suggest --samples samples.json --check
```

`suggest` reads a JSON object or array of objects and emits **deterministic, review-required**
rule suggestions. It never modifies existing source files and never applies suggestions
automatically. The C# output is a `Validator<T>` skeleton where every suggestion is annotated with a
`// TODO(Jeninnet): review suggested rule - ...` marker.

Heuristics are conservative: presence/nullability, non-empty strings, maximum observed string
length, observed numeric ranges, email/GUID-like strings, and nested object/array review
placeholders. The tool does not infer business rules, authorization, uniqueness, or cross-field
constraints.

## Doctor

```bash
jeninnet doctor ./src
jeninnet doctor ./src --json
jeninnet doctor ./src --strict
```

`doctor` is a read-only, offline project diagnostic. It inspects the project file and source text
and reports:

- target frameworks outside `net10.0`/`net11.0`;
- missing `Jeninnet.Validation*` references, mixed package versions, and core/analyzer version
  drift;
- the analyzer/source-generator package when `[Validate]` is used;
- missing `AddValidation`-style DI registration;
- localization packages without localization registration;
- `PublishAot`/`IsAotCompatible` without the analyzer package;
- projects that reference the packages but contain no `[Validate]` model or `Validator<T>`.

The checks are heuristic by design: the command never builds, modifies, or restores the project and
never calls the network. `--json` emits a stable machine-readable report; `--strict` also returns a
non-zero exit code for warnings. The command exits `2` for usage errors and `1` for blocking
findings.

## Coverage

```bash
jeninnet coverage --rules client-rules.json --trx TestResults
jeninnet coverage --rules client-rules.json --trx TestResults --json
jeninnet coverage --rules client-rules.json --trx TestResults --fail-under 90
```

`coverage` maps the descriptor export (`ClientRulesWriter.WriteToString(...)`) to standard VSTest
TRX results and reports rules with no covering test. The mapping is convention-based: an executed
test (passed or failed) covers a rule when its class or method name contains the validator/model
name and the member name; rule-level coverage also requires the rule kind in the test name. Skipped
and inconclusive tests do not count.

- `--rules` accepts the client-rules JSON payload.
- `--trx` accepts one `.trx` file or a directory searched recursively.
- `--ignore` accepts a file of `validator|member|rule` patterns (`*` is a wildcard); ignored rules
  are excluded from the totals.
- `--fail-under` opts into a CI threshold; the command exits `1` below it.
- `--json` emits a deterministic machine-readable report.

The report is a gap finder, not proof that an assertion is meaningful. Tests that do not name the
member or rule cannot be mapped automatically; see the
[coverage sample](https://github.com/TarekNajem04/Jeninnet.Validation/tree/main/samples/Jeninnet.Validation.Sample.RuleCoverage).

## Messages

```bash
jeninnet messages extract --source ValidationMessageKeys.cs --output keys.json
jeninnet messages validate --resources Resources --keys keys.json
jeninnet messages diff --left en.json --right fr.json
```

- `extract` reads the public `const string` keys from `ValidationMessageKeys.cs` and writes an
  ordinal-sorted JSON key list (or `--format text`).
- `validate` checks every `Resources/*.json` pack for duplicate keys, malformed JSON, empty or
  non-string values, missing/extra keys, and placeholder drift against the canonical culture.
  `--warnings` prints untranslated values; `--strict` also fails on them.
- `diff` compares two packs and reports missing/extra keys plus placeholder drift.
- `--json` produces deterministic CI-friendly output. The command never rewrites a pack.

No compile-time diagnostic is added: custom message keys are valid and the packs are data files.
The CLI plus the existing localization scripts are the authoring gates.

## CI gate

Run `jeninnet migrate analyze ./src --check` on source that has not yet been rewritten. It exits
`1` while files would change or the tool reports a finding, and `0` otherwise; plain `analyze`
remains informational and exits `0`. After `apply`, existing `TODO(Jeninnet)` markers suppress
repeat findings, so resolve those markers during review rather than relying only on the check.
`jeninnet suggest --check` exits `1` when suggestions require review.

See the [migration codemod guide](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/02-guides/24-migration-codemod.md)
for the full conversion list and recommended workflow.

## Exit codes

- `0` — success, or (without `--check`) nothing left to report as failure.
- `1` — with `--check`, files would change or review items remain; also I/O and input errors.
- `2` — usage error (unknown command, missing path, bad flag).

## Scope

Attribute-driven and fluent validators, constructor-based rules, explicit rule sets, and the
listed DataAnnotations attributes. The tool matches source API names syntactically and says so in
the report; it does not resolve project references. Runtime shims are out of scope: migrate the
code, then delete the old dependency.

`suggest` uses local JSON sample inspection only. It makes no network or LLM calls.

## AOT position

**Unsupported (build-time only).** See the [27-package AOT matrix](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/04-operations/02-aot-and-trimming.md#package-matrix).

## Related packages

- [Jeninnet.Validation](https://www.nuget.org/packages/Jeninnet.Validation) — core engine and fluent API.
- [Package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md) — every package and its role.

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).