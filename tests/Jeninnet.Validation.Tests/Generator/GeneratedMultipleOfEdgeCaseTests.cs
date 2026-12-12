//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers <c>[MultipleOf]</c> in the source generator at its numeric boundaries: invalid
/// divisors, floating-point members, decimal scale, nullable members, and the emitted
/// diagnostic for a divisor that cannot be represented as a positive decimal.
/// </summary>
[TestClass]
public sealed class GeneratedMultipleOfEdgeCaseTests {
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

        namespace MultipleOfEdges;

        [Validate("MultipleOfEdges")]
        public sealed class Invoice {
            [MultipleOf(0.5)]
            public double Ratio { get; set; }

            [MultipleOf(0.01)]
            public decimal Amount { get; set; }

            [MultipleOf(7)]
            public int? OptionalCount { get; set; }

            [MultipleOf(3)]
            public long Total { get; set; }

            [MultipleOf(2)]
            public string? AmountText { get; set; }
        }
        """;

    [TestMethod]
    public void GeneratedMultipleOf_FloatingPointMember_UsesTheInvariantRoundTripValue() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("Ratio", 1.5);
        ValidationAssert.IsValid(generated.Validate());

        generated.Set("Ratio", 1.4);
        ValidationAssert.HasError(generated.Validate(), "Ratio");
    }

    [TestMethod]
    public void GeneratedMultipleOf_DecimalScale_RejectsValuesBelowTheDivisorPrecision() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("Ratio", 1.5);
        generated.Set("Amount", 1.23m);
        ValidationAssert.IsValid(generated.Validate());

        generated.Set("Amount", 1.235m);
        ValidationAssert.HasError(generated.Validate(), "Amount");
    }

    [TestMethod]
    public void GeneratedMultipleOf_NullableMember_PassesWhenNullAndChecksWhenPresent() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("Ratio", 1.5);
        generated.Set("Amount", 1.23m);
        generated.Set("Total", 9L);
        generated.Set("AmountText", "4");
        generated.Set("OptionalCount", null);
        ValidationAssert.IsValid(generated.Validate());

        generated.Set("OptionalCount", 8);
        ValidationAssert.HasError(generated.Validate(), "OptionalCount");

        generated.Set("OptionalCount", 7);
        ValidationAssert.NoErrorFor(generated.Validate(), "OptionalCount");
    }

    [TestMethod]
    public void GeneratedMultipleOf_LongAndNumericStringMembers_UseTheSameArithmetic() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("Ratio", 1.5);
        generated.Set("Amount", 1.23m);
        generated.Set("Total", 10L);
        generated.Set("AmountText", "4.5");
        var result = generated.Validate();

        ValidationAssert.HasError(result, "Total");
        ValidationAssert.HasError(result, "AmountText");
    }

    [TestMethod]
    public void InvalidDivisors_ReportVal0034() {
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

            namespace MultipleOfInvalidDivisors;

            [Validate]
            public sealed class Invoice {
                [MultipleOf(-3)]
                public int Negative { get; set; }

                [MultipleOf("nope")]
                public int NotNumeric { get; set; }

                [MultipleOf(double.NaN)]
                public double NotANumber { get; set; }

                [MultipleOf(double.PositiveInfinity)]
                public double Infinite { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0034").Should().Be(4));
        MSTestAssertions.That(() => diagnostics.Should().OnlyContain(static diagnostic =>
            diagnostic.Id != "VAL0034" || diagnostic.Severity == DiagnosticSeverity.Error));
    }

    [TestMethod]
    public void ScientificNotationDivisors_AreAccepted() {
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

            namespace MultipleOfScientific;

            [Validate("MultipleOfScientific")]
            public sealed class Measurement {
                [MultipleOf(0.00001)]
                public double Tiny { get; set; }

                [MultipleOf(1e-7)]
                public double Tighter { get; set; }

                [MultipleOf(1e20)]
                public double Huge { get; set; }
            }
            """;

        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation, TestContext.CancellationToken);
        var result = driver.GetRunResult();

        MSTestAssertions.That(() => result.Diagnostics
            .Where(static diagnostic => diagnostic.Id == "VAL0034")
            .Should().BeEmpty());

        using var stream = new MemoryStream();
        var emit = compilation.AddSyntaxTrees(result.GeneratedTrees).Emit(stream, cancellationToken: TestContext.CancellationToken);

        MSTestAssertions.That(() => emit.Success.Should().BeTrue(
            string.Join(Environment.NewLine, emit.Diagnostics)));

        var assembly = Assembly.Load(stream.ToArray());
        var modelType = assembly.GetType("MultipleOfScientific.Measurement", throwOnError: true)!;
        var validatorType = assembly.GetType("MultipleOfScientific.MeasurementValidator", throwOnError: true)!;
        var validator = Activator.CreateInstance(validatorType)!;
        var model = Activator.CreateInstance(modelType)!;

        modelType.GetProperty("Tiny")!.SetValue(model, 0.00005);
        modelType.GetProperty("Tighter")!.SetValue(model, 0.0000005);
        modelType.GetProperty("Huge")!.SetValue(model, 1e20);
        ValidationAssert.IsValid(Validate());

        modelType.GetProperty("Tiny")!.SetValue(model, 0.000075);
        ValidationAssert.HasError(Validate(), "Tiny");

        modelType.GetProperty("Tiny")!.SetValue(model, 0.00005);
        modelType.GetProperty("Huge")!.SetValue(model, 1.5e20);
        ValidationAssert.HasError(Validate(), "Huge");

        modelType.GetProperty("Huge")!.SetValue(model, 1e20);
        modelType.GetProperty("Tighter")!.SetValue(model, 0.00000075);
        ValidationAssert.HasError(Validate(), "Tighter");

        ValidationResult Validate() =>
            (ValidationResult)validatorType.GetMethod("Validate", [modelType])!.Invoke(validator, [model])!;
    }

    [TestMethod]
    public void DivisorBeyondDecimalRange_StillReportsVal0034() {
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

            namespace MultipleOfScientific;

            [Validate]
            public sealed class Measurement {
                [MultipleOf(1e30)]
                public double TooLarge { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0034").Should().Be(1));
    }

    private static (IEnumerable<SyntaxTree> Trees, IReadOnlyList<Diagnostic> Diagnostics) RunGenerator(string source) {
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return (result.GeneratedTrees, [.. result.Diagnostics]);
    }

    private static GeneratedInvoice BuildGenerated(string source) {
        var compilation = CreateCompilation(source);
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
        var modelType = assembly.GetType("MultipleOfEdges.Invoice", throwOnError: true)!;
        var validatorType = assembly.GetType("MultipleOfEdges.InvoiceValidator", throwOnError: true)!;

        return new GeneratedInvoice(modelType, validatorType, Activator.CreateInstance(validatorType)!);
    }

    private static CSharpCompilation CreateCompilation(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            $"MultipleOfEdgeAssembly_{Guid.NewGuid():N}",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private sealed class GeneratedInvoice(Type modelType, Type validatorType, object validator) {
        private readonly object _model = Activator.CreateInstance(modelType)!;

        public void Set(string property, object? value) =>
            modelType.GetProperty(property)!.SetValue(_model, value);

        public ValidationResult Validate() =>
            (ValidationResult)validatorType.GetMethod("Validate", [modelType])!.Invoke(validator, [_model])!;
    }

    public TestContext TestContext { get; set; } = null!;
}
