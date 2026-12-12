//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers value-conditional attributes at their boundaries: null conditions, field targets,
/// floating-point values, collection members, date ranges, and the diagnostics that keep an
/// unsupported shape from silently generating a wrong rule.
/// </summary>
[TestClass]
public sealed class GeneratedConditionalEdgeCaseTests {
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

        namespace ConditionalEdgeModels;

        public enum DeliveryChannel {
            Email = 0,
            Sms = 1
        }

        [Validate("ConditionalEdgeModels")]
        public sealed class Profile {
            public string? Mode { get; set; }
            public string? Region { get; set; }
            public bool Enabled { get; set; }
            public double Ratio { get; set; }
            public DeliveryChannel Channel { get; set; }
            public string ModeField = "field";
            public DateOnly Season { get; set; }

            [RequiredIf(nameof(Mode), null)]
            public string? NullModeDetail { get; set; }

            [RequiredIf(nameof(ModeField), "field")]
            public string? FieldDriven { get; set; }

            [RequiredIf(nameof(Ratio), 0.5)]
            public string? RatioNote { get; set; }

            [RequiredUnless(nameof(Channel), DeliveryChannel.Sms)]
            public string? EmailOrOther { get; set; }

            [RequiredIf(nameof(Enabled), true)]
            public IList<string>? EnabledTags { get; set; }

            [ConditionalRange(nameof(Mode), null, 1, 10)]
            public int? NullModeAmount { get; set; }

