# Jeninnet.Validation.Tests

The main test suite for the core engine: fluent authoring, execution, rule packs, localization,
generated-validator parity, and the allocation/concurrency contracts.

```bash
dotnet test tests/Jeninnet.Validation.Tests/Jeninnet.Validation.Tests.csproj -c Release
```

Tests use only this repository's assertion helpers (`Jeninnet.Assertions`).
