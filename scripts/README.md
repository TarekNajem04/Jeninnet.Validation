# Repository scripts

PowerShell tooling for repository maintenance. Each script is preview-first unless its README says otherwise, and each folder documents its own parameters, configuration, and outputs.

| Script | Purpose | Documentation |
|----|----|----|
| `scripts/common` | Shared banner, repository-root, configuration, and summary helpers | [README](common/README.md) |
| `scripts/clean` | Removes generated files and directories, including docs/API output and IDE caches | [README](clean/README.md) |
| `scripts/coverage` | Runs tests with XPlat Code Coverage and generates an HTML report | [README](coverage/README.md) |
| `scripts/format` | Applies and verifies .NET formatting | [README](format/README.md) |
| `scripts/sonar` | Runs the SonarScanner preview used by CI | [README](sonar/README.md) |
| `scripts/release` | Runs the full release gate and writes a Markdown/JSON report | [README](release/README.md) |
| `scripts/client` | Generates and checks the single-sourced client-rule support list | [README](client/README.md) |
| `scripts/badges` | Generates the repository README badges | `generate.ps1` |
| `scripts/assets` | Generates the brand icon master and the 128×128 NuGet package icon | `generate-icon.ps1` |
| `scripts/quality` | Verifies source headers, the explicit AOT/trim support matrix, analyzer fix coverage, localization review status, and deterministic validation contract fingerprints | `check-source-headers.ps1`, `check-aot-support-matrix.ps1`, `check-analyzer-fix-coverage.ps1`, `check-localization-review-status.ps1`, `check-contract-fingerprints.ps1` |
| `scripts/docs` | Verifies documentation links, README project/count/state claims, cross-file consistency of counts, versions, tables, and page reachability, generated API coverage, Arabic text, and generates/checks the diagnostic gallery | `check-doc-links.ps1`, `check-readme-claims.ps1`, `check-doc-consistency.ps1`, `check-api-reference.ps1`, `check-arabic-text.ps1`, `generate-diagnostic-gallery.ps1` |
| `scripts/api` | Checks public-API baselines, diffs the source and binary surfaces against release packages and tags, proves the RS0016/RS0017 gate, and syncs Unshipped/Shipped entries | [README](api/README.md) |
| `scripts/package` | Verifies package contents, dependency/asset/size budgets, and the consumer smoke test | [README](package/README.md) |
| `scripts/localization` | Checks the message-key catalog (constants vs packs), with an allow-list and a deterministic report | [README](localization/README.md) |

The documentation scripts are part of the documentation gate:

```powershell
pwsh scripts/docs/check-doc-links.ps1
pwsh scripts/docs/check-readme-claims.ps1
pwsh scripts/docs/check-doc-consistency.ps1
pwsh scripts/docs/check-api-reference.ps1
pwsh scripts/docs/generate-diagnostic-gallery.ps1 -Check
```

The diagnostic gallery generator reads
`docs/en/03-reference/09-diagnostic-gallery/diagnostics.json`, cross-checks IDs, titles,
severities, and fix availability against the analyzer descriptors and code-fix providers, and
writes one page per diagnostic. `-Check` compares the bytes and is part of the local release gate
and the documentation workflow.

The API coverage check (`check-api-reference.ps1`) runs after DocFX metadata generation
(`dotnet docfx metadata docs/docfx.json`) and verifies that at least one public type from every
packable assembly appears in the generated manifest. The DocFX configuration (`docs/docfx.json`)
and the per-project `PublicAPI.Shipped.txt`/`PublicAPI.Unshipped.txt` baselines are committed; the
generated `docs/api` and `docs/_site` folders are ignored.

`check-readme-claims.ps1` enforces two rules: every backticked `Jeninnet.Validation.*` name in `README.md` must resolve to a project under `src/`, `integrations/`, `samples/`, `tests/`, or `consumers/`; and the "N packable projects" claim must match the number of `src/` projects that declare `<IsPackable>true</IsPackable>`.

`check-doc-consistency.ps1` cross-checks statements that no single file can verify: the package
map must table every packable `src` project and nothing else, the release README gate table must
list exactly the gates `run-release-gates.ps1` defines, the packable/dual-target/host-scenario
counts stated across the README, CONTRIBUTING, and the scripts READMEs must equal the counts
computed from the tree, every current-state `1.0.0-preview.N` stamp must equal the `<Version>` in
`Directory.Build.props` (historical records and `v`-prefixed tag references are exempt), and every
`docs/en` page must be listed in `docs/toc.yml` or linked from another document.
`test-doc-consistency-gate.ps1` proves the gate with five negative mutations against disposable
fixture repositories.

The coverage and formatting scripts are documented in their folders. They are not required to build the library unless you are reproducing the CI checks locally.

## Related documentation

- [Repository README](../README.md)
- [Documentation contribution guide](../docs/CONTRIBUTING.md)
- [Coverage tool](coverage/README.md)
- [Format tool](format/README.md)
- [Sonar preview](sonar/README.md)

## License

MIT — see [`LICENSE`](../LICENSE).
