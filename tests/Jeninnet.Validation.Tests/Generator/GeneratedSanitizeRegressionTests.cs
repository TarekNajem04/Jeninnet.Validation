//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Regression coverage for the two <c>[Sanitize]</c> generator edge cases found by the preview.5
/// audit: class-level scope must skip members it cannot sanitize, and a culture-only attribute
/// must be a no-op instead of emitting invalid C#.
/// </summary>
[TestClass]
public sealed class GeneratedSanitizeRegressionTests {
    [TestMethod]
    public void ClassLevelSanitize_SkipsNonSanitizableMembersAndCompiles() {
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

            namespace SanitizeRegression;

            [Validate("SanitizeRegression")]
            [Sanitize(Trim = true)]
            public sealed class MixedModel {
                [NotEmpty]
                public string? Name { get; set; }
                public int Count { get; set; }
                public Child? Child { get; set; }
            }

            public sealed class Child {
                public string? Note { get; set; }
            }
            """;

        var generated = Build(source, "SanitizeRegression.MixedModel", "SanitizeRegression.MixedModelValidator");
        var child = generated.CreateChild();
        GeneratedModel.Set(child, "Note", "  x  ");
        var model = generated.Create();
        GeneratedModel.Set(model, "Name", "  Ada  ");
        GeneratedModel.Set(model, "Count", 5);
        GeneratedModel.Set(model, "Child", child);

        ValidationAssert.IsValid(generated.Validate(model));

        MSTestAssertions.That(() => GeneratedModel.Get(model, "Name").Should().Be("Ada"));
        MSTestAssertions.That(() => GeneratedModel.Get(model, "Count").Should().Be(5));
        MSTestAssertions.That(() => GeneratedModel.Get(child, "Note").Should().Be("  x  "));
    }

    [TestMethod]
    public void CultureOnlySanitize_CompilesAndLeavesTheValueUntouched() {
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

            namespace SanitizeRegression;

            [Validate("SanitizeRegression")]
            public sealed class CultureOnlyModel {
                [Sanitize(Culture = "tr-TR")]
                [NotEmpty]
                public string? Name { get; set; }
            }
            """;

        var generated = Build(source, "SanitizeRegression.CultureOnlyModel", "SanitizeRegression.CultureOnlyModelValidator");
        var model = generated.Create();
        GeneratedModel.Set(model, "Name", "  Ada  ");

        ValidationAssert.IsValid(generated.Validate(model));

        MSTestAssertions.That(() => GeneratedModel.Get(model, "Name").Should().Be("  Ada  "));
    }

    private GeneratedModel Build(string source, string modelTypeName, string validatorTypeName) {
        var cancellationToken = TestContext?.CancellationToken ?? CancellationToken.None;
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation, cancellationToken);
        var result = driver.GetRunResult();
        MSTestAssertions.That(() => result.GeneratedTrees.Should().NotBeEmpty());

        var errors = result.Diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToList();

        MSTestAssertions.That(() => errors.Should().BeEmpty(
            string.Join(Environment.NewLine, errors)));

        using var stream = new MemoryStream();
        var emit = compilation.AddSyntaxTrees(result.GeneratedTrees).Emit(stream, cancellationToken: cancellationToken);
        var problems = emit.Diagnostics.Where(static diagnostic =>
            diagnostic.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error).ToList();

        // A trailing comma in the emitted Sanitizers.Member call is a compiler error; this assertion
        // is the regression guard for the culture-only defect.
        MSTestAssertions.That(() => problems.Should().BeEmpty(
            string.Join(Environment.NewLine, problems)));

        var assembly = Assembly.Load(stream.ToArray());
        var modelType = assembly.GetType(modelTypeName, throwOnError: true)!;
        var validatorType = assembly.GetType(validatorTypeName, throwOnError: true)!;

        return new GeneratedModel(assembly, modelType, validatorType, Activator.CreateInstance(validatorType)!);
    }

    private static CSharpCompilation CreateCompilation(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            $"SanitizeRegressionAssembly_{Guid.NewGuid():N}",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    public TestContext TestContext { get; set; } = null!;

    private sealed class GeneratedModel(Assembly assembly, Type modelType, Type validatorType, object validator) {
        public object Create() => Activator.CreateInstance(modelType)!;

        public object CreateChild() =>
            Activator.CreateInstance(assembly.GetType("SanitizeRegression.Child", throwOnError: true)!)!;

        public static void Set(object model, string property, object? value) =>
            model.GetType().GetProperty(property)!.SetValue(model, value);

        public static object? Get(object model, string property) =>
            model.GetType().GetProperty(property)!.GetValue(model);

        public ValidationResult Validate(object model) =>
            (ValidationResult)validatorType.GetMethod("Validate", [modelType])!.Invoke(validator, [model])!;
    }
}
