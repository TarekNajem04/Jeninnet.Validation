# Jeninnet.Validation.Benchmarks

Performance measurements for the validation hot path, built on BenchmarkDotNet. The benchmarks
measure allocation and throughput of the core scenarios so performance claims (including the
zero-allocation hot path) are reproducible instead of anecdotal.

## Run

Benchmarks are long-running by design; run a single benchmark class while iterating:

```bash
dotnet run --project src/Jeninnet.Validation.Benchmarks -c Release
```
