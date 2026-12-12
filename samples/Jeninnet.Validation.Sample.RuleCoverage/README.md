# Rule Coverage Sample

A fixture set for `jeninnet coverage`. It is **not** a .NET project: it contains the two inputs the
command consumes, so the report can be reproduced without a build.

- `client-rules.json` — the descriptor export produced by `ClientRulesWriter.WriteToString(...)`.
- `trx/sample.trx` — a standard VSTest TRX file (`dotnet test --logger trx`).

## Run

```bash
dotnet run --project src/Jeninnet.Validation.Migration -- coverage \
  --rules samples/Jeninnet.Validation.Sample.RuleCoverage/client-rules.json \
  --trx samples/Jeninnet.Validation.Sample.RuleCoverage/trx
```

Expected result:

- `Email` is **covered** — the test name contains the member and the rule kind.
- `Name` is **member-only** — a test names the member but not `NotEmpty`.
- `Age` is **uncovered** — no test names the member.
- 2/3 rules exercised (66.67%). Add `--fail-under 100` to fail until the gap is closed or ignored.

## Mapping convention

An executed test (passed or failed) covers a rule when its class or method name contains the
validator/model name and the member name. Rule-level coverage additionally requires the rule kind in
the test name. Names are compared word-by-word and case-insensitively; `String`/`Property` prefixes
are ignored for rule kinds.

Tests that do not name the member cannot be mapped automatically. Record intentional gaps in an
ignore file:

```text
# validator|member|rule
*|Age|*
```

```bash
dotnet run --project src/Jeninnet.Validation.Migration -- coverage \
  --rules samples/Jeninnet.Validation.Sample.RuleCoverage/client-rules.json \
  --trx samples/Jeninnet.Validation.Sample.RuleCoverage/trx \
  --ignore coverage.ignore --fail-under 100
```

## Related

- [Coverage and quality](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/04-operations/03-coverage-and-quality.md)
- [Migration tool](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/src/Jeninnet.Validation.Migration/README.md)
