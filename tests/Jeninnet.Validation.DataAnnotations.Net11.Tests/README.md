# Jeninnet.Validation.DataAnnotations.Net11.Tests

Tests for the .NET 11 DataAnnotations additions: the asynchronous validation bridge
(`ValidateObjectAsync` and async attributes) that only exists in the `net11.0` assets.

```bash
dotnet test tests/Jeninnet.Validation.DataAnnotations.Net11.Tests/Jeninnet.Validation.DataAnnotations.Net11.Tests.csproj -c Release
```

Tests use only this repository's assertion helpers (`Jeninnet.Assertions`).
