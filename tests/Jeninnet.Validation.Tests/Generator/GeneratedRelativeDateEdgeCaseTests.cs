//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers the relative-date rules beyond the happy path: <see cref="DateTimeOffset"/> offsets,
/// <see cref="DateOnly"/> with <c>IncludeToday</c>, nullable members, the system
/// <see cref="TimeProvider"/> fallback, and the diagnostic for an unsupported member type.
/// </summary>
[TestClass]
public sealed class GeneratedRelativeDateEdgeCaseTests {
    private static readonly DateTimeOffset _fixedNow = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    private const string SOURCE = """
        using System.IO;
        using Jeninnet.Validation.Files;
        using Jeninnet.Validation.Formats;
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using Jeninnet.Validation;
        using Jeninnet.Validation.Abstractions;
        using Jeninnet.Validation.Attributes;
        using Jeninnet.Validation.Core;
        using Jeninnet.Validation.Fluent;
        using Jeninnet.Validation.Metadata;
        using Jeninnet.Validation.Rules;
        using Jeninnet.Validation.Sanitization;

        namespace RelativeDateEdges;

        [Validate("RelativeDateEdges")]
        public sealed class Timeline {
            [FutureDate]
            public DateTimeOffset StartsAt { get; set; }

            [PastDate(IncludeToday = true)]
            public DateOnly ClosedOn { get; set; }

            [FutureDate]
            public DateTime? OptionalAt { get; set; }

            [PastDate]
            public DateTimeOffset? EndedAt { get; set; }
        }
        """;

    [TestMethod]
    public void FutureDate_DateTimeOffset_ComparesInstantsAcrossOffsets() {
        var generated = BuildGenerated();

        // 14:00+02:00 is 12:00:01Z, one second after the fixed "now".
        generated.Set("StartsAt", new DateTimeOffset(2026, 6, 15, 14, 0, 1, TimeSpan.FromHours(2)));
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "StartsAt");

        // 13:59:59+02:00 is 11:59:59Z, one second before the fixed "now".
        generated.Set("StartsAt", new DateTimeOffset(2026, 6, 15, 13, 59, 59, TimeSpan.FromHours(2)));
        ValidationAssert.HasError(generated.Validate(_fixedNow), "StartsAt");
    }

    [TestMethod]
    public void PastDate_DateOnly_IncludeTodayAcceptsTodayOnly() {
        var generated = BuildGenerated();
        var today = DateOnly.FromDateTime(_fixedNow.UtcDateTime);

        generated.Set("ClosedOn", today);
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "ClosedOn");

        generated.Set("ClosedOn", today.AddDays(-1));
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "ClosedOn");

        generated.Set("ClosedOn", today.AddDays(1));
        ValidationAssert.HasError(generated.Validate(_fixedNow), "ClosedOn");
    }

    [TestMethod]
    public void NullableMembers_PassWhenNullAndRejectTheWrongDirection() {
        var generated = BuildGenerated();

        generated.Set("OptionalAt", null);
        generated.Set("EndedAt", null);
        var missing = generated.Validate(_fixedNow);
        ValidationAssert.NoErrorFor(missing, "OptionalAt");
        ValidationAssert.NoErrorFor(missing, "EndedAt");

        generated.Set("OptionalAt", _fixedNow.UtcDateTime.AddDays(-1));
        generated.Set("EndedAt", _fixedNow.AddDays(1));
        var wrong = generated.Validate(_fixedNow);
        ValidationAssert.HasError(wrong, "OptionalAt");
        ValidationAssert.HasError(wrong, "EndedAt");
    }

    [TestMethod]
    public void RelativeDate_WithoutAServiceProvider_UsesTheSystemTimeProvider() {
        var generated = BuildGenerated();
        var utcNow = DateTime.UtcNow;

        generated.Set("StartsAt", DateTimeOffset.UtcNow.AddDays(2));
        generated.Set("ClosedOn", DateOnly.FromDateTime(utcNow));
        generated.Set("OptionalAt", utcNow.AddDays(2));
        generated.Set("EndedAt", new DateTimeOffset(utcNow).AddDays(-2));
        ValidationAssert.IsValid(generated.ValidateWithoutOptions());

        generated.Set("OptionalAt", utcNow.AddDays(-2));
        generated.Set("EndedAt", new DateTimeOffset(utcNow).AddDays(2));
        var wrong = generated.ValidateWithoutOptions();
        ValidationAssert.HasError(wrong, "OptionalAt");
        ValidationAssert.HasError(wrong, "EndedAt");
    }

    [TestMethod]
    public void UnsupportedMemberType_ReportsVal0032IncludingTimeSpan() {
        const string source = """
            using System.IO;
            using Jeninnet.Validation.Files;
            using Jeninnet.Validation.Formats;
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using Jeninnet.Validation;
            using Jeninnet.Validation.Abstractions;
            using Jeninnet.Validation.Attributes;
            using Jeninnet.Validation.Core;
            using Jeninnet.Validation.Fluent;
            using Jeninnet.Validation.Metadata;
            using Jeninnet.Validation.Rules;
            using Jeninnet.Validation.Sanitization;

            namespace RelativeDateEdges;

            [Validate]
            public sealed class BrokenTimeline {
                [FutureDate]
                public TimeSpan Duration { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0032").Should().Be(1));
    }

    private static (IEnumerable<SyntaxTree> Trees, IReadOnlyList<Diagnostic> Diagnostics) RunGenerator(string source) {
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return (result.GeneratedTrees, [.. result.Diagnostics]);
    }

    private static GeneratedTimeline BuildGenerated() {
        var compilation = CreateCompilation(SOURCE);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();
        var errors = result.Diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToList();

        MSTestAssertions.That(() => errors.Should().BeEmpty(
            string.Join(Environment.NewLine, errors)));

        using var stream = new MemoryStream();
        var emit = compilation.AddSyntaxTrees(result.GeneratedTrees).Emit(stream);
        var problems = emit.Diagnostics.Where(static diagnostic =>
            diagnostic.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error).ToList();

        MSTestAssertions.That(() => problems.Should().BeEmpty(
            string.Join(Environment.NewLine, problems)));

        var assembly = Assembly.Load(stream.ToArray());
        var modelType = assembly.GetType("RelativeDateEdges.Timeline", throwOnError: true)!;
        var validatorType = assembly.GetType("RelativeDateEdges.TimelineValidator", throwOnError: true)!;

        return new GeneratedTimeline(modelType, validatorType, Activator.CreateInstance(validatorType)!);
    }

    private static CSharpCompilation CreateCompilation(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            $"RelativeDateEdgeAssembly_{Guid.NewGuid():N}",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FixedServiceProvider(object service) : IServiceProvider {
        public object? GetService(Type serviceType) =>
            serviceType == typeof(TimeProvider) ? service : null;
    }

    private sealed class GeneratedTimeline(Type modelType, Type validatorType, object validator) {
        private readonly object _model = Activator.CreateInstance(modelType)!;

        public void Set(string property, object? value) =>
            modelType.GetProperty(property)!.SetValue(_model, value);

        public ValidationResult Validate(DateTimeOffset now) =>
            (ValidationResult)validatorType
                .GetMethod("Validate", [modelType, typeof(ValidationCallOptions)])!
                .Invoke(validator, [
                    _model,
                    new ValidationCallOptions { ServiceProvider = new FixedServiceProvider(new FixedTimeProvider(now)) }
                ])!;

        public ValidationResult ValidateWithoutOptions() =>
            (ValidationResult)validatorType.GetMethod("Validate", [modelType])!.Invoke(validator, [_model])!;
    }
}
