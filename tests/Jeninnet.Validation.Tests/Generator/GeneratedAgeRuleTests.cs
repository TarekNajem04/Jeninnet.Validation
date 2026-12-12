//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers generated <c>[MinimumAge]</c>/<c>[MaximumAge]</c> rules: TimeProvider resolution,
/// IncludeToday, nullable members, descriptors/client classification, and diagnostics.
/// </summary>
[TestClass]
public sealed class GeneratedAgeRuleTests {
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
        using Jeninnet.Validation.Core;
        using Jeninnet.Validation.Fluent;
        using Jeninnet.Validation.Metadata;
        using Jeninnet.Validation.Rules;
        using Jeninnet.Validation.Sanitization;
        using Jeninnet.Validation.Attributes;

        namespace AgeModels;

        [Validate("AgeModels")]
        public sealed class Person {
            [MinimumAge(18)]
            public DateOnly BirthDate { get; set; }

            [MinimumAge(21, IncludeToday = false)]
            public DateTime? DriverSince { get; set; }

            [MaximumAge(65)]
            public DateTimeOffset? RetiredOn { get; set; }
        }
        """;

    [TestMethod]
    public void GeneratedAgeRules_UseTheContextTimeProviderAndHonorIncludeToday() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("BirthDate", new DateOnly(2008, 6, 15));
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "BirthDate");

        generated.Set("BirthDate", new DateOnly(2008, 6, 16));
        ValidationAssert.HasError(generated.Validate(_fixedNow), "BirthDate");

        generated.Set("DriverSince", new DateTime(2005, 6, 15, 0, 0, 0, DateTimeKind.Utc));
        ValidationAssert.HasError(generated.Validate(_fixedNow), "DriverSince");

        generated.Set("DriverSince", new DateTime(2005, 6, 14, 0, 0, 0, DateTimeKind.Utc));
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "DriverSince");

        generated.Set("RetiredOn", new DateTimeOffset(1960, 6, 15, 0, 0, 0, TimeSpan.Zero));
        ValidationAssert.HasError(generated.Validate(_fixedNow), "RetiredOn");

        generated.Set("RetiredOn", new DateTimeOffset(1961, 6, 15, 0, 0, 0, TimeSpan.Zero));
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "RetiredOn");

        generated.Set("DriverSince", null);
        generated.Set("RetiredOn", null);
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "DriverSince");
        ValidationAssert.NoErrorFor(generated.Validate(_fixedNow), "RetiredOn");
    }

    [TestMethod]
    public void DescriptorAndClientRules_MarkDynamicAgeRulesServerOnly() {
        var generated = BuildGenerated(SOURCE);
        var descriptor = generated.Describe();

        MSTestAssertions.That(() => descriptor.RulesForMember("BirthDate").Single().Kind.Should().Be("MinimumAge"));
        MSTestAssertions.That(() => descriptor.RulesForMember("RetiredOn").Single().Kind.Should().Be("MaximumAge"));

        var json = ClientRulesWriter.WriteToString([descriptor]);
        MSTestAssertions.That(() => json.Should().Contain("\"rule\": \"MinimumAge\""));
        MSTestAssertions.That(() => json.Should().Contain("\"serverOnly\": true"));
        MSTestAssertions.That(() => json.Should().Contain("\"reason\": \"timeDependent\""));
    }

    [TestMethod]
    public void GeneratedSource_EmitsAgeRules() {
        var run = RunGenerator(SOURCE);
        var text = string.Join(Environment.NewLine, run.GeneratedTrees.Select(static tree => tree.ToString()));

        MSTestAssertions.That(() => text.Should().Contain("MinimumAgeRule"));
        MSTestAssertions.That(() => text.Should().Contain("MaximumAgeRule"));
    }

    [TestMethod]
    public void UnsupportedMemberType_ProducesVAL0032() {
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

            namespace AgeModels;

            [Validate]
            public sealed class BrokenPerson {
                [MinimumAge(18)]
                public string? BirthDate { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Any(static diagnostic => diagnostic.Id == "VAL0032").Should().BeTrue());
    }

    [TestMethod]
    public void NegativeYears_ProducesVAL0037() {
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

            namespace AgeModels;

            [Validate]
            public sealed class BrokenPerson {
                [MaximumAge(-1)]
                public DateOnly BirthDate { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Any(static diagnostic => diagnostic.Id == "VAL0037").Should().BeTrue());
    }

    private static GeneratorRun RunGenerator(string source) {
        var compilation = CreateCompilation(source, $"AgeAssembly_{Guid.NewGuid():N}");
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return new GeneratorRun(result.GeneratedTrees, [.. result.Diagnostics]);
    }

    private static GeneratedPerson BuildGenerated(string source) {
        var compilation = CreateCompilation(source, $"AgeAssembly_{Guid.NewGuid():N}");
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
        var modelType = assembly.GetType("AgeModels.Person", throwOnError: true)!;
        var validatorType = assembly.GetType("AgeModels.PersonValidator", throwOnError: true)!;
        var validator = Activator.CreateInstance(validatorType)!;

        return new GeneratedPerson(modelType, validatorType, validator);
    }

    private static CSharpCompilation CreateCompilation(string source, string assemblyName) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            assemblyName,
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

    private sealed class GeneratedPerson(Type modelType, Type validatorType, object validator) {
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

        public IValidationDescriptor Describe() =>
            ((IValidationDescriptorProvider)validator).Describe();
    }

    private sealed record GeneratorRun(
        IEnumerable<SyntaxTree> GeneratedTrees,
        IReadOnlyList<Diagnostic> Diagnostics);
}
