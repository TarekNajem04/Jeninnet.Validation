//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers the generated copy sanitization path for records and record structs.
/// </summary>
[TestClass]
public sealed class GeneratedCopySanitizeTests {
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

        namespace CopySanitizeModels;

        [Validate("CopySanitizeModels")]
        [Sanitize(Mode = SanitizeMode.Copy, Trim = true)]
        public sealed record Contact(string? Name, IList<string?>? Tags) {
            [Sanitize(Mode = SanitizeMode.Copy, ToUpper = true)]
            public string? Code { get; init; }
        }
        """;

    [TestMethod]
    public void GeneratedCopySanitize_ReturnsANewRecordAndLeavesTheOriginalUntouched() {
        var generated = BuildGenerated(SOURCE, "CopySanitizeModels.Contact", "CopySanitizeModels.ContactValidator");
        var original = generated.Create("  Ada  ", "abc", ["  x  ", null]);

        var copy = generated.SanitizeCopy(original);

        MSTestAssertions.That(() => ReferenceEquals(copy, original).Should().BeFalse());
        MSTestAssertions.That(() => generated.Get(original, "Name").Should().Be("  Ada  "));
        MSTestAssertions.That(() => generated.Get(original, "Code").Should().Be("abc"));
        MSTestAssertions.That(() => generated.Get(copy, "Name").Should().Be("Ada"));
        MSTestAssertions.That(() => generated.Get(copy, "Code").Should().Be("ABC"));

        var tags = (IList<string?>)generated.Get(copy, "Tags")!;
        MSTestAssertions.That(() => tags[0].Should().Be("x"));
        MSTestAssertions.That(() => tags[1].Should().BeNull());
    }

    [TestMethod]
    public void GeneratedCopySanitize_EmitsTheWithExpression() {
        var text = RunGenerator(SOURCE).GeneratedText;

        MSTestAssertions.That(() => text.Should().Contain("return instance with"));
        MSTestAssertions.That(() => text.Should().Contain("Name = Sanitize.Trim(instance.Name)"));
        MSTestAssertions.That(() => text.Should().Contain("Code = Sanitize.ToUpperInvariant(instance.Code)"));
        MSTestAssertions.That(() => text.Should().Contain("ICopySanitizer<Contact>"));
    }

    [TestMethod]
    public void CopyModeOnAClass_ReportsVAL0027() {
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

            namespace CopySanitizeModels;

            [Validate]
            [Sanitize(Mode = SanitizeMode.Copy, Trim = true)]
            public sealed class Person {
                public string? Name { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0027").Should().Be(1));
    }

    [TestMethod]
    public void MixedSanitizeModes_ReportVAL0027() {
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

            namespace CopySanitizeModels;

            [Validate]
            [Sanitize(Mode = SanitizeMode.Copy, Trim = true)]
            public sealed record Person(string? Name) {
                [Sanitize(Trim = true)]
                public string? Code { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0027").Should().Be(1));
    }

    private static GeneratedContact BuildGenerated(string source, string modelTypeName, string validatorTypeName) {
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
        var modelType = assembly.GetType(modelTypeName, throwOnError: true)!;
        var validatorType = assembly.GetType(validatorTypeName, throwOnError: true)!;

        return new GeneratedContact(modelType, validatorType, Activator.CreateInstance(validatorType)!);
    }

    private static (IEnumerable<SyntaxTree> Trees, IReadOnlyList<Diagnostic> Diagnostics, string GeneratedText) RunGenerator(string source) {
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return (
            result.GeneratedTrees,
            [.. result.Diagnostics],
            string.Join(Environment.NewLine, result.GeneratedTrees.Select(static tree => tree.ToString())));
    }

    private static CSharpCompilation CreateCompilation(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            $"CopySanitizeAssembly_{Guid.NewGuid():N}",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private sealed class GeneratedContact(Type modelType, Type validatorType, object validator) {
        public object Create(string? name, string? code, IList<string?>? tags) {
            var model = Activator.CreateInstance(modelType, [name, tags])!;
            modelType.GetProperty("Code")!.SetValue(model, code);
            return model;
        }

        public object? Get(object model, string property) =>
            modelType.GetProperty(property)!.GetValue(model);

        public object SanitizeCopy(object model) =>
            validatorType.GetMethod("SanitizeCopy", [modelType])!.Invoke(validator, [model])!;
    }
}
