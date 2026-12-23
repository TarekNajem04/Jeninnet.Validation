# Public API baselines

Jeninnet.Validation treats the public surface as a contract. Every packable project under `src/`
commits two files next to its `.csproj`:

| File | Meaning |
|---|---|
| `PublicAPI.Shipped.txt` | The reviewed baseline for APIs that have shipped. |
| `PublicAPI.Unshipped.txt` | The staging area for new APIs that will ship in the next version. |

`Microsoft.CodeAnalysis.PublicApiAnalyzers` compares the compiled public surface with those files.
`RS0016` means a public API is missing from the baseline; `RS0017` means a baseline entry no longer
exists. The repository builds with warnings as errors, so either diagnostic fails the build and
the `api-baselines` CI job.

## Add a public API

1. Add the API to the source.
2. Run `dotnet build` and confirm the `RS0016` diagnostic.
3. Run the sync script. It invokes the analyzer code fix and writes the new entries to
   `PublicAPI.Unshipped.txt`:

   ```powershell
   pwsh scripts/api/sync-public-api.ps1
   ```

   In an IDE, the equivalent action is the **Declare public API** code fix (fix all in project or
   solution).
4. Review the diff. Commit the source and the `PublicAPI.Unshipped.txt` change together.
5. Keep the entry in `Unshipped` until the release is cut. At release time, promote every reviewed
   entry:

   ```powershell
   pwsh scripts/api/sync-public-api.ps1 -Promote
   ```

## Remove or change a public API

- Removing a member or changing its signature makes the stale baseline entry fail with `RS0017`.
- A breaking change is allowed only in a major version. Before removal, mark the member
  `[Obsolete("Use X instead.", error: false)]` for at least one minor release, keep the behavior,
  and add a migration note. Exception: before `1.0.0` nothing has shipped, so delete the member
  and its baseline entry outright instead of marking it `[Obsolete]`.
- When the removal is intentional, delete the stale entry from `Shipped` or `Unshipped` in the same
  change, update the changelog, and explain the migration path in the pull request.
- Never delete a baseline entry to silence an accidental change. If the change is not intended,
  revert the source change instead.

## Razor and Blazor components

`dotnet format` cannot apply `RS0016` fixes that map to a `.razor` file; the diagnostic points at
generated code and the code fix has no C# document to edit. Maintain
`src/Jeninnet.Validation.Blazor/PublicAPI.Shipped.txt` manually:

