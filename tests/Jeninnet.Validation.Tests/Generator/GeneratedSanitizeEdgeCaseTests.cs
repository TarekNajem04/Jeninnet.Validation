//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers the generated <c>[Sanitize]</c> pipeline at its composition boundaries: multiple
/// transforms, class-level scope with a property-level override, string lists, and idempotence
/// across repeated validation calls.
/// </summary>
[TestClass]
public sealed class GeneratedSanitizeEdgeCaseTests {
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

        namespace GeneratedSanitizeEdges;

        [Validate("GeneratedSanitizeEdges")]
        [Sanitize(Trim = true)]
        public sealed class CleaningModel {
            [Sanitize(NormalizeWhitespace = true, RemoveControlChars = true, ToUpper = true)]
            [NotEmpty]
            public string? Label { get; set; }

            [Sanitize(ToLower = true)]
            public string? Code { get; set; }

            public string? Plain { get; set; }

            [Sanitize(NormalizeWhitespace = true)]
            public IList<string?>? Tags { get; set; }
        }
        """;

    [TestMethod]
    public void GeneratedSanitize_AppliesTransformsInDocumentedOrder() {
        var generated = BuildGenerated();
        var model = generated.CreateModel("  Ada\tLovelace  ", "  MIXED  ", "  plain  ", ["  a  ", null, "b "]);

        var result = generated.Validate(model);

        ValidationAssert.IsValid(result);
        MSTestAssertions.That(() => generated.GetProperty(model, "Label").Should().Be("ADA LOVELACE"));
        MSTestAssertions.That(() => generated.GetProperty(model, "Code").Should().Be("  mixed  "));
        MSTestAssertions.That(() => generated.GetProperty(model, "Plain").Should().Be("plain"));

        var tags = (IList<string?>)generated.GetProperty(model, "Tags")!;

        MSTestAssertions.That(() => tags[0].Should().Be("a"));
        MSTestAssertions.That(() => tags[1].Should().BeNull());
        MSTestAssertions.That(() => tags[2].Should().Be("b"));
    }

    [TestMethod]
    public void GeneratedSanitize_IsIdempotentAcrossRepeatedCalls() {
        var generated = BuildGenerated();
        var model = generated.CreateModel("  Ada\tLovelace  ", "  MIXED  ", "  plain  ", ["  a  "]);

        ValidationAssert.IsValid(generated.Validate(model));
        var first = generated.Snapshot(model);

        ValidationAssert.IsValid(generated.Validate(model));
        var second = generated.Snapshot(model);

        MSTestAssertions.That(() => second.Should().Be(first));
    }

    [TestMethod]
    public void GeneratedSanitize_ClassLevelScopeSkipsMembersWithTheirOwnAttribute() {
        var generated = BuildGenerated();
        var model = generated.CreateModel("Ada", "  Mixed  ", "  Plain  ", null);

        ValidationAssert.IsValid(generated.Validate(model));

        // Code has a property-level attribute (ToLower only), so the class-level Trim does not run.
        MSTestAssertions.That(() => generated.GetProperty(model, "Code").Should().Be("  mixed  "));
        MSTestAssertions.That(() => generated.GetProperty(model, "Plain").Should().Be("Plain"));
    }

    private static GeneratedCleaningValidator BuildGenerated() {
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
        var modelType = assembly.GetType("GeneratedSanitizeEdges.CleaningModel", throwOnError: true)!;
        var validatorType = assembly.GetType("GeneratedSanitizeEdges.CleaningModelValidator", throwOnError: true)!;

        return new GeneratedCleaningValidator(modelType, validatorType, Activator.CreateInstance(validatorType)!);
    }

    private static CSharpCompilation CreateCompilation(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            $"GeneratedSanitizeEdgeAssembly_{Guid.NewGuid():N}",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private sealed class GeneratedCleaningValidator(Type modelType, Type validatorType, object validator) {
        public object CreateModel(string? label, string? code, string? plain, IList<string?>? tags) {
            var model = Activator.CreateInstance(modelType)!;

            modelType.GetProperty("Label")!.SetValue(model, label);
            modelType.GetProperty("Code")!.SetValue(model, code);
            modelType.GetProperty("Plain")!.SetValue(model, plain);
            modelType.GetProperty("Tags")!.SetValue(model, tags);
            return model;
        }

        public object? GetProperty(object model, string name) =>
            modelType.GetProperty(name)!.GetValue(model);

        public string Snapshot(object model) =>
            string.Join(
                "|",
                modelType.GetProperty("Label")!.GetValue(model),
                modelType.GetProperty("Code")!.GetValue(model),
                modelType.GetProperty("Plain")!.GetValue(model),
                string.Join(",", (IList<string?>?)modelType.GetProperty("Tags")!.GetValue(model) ?? []));

        public ValidationResult Validate(object model) =>
            (ValidationResult)validatorType.GetMethod("Validate", [modelType])!.Invoke(validator, [model])!;
    }
}