            [ConditionalRange(nameof(Region), "EU", "2026-01-01", "2026-12-31")]
            public DateOnly EuSeason { get; set; }
        }
        """;

    [TestMethod]
    public void RequiredIf_NullConditionValue_RequiresTheMemberWhenTheSiblingIsNull() {
        var generated = BuildGenerated(SOURCE);

        var nullMode = generated.Create();
        generated.Set(nullMode, "Mode", null);
        ValidationAssert.HasError(generated.Validate(nullMode), "NullModeDetail");

        generated.Set(nullMode, "NullModeDetail", "explained");
        ValidationAssert.NoErrorFor(generated.Validate(nullMode), "NullModeDetail");

        var otherMode = generated.Create();
        generated.Set(otherMode, "Mode", "Express");
        ValidationAssert.NoErrorFor(generated.Validate(otherMode), "NullModeDetail");
    }

    [TestMethod]
    public void RequiredIf_PublicFieldCondition_IsSupported() {
        var generated = BuildGenerated(SOURCE);
        var model = generated.Create();

        // The field initializer ("field") enables the requirement; the value is required.
        ValidationAssert.HasError(generated.Validate(model), "FieldDriven");

        generated.SetField(model, "ModeField", "other");
        ValidationAssert.NoErrorFor(generated.Validate(model), "FieldDriven");
    }

    [TestMethod]
    public void RequiredIf_NumericCondition_UsesTypedDoubleEquality() {
        var generated = BuildGenerated(SOURCE);

        var matching = generated.Create();
        generated.Set(matching, "Ratio", 0.5);
        ValidationAssert.HasError(generated.Validate(matching), "RatioNote");

        generated.Set(matching, "RatioNote", "half");
        ValidationAssert.NoErrorFor(generated.Validate(matching), "RatioNote");

        var different = generated.Create();
        generated.Set(different, "Ratio", 0.25);
        ValidationAssert.NoErrorFor(generated.Validate(different), "RatioNote");
    }

    [TestMethod]
    public void RequiredUnless_EnumCondition_IsNegated() {
        var generated = BuildGenerated(SOURCE);

        var email = generated.Create();
        generated.Set(email, "Channel", 0);
        ValidationAssert.HasError(generated.Validate(email), "EmailOrOther");

        generated.Set(email, "EmailOrOther", "ada@example.com");
        ValidationAssert.NoErrorFor(generated.Validate(email), "EmailOrOther");

        var sms = generated.Create();
        generated.Set(sms, "Channel", 1);
        ValidationAssert.NoErrorFor(generated.Validate(sms), "EmailOrOther");
    }

    [TestMethod]
    public void RequiredIf_CollectionMember_ChecksEmptiness() {
        var generated = BuildGenerated(SOURCE);

        var enabled = generated.Create();
        generated.Set(enabled, "Enabled", true);
        ValidationAssert.HasError(generated.Validate(enabled), "EnabledTags");

        generated.Set(enabled, "EnabledTags", new List<string> { "tag" });
        ValidationAssert.NoErrorFor(generated.Validate(enabled), "EnabledTags");

        var disabled = generated.Create();
        generated.Set(disabled, "Enabled", false);
        ValidationAssert.NoErrorFor(generated.Validate(disabled), "EnabledTags");
    }

    [TestMethod]
    public void ConditionalRange_NullConditionValue_UsesInclusiveBounds() {
        var generated = BuildGenerated(SOURCE);

        var nullMode = generated.Create();
        generated.Set(nullMode, "Mode", null);
        generated.Set(nullMode, "NullModeAmount", 0);
        ValidationAssert.HasError(generated.Validate(nullMode), "NullModeAmount");

        generated.Set(nullMode, "NullModeAmount", 1);
        ValidationAssert.NoErrorFor(generated.Validate(nullMode), "NullModeAmount");

        generated.Set(nullMode, "NullModeAmount", 10);
        ValidationAssert.NoErrorFor(generated.Validate(nullMode), "NullModeAmount");

        generated.Set(nullMode, "NullModeAmount", 11);
        ValidationAssert.HasError(generated.Validate(nullMode), "NullModeAmount");

        generated.Set(nullMode, "NullModeAmount", null);
        ValidationAssert.NoErrorFor(generated.Validate(nullMode), "NullModeAmount");

        var otherMode = generated.Create();
        generated.Set(otherMode, "Mode", "Express");
        generated.Set(otherMode, "NullModeAmount", 0);
        ValidationAssert.NoErrorFor(generated.Validate(otherMode), "NullModeAmount");
    }

    [TestMethod]
    public void ConditionalRange_DateOnlyBounds_AreInclusive() {
        var generated = BuildGenerated(SOURCE);

        var eu = generated.Create();
        generated.Set(eu, "Region", "EU");
        generated.Set(eu, "EuSeason", new DateOnly(2026, 1, 1));
        ValidationAssert.NoErrorFor(generated.Validate(eu), "EuSeason");

        generated.Set(eu, "EuSeason", new DateOnly(2026, 12, 31));
        ValidationAssert.NoErrorFor(generated.Validate(eu), "EuSeason");

        generated.Set(eu, "EuSeason", new DateOnly(2025, 12, 31));
        ValidationAssert.HasError(generated.Validate(eu), "EuSeason");

        generated.Set(eu, "EuSeason", new DateOnly(2027, 1, 1));
        ValidationAssert.HasError(generated.Validate(eu), "EuSeason");

        var otherRegion = generated.Create();
        generated.Set(otherRegion, "Region", "US");
        generated.Set(otherRegion, "EuSeason", new DateOnly(2025, 1, 1));
        ValidationAssert.NoErrorFor(generated.Validate(otherRegion), "EuSeason");
    }

    [TestMethod]
    public void UnsupportedConditionalShapes_ReportActionableDiagnostics() {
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

            namespace ConditionalEdgeDiagnostics;

            [Validate]
            public sealed class Broken {
                public string? Mode { get; set; }
                public static string? StaticMode { get; set; }
                public int Count { get; set; }

                [RequiredIf("Address.Mode", "x")]
                public string? NestedPath { get; set; }

                [RequiredIf(nameof(StaticMode), "x")]
                public string? StaticTarget { get; set; }

                [RequiredIf(nameof(Count), 1.5)]
                public string? FractionalConstant { get; set; }

                [RequiredIf(nameof(Count), null)]
                public string? NullValueOnValueType { get; set; }

                [ConditionalRange(nameof(Mode), "Business", "low", "high")]
                public int IncompatibleBounds { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0029").Should().Be(2));
        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0030").Should().Be(3));
    }

    [TestMethod]
    public void GeneratedSource_EmitsNullAndFieldComparisons() {
        var run = RunGenerator(SOURCE);
        var text = string.Join(Environment.NewLine, run.GeneratedTrees.Select(static tree => tree.ToString()));

        MSTestAssertions.That(() => text.Should().Contain("x.Mode == null"));
        MSTestAssertions.That(() => text.Should().Contain("x.ModeField == @\"field\""));
    }

    private static GeneratorRun RunGenerator(string source) {
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return new GeneratorRun(result.GeneratedTrees, [.. result.Diagnostics]);
    }

    private static GeneratedProfile BuildGenerated(string source) {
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
        var modelType = assembly.GetType("ConditionalEdgeModels.Profile", throwOnError: true)!;
        var validatorType = assembly.GetType("ConditionalEdgeModels.ProfileValidator", throwOnError: true)!;

        return new GeneratedProfile(modelType, validatorType, Activator.CreateInstance(validatorType)!);
    }

    private static CSharpCompilation CreateCompilation(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            $"ConditionalEdgeAssembly_{Guid.NewGuid():N}",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private sealed class GeneratedProfile(Type modelType, Type validatorType, object validator) {
        public object Create() => Activator.CreateInstance(modelType)!;

        public void Set(object model, string property, object? value) =>
            modelType.GetProperty(property)!.SetValue(model, value);

        public void SetField(object model, string field, object? value) =>
            modelType.GetField(field)!.SetValue(model, value);

        public ValidationResult Validate(object model) =>
            (ValidationResult)validatorType.GetMethod("Validate", [modelType])!.Invoke(validator, [model])!;
    }

    private sealed record GeneratorRun(
        IEnumerable<SyntaxTree> GeneratedTrees,
        IReadOnlyList<Diagnostic> Diagnostics);
}