- The build lists the missing members by name.
- The generated `BuildRenderTree` is inside a `#nullable disable` region, so its baseline entry
  starts with `~` (the analyzer's oblivious marker).
- `RS0041` is suppressed in the Blazor project with a comment; the generated member is tracked with
  the `~` entry instead.

## Verify locally

```powershell
pwsh scripts/api/check-public-api-baselines.ps1
pwsh scripts/api/test-public-api-gate.ps1
pwsh scripts/api/compare-public-api.ps1
pwsh scripts/api/test-api-diff-gate.ps1
dotnet build Jeninnet.Validation.slnx
```

`check-public-api-baselines.ps1` checks file presence, encoding, line endings, the `#nullable
enable` header, duplicates, and the analyzer wiring. `test-public-api-gate.ps1` creates a throwaway
project and proves the four transitions: clean baseline, `RS0016` for a new API, success after
recording it in `Unshipped`, and `RS0017` for a removed API.

## Diff against a release tag

`compare-public-api.ps1` reads every packable project's committed baseline files, including the
per-TFM `PublicAPI.*.<tfm>.txt` files, and compares the working tree with a release tag:

```powershell
pwsh scripts/api/compare-public-api.ps1 -BaselineRef v1.0.0-preview.2
```

It writes `artifacts/api-diff/<version>/api-diff.md` and `api-diff.json`. The report covers all 28
packable projects and both TFMs for the 27 dual-target packages; the analyzer is reported only on
`netstandard2.0`.

The gate fails when any added, removed, or changed public API entry lacks an explicit approval in
`api-diff-approvals.json`. Removals and signature changes are marked breaking. An approval entry
matches `package`, `tfm`, `kind`, and the exact `signature` (for a changed signature, the new
signature; an optional `previousSignature` narrows it further):

```json
{
  "schemaVersion": 1,
  "baselineRef": "v1.0.0-preview.2",
  "targetVersion": "1.0.0-preview.5",
  "approvals": [
    {
      "package": "Jeninnet.Validation.DataAnnotations",
      "tfm": "net11.0",
      "kind": "added",
      "signature": "override ... -> System.Threading.Tasks.Task<...>!",
      "reason": "preview feature async DataAnnotations bridge approved in the preview.3 re-cut.",
      "approvedBy": "Maintainer",
      "approvedOn": "2026-11-24"
    }
  ]
}
```

To prove the gate fails closed, run the negative test. It temporarily removes one shipped member,
expects exit code `1`, verifies the report names a `removed` change, and restores the file bytes:

```powershell
pwsh scripts/api/test-api-diff-gate.ps1
```

## Binary surface diff against published packages

`compare-public-api.ps1` compares source baselines; `compare-binary-api.ps1` compares the compiled
surface of the packed packages with the packages published for a baseline tag:

```powershell
pwsh scripts/api/compare-binary-api.ps1 -PackagesPath artifacts/packages
pwsh scripts/api/compare-binary-api.ps1 -BaselineTag v1.0.0-preview.4
```

It opens every managed assembly under `lib/`, `ref/`, and `analyzers/dotnet/cs/` inside each
`.nupkg` with `System.Reflection.Metadata` (the extractor lives in `BinarySurface.cs`; no extra
dependency) and records the public and protected contract per package and target framework: types
with their base types, interfaces, and constraints, plus fields, methods, properties, and events
with full parameter signatures. Assemblies under `tools/` are not part of the library surface and
are not compared; a package with no library surface is reported as a note.

The baseline is derived from artifacts, never hand-written: when `-BaselinePackagesPath` is not
given, the packages are downloaded from the NuGet flat container into
`artifacts/api-binary/baseline/<version>/` and cached there for later runs.

- Removed entries and changed signatures fail the gate: a compiled consumer of the baseline would
  break.
- Added entries are reported separately and do not fail the gate.
- The report is written to `artifacts/api-binary-diff/<version>/binary-api-diff.{md,json}` together
  with the full baseline and current surface dumps under `surfaces/`.

At release time, refresh the baseline by moving the `-BaselineTag` default (and the value the
release runner passes) to the tag that was just published.

To prove the gate fails closed, run the negative test. It compiles two fixture assemblies that
differ by one public member, packs them, expects a `removed` change with exit code `1`, and also
proves that identical packages pass:

```powershell
pwsh scripts/api/test-binary-api-gate.ps1
```

## Add a new packable project

1. Create `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` with `#nullable enable` as the first
   line.
2. Run `pwsh scripts/api/sync-public-api.ps1` to populate `Unshipped`, review it, and promote it to
   `Shipped` only when the surface is intentional.
3. Add the project to `docs/docfx.json`; the architecture test and the API-reference check fail if a
   packable project is missing.
4. Update the package count in `README.md` and `ROADMAP.md` when the release package set changes.
5. Run the full build, tests, and documentation checks listed in `CONTRIBUTING.md`.

## File conventions

- UTF-8 without BOM, LF line endings, and a final newline.
- `#nullable enable` as the first line.
- One API per line, sorted with `StringComparer.Ordinal`, with no duplicate entries across
  `Shipped` and `Unshipped`.
- Do not hand-format entries unless the build confirms the exact text. The analyzer's display format
  includes modifiers, fully qualified types, default values, nullability markers (`?`/`!`), and the
  `~` oblivious marker.

## Related

- [Compatibility and versions](../../docs/en/03-reference/06-compatibility-and-versions.md)
- [API reference](../../docs/en/03-reference/08-api-reference.md)
- [Contributing](../../CONTRIBUTING.md)
- [Scripts overview](../README.md)
