//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers generated business-format attributes, dynamic descriptor kinds, server-only client
/// classification, and diagnostics.
/// </summary>
[TestClass]
public sealed class GeneratedBusinessFormatRuleTests {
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

        namespace FormatModels;

        [Validate("FormatModels")]
        public sealed class Product {
            [Slug]
            public string? Slug { get; set; }

            [JsonFormat(MaxBytes = 64)]
            public string? Payload { get; set; }

            [CountryCode(AllowAlpha3 = false)]
            public string? Country { get; set; }

            [Ean13]
            public string? Barcode { get; set; }

            [HexColor(AllowShort = false)]
            public string? Color { get; set; }
        }
        """;

    [TestMethod]
    public void GeneratedBusinessFormatRules_ValidateSelectedFamilies() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("Slug", "my-slug");
        generated.Set("Payload", """{"a":1}""");
        generated.Set("Country", "US");
        generated.Set("Barcode", "4006381333931");
        generated.Set("Color", "#ffffff");

        ValidationAssert.NoErrorFor(generated.Validate(), "Slug");
        ValidationAssert.NoErrorFor(generated.Validate(), "Payload");
        ValidationAssert.NoErrorFor(generated.Validate(), "Country");
        ValidationAssert.NoErrorFor(generated.Validate(), "Barcode");
        ValidationAssert.NoErrorFor(generated.Validate(), "Color");

        generated.Set("Slug", "My Slug");
        generated.Set("Payload", """{"a":1} trailing""");
        generated.Set("Country", "USA");
        generated.Set("Barcode", "4006381333932");
        generated.Set("Color", "#fff");

        ValidationAssert.HasError(generated.Validate(), "Slug");
        ValidationAssert.HasError(generated.Validate(), "Payload");
        ValidationAssert.HasError(generated.Validate(), "Country");
        ValidationAssert.HasError(generated.Validate(), "Barcode");
        ValidationAssert.HasError(generated.Validate(), "Color");
    }

    [TestMethod]
    public void DescriptorAndClientRules_UseTheFormatFamilyKinds() {
        var generated = BuildGenerated(SOURCE);
        var descriptor = generated.Describe();

        MSTestAssertions.That(() => descriptor.RulesForMember("Slug").Single().Kind.Should().Be("Slug"));
        MSTestAssertions.That(() => descriptor.RulesForMember("Payload").Single().Kind.Should().Be("Json"));
        MSTestAssertions.That(() => descriptor.RulesForMember("Country").Single().Kind.Should().Be("CountryCode"));
        MSTestAssertions.That(() => descriptor.RulesForMember("Color").Single().Kind.Should().Be("HexColor"));

        var json = ClientRulesWriter.WriteToString([descriptor]);
        MSTestAssertions.That(() => json.Should().Contain("\"serverOnly\": true"));
        MSTestAssertions.That(() => json.Should().Contain("\"reason\": \"formatRule\""));
    }

    [TestMethod]
    public void GeneratedSource_EmitsBusinessFormatRuleAndOptions() {
        var run = RunGenerator(SOURCE);
        var text = string.Join(Environment.NewLine, run.GeneratedTrees.Select(static tree => tree.ToString()));

        MSTestAssertions.That(() => text.Should().Contain("BusinessFormatRule"));
        MSTestAssertions.That(() => text.Should().Contain("BusinessFormatKind"));
        MSTestAssertions.That(() => text.Should().Contain("BusinessFormatOptions"));
    }

    [TestMethod]
    public void UnsupportedMemberType_ProducesVAL0040() {
        const string source = """
            using System.IO;
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using Jeninnet.Validation;
            using Jeninnet.Validation.Abstractions;
            using Jeninnet.Validation.Attributes;
            using Jeninnet.Validation.Core;
            using Jeninnet.Validation.Files;
            using Jeninnet.Validation.Fluent;
            using Jeninnet.Validation.Formats;
            using Jeninnet.Validation.Metadata;
            using Jeninnet.Validation.Rules;
            using Jeninnet.Validation.Sanitization;

            namespace FormatModels;

            [Validate]
            public sealed class Broken {
                [Slug]
                public int Value { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Any(static diagnostic => diagnostic.Id == "VAL0040").Should().BeTrue());
    }

    [TestMethod]
    public void InvalidOptions_ProduceVAL0041() {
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

            namespace FormatModels;

            [Validate]
            public sealed class Broken {
                [JsonFormat(MaxBytes = 0)]
                public string? Payload { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Any(static diagnostic => diagnostic.Id == "VAL0041").Should().BeTrue());
    }

    private static GeneratorRun RunGenerator(string source) {
        var compilation = CreateCompilation(source, $"FormatAssembly_{Guid.NewGuid():N}");
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return new GeneratorRun(result.GeneratedTrees, [.. result.Diagnostics]);
    }

    private static GeneratedProduct BuildGenerated(string source) {
        var compilation = CreateCompilation(source, $"FormatAssembly_{Guid.NewGuid():N}");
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
        var modelType = assembly.GetType("FormatModels.Product", throwOnError: true)!;
        var validatorType = assembly.GetType("FormatModels.ProductValidator", throwOnError: true)!;
        var validator = Activator.CreateInstance(validatorType)!;

        return new GeneratedProduct(modelType, validatorType, validator);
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

    private sealed class GeneratedProduct(Type modelType, Type validatorType, object validator) {
        private readonly object _model = Activator.CreateInstance(modelType)!;

        public void Set(string property, object? value) =>
            modelType.GetProperty(property)!.SetValue(_model, value);

        public ValidationResult Validate() =>
            (ValidationResult)validatorType
                .GetMethod("Validate", [modelType])!
                .Invoke(validator, [_model])!;

        public IValidationDescriptor Describe() =>
            ((IValidationDescriptorProvider)validator).Describe();
    }

    private sealed record GeneratorRun(
        IEnumerable<SyntaxTree> GeneratedTrees,
        IReadOnlyList<Diagnostic> Diagnostics);
}
