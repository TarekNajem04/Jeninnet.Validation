# Jeninnet.Validation.Diagnostics

[![Quality gate](https://sonarcloud.io/api/project_badges/quality_gate?project=jeninnet-validation)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=coverage)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=jeninnet-validation&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=jeninnet-validation)

Optional OpenTelemetry-compatible tracing and metrics for `Jeninnet.Validation`. The core engine
takes one null-check when no sink is installed; the diagnostics package only pays for activity and
measurement work when enabled.

## Requirements

- .NET 10.0 or later.
- C# 15 when consuming the source contracts.

## Installation

```xml
<PackageReference Include="Jeninnet.Validation.Diagnostics" Version="1.0.0-preview.6" />
```

## Register

```csharp
using Jeninnet.Validation.Diagnostics;

services.AddValidationDiagnostics(options =>
{
    options.EnableTracing = true;
    options.EnableMetrics = true;
    options.SamplingProbability = 0.25;
});
```

The package installs an `ActivitySource` and `Meter` named `Jeninnet.Validation` by default. Point
your OpenTelemetry SDK at those names:

```csharp
builder.Services.AddOpenTelemetry()
       .WithTracing(tracing => tracing.AddSource("Jeninnet.Validation"))
       .WithMetrics(metrics => metrics.AddMeter("Jeninnet.Validation"));
```

## Signals

| Signal | Type | Tags |
|---|---|---|
| `Validate` / `ValidateAsync` | Activity | `validation.model_type`, `validation.validator`, `validation.async`, `validation.rule_sets`, `validation.outcome`, `validation.error_count`, `validation.duration_ms` |
| `validation.rule` | Activity event | `validation.rule.kind`, `validation.rule.member`, `validation.rule.outcome`, `validation.rule.duration` |
| `validation.duration` | Histogram (ms) | model type, validator, async, rule sets, outcome, error count |
| `validation.errors` | Counter | same tags; records the error count of failed validations |

Rule-set names and type names are configuration labels. Messages, property values, parameter values,
and custom state never reach tags or rule events, so the signals stay free of user data.

## Options

| Option | Default | Meaning |
|---|---|---|
| `EnableTracing` | `true` | Creates activities when a listener is attached. |
| `EnableMetrics` | `true` | Records the histogram and error counter. |
| `SourceName` | `Jeninnet.Validation` | ActivitySource name. |
| `MeterName` | `Jeninnet.Validation` | Meter name. |
| `Version` | `null` | Optional instrumentation version. |
| `SamplingProbability` | `1.0` | Trace sampling probability; metrics are never sampled. |
| `IncludeRuleSets` | `true` | Adds the rule-set label when one is requested. |
| `EnableRuleTrace` | `false` | Adds one `validation.rule` event per executed, skipped, or short-circuited rule. Requires `EnableTracing`; events are only emitted when an activity is recorded. |

`AddValidationDiagnostics` is explicit. With no call, `ValidationDiagnostics.Sink` is null and the
core allocates nothing. Diagnostics are process-wide; call `ValidationDiagnostics.Sink = null` (or
dispose the sink) when a host shuts down and the process keeps running.

## Rule decision trace

Enable rule tracing when you need to know *which* rule ran, failed, was skipped by a condition, or
was never reached because of cascade/fail-fast:

```csharp
services.AddValidationDiagnostics(options =>
{
    options.EnableRuleTrace = true;
});
```

Each rule produces an activity event named `validation.rule` with a stable rule kind (for example
`NotEmpty`), the code-facing member path, one of `passed`, `failed`, `skipped-condition`, or
`short-circuited`, and a coarse duration bucket (`<1ms`, `<10ms`, `<100ms`, `>=100ms`, or
`not-measured`). Events are ordered like the descriptor: rule sets, conditions, and member groups
are transparent, and one event is emitted per configured rule.

Rule tracing is opt-in and off by default. With no listener or with `EnableRuleTrace = false`, the
engine skips event construction. Traces never include property values, messages, message
parameters, or custom state. A rule that ignores its cancellation token can still run past a
deadline; the trace reports what ran, not a hard deadline guarantee.

## AOT position

**AOT-compatible.** See the [25-package AOT matrix](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/04-operations/02-aot-and-trimming.md#package-matrix).

## Related packages

- [Jeninnet.Validation](https://www.nuget.org/packages/Jeninnet.Validation) — core engine and fluent API.
- [Package map](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/docs/en/appendix/02-package-map.md) — every package and its role.

## License

MIT. See [LICENSE](https://github.com/TarekNajem04/Jeninnet.Validation/blob/main/LICENSE).
