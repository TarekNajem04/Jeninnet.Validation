# Jeninnet.Validation.ArchitectureTests

Structural tests that protect repository-wide rules: package layout, public API baselines,
release-notes completeness, and the centralized target-framework policy.

```bash
dotnet test tests/Jeninnet.Validation.ArchitectureTests/Jeninnet.Validation.ArchitectureTests.csproj -c Release
```

Tests use only this repository's assertion helpers (`Jeninnet.Assertions`).
