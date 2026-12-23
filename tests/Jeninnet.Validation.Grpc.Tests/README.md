# Jeninnet.Validation.Grpc.Tests

Tests for the gRPC integration: request validation in the server interceptor and error mapping
to status codes.

```bash
dotnet test tests/Jeninnet.Validation.Grpc.Tests/Jeninnet.Validation.Grpc.Tests.csproj -c Release
```

Tests use only this repository's assertion helpers (`Jeninnet.Assertions`).
