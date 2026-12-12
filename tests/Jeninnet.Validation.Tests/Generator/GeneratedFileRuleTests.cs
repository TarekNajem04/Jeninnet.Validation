//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers generated file-upload attributes on BCL members: size, signature, dimensions,
/// server-only client classification, and diagnostics.
/// </summary>
[TestClass]
public sealed class GeneratedFileRuleTests {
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

        namespace FileModels;

        [Validate("FileModels")]
        public sealed class Upload {
            [FileSize(Min = 1, Max = 10)]
            public byte[]? Bytes { get; set; }

            [FileSignature(FileFormat.Png)]
            public byte[]? Image { get; set; }

            [ImageDimensions(MinWidth = 10, MaxWidth = 200, MinHeight = 10, MaxHeight = 200)]
            public Stream? Stream { get; set; }

            [FileSize(Max = 4)]
            public FileInfo? File { get; set; }
        }
        """;

    [TestMethod]
    public async Task GeneratedFileRules_ValidateSizeSignatureAndDimensionsAsync() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("Bytes", new byte[] { 1, 2, 3 });
        ValidationAssert.NoErrorFor(await generated.ValidateAsync(), "Bytes");

        generated.Set("Bytes", new byte[11]);
        ValidationAssert.HasError(await generated.ValidateAsync(), "Bytes");

        var image = FileUploadRuleTests.Png(100, 50);
        generated.Set("Image", image);
        generated.Set("Stream", new MemoryStream(image));
        ValidationAssert.NoErrorFor(await generated.ValidateAsync(), "Image");
        ValidationAssert.NoErrorFor(await generated.ValidateAsync(), "Stream");

        generated.Set("Image", "%PDF-1.7"u8.ToArray());
        generated.Set("Stream", new MemoryStream("%PDF-1.7"u8.ToArray()));
        ValidationAssert.HasError(await generated.ValidateAsync(), "Image");
        ValidationAssert.HasError(await generated.ValidateAsync(), "Stream");

        generated.Set("File", null);
        ValidationAssert.NoErrorFor(await generated.ValidateAsync(), "File");
    }

    [TestMethod]
    public void DescriptorAndClientRules_MarkFileRulesServerOnly() {
        var generated = BuildGenerated(SOURCE);
        var descriptor = generated.Describe();

        MSTestAssertions.That(() => descriptor.RulesForMember("Bytes").Single().Kind.Should().Be("FileSize"));
        MSTestAssertions.That(() => descriptor.RulesForMember("Image").Single().Kind.Should().Be("FileSignature"));
        MSTestAssertions.That(() => descriptor.RulesForMember("Stream").Single().Kind.Should().Be("ImageDimensions"));

        var json = ClientRulesWriter.WriteToString([descriptor]);
        MSTestAssertions.That(() => json.Should().Contain("\"serverOnly\": true"));
        MSTestAssertions.That(() => json.Should().Contain("\"reason\": \"fileContent\""));
    }

    [TestMethod]
    public void GeneratedSource_EmitsFileRulesAndHeaderReaders() {
        var run = RunGenerator(SOURCE);
        var text = string.Join(Environment.NewLine, run.GeneratedTrees.Select(static tree => tree.ToString()));

        MSTestAssertions.That(() => text.Should().Contain("FileSizeRule"));
        MSTestAssertions.That(() => text.Should().Contain("FileSignatureRule"));
        MSTestAssertions.That(() => text.Should().Contain("ImageDimensionsRule"));
        MSTestAssertions.That(() => text.Should().Contain("ReadByteArrayAsync"));
        MSTestAssertions.That(() => text.Should().Contain("ReadStreamAsync"));
    }

    [TestMethod]
    public void UnsupportedMemberType_ProducesVAL0038() {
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

            namespace FileModels;

            [Validate]
            public sealed class BrokenUpload {
                [FileSignature(FileFormat.Png)]
                public string? Image { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Any(static diagnostic => diagnostic.Id == "VAL0038").Should().BeTrue());
    }

    [TestMethod]
    public void InvalidBounds_ProduceVAL0039() {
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

            namespace FileModels;

            [Validate]
            public sealed class BrokenUpload {
                [FileSize(Min = 10, Max = 1)]
                public byte[]? Bytes { get; set; }
            }
            """;

        var diagnostics = RunGenerator(source).Diagnostics;

        MSTestAssertions.That(() => diagnostics.Any(static diagnostic => diagnostic.Id == "VAL0039").Should().BeTrue());
    }

    private static GeneratorRun RunGenerator(string source) {
        var compilation = CreateCompilation(source, $"FileAssembly_{Guid.NewGuid():N}");
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return new GeneratorRun(result.GeneratedTrees, [.. result.Diagnostics]);
    }

    private static GeneratedUpload BuildGenerated(string source) {
        var compilation = CreateCompilation(source, $"FileAssembly_{Guid.NewGuid():N}");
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
        var modelType = assembly.GetType("FileModels.Upload", throwOnError: true)!;
        var validatorType = assembly.GetType("FileModels.UploadValidator", throwOnError: true)!;
        var validator = Activator.CreateInstance(validatorType)!;

        return new GeneratedUpload(modelType, validatorType, validator);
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

    private sealed class GeneratedUpload(Type modelType, Type validatorType, object validator) {
        private readonly object _model = Activator.CreateInstance(modelType)!;

        public void Set(string property, object? value) =>
            modelType.GetProperty(property)!.SetValue(_model, value);

        public ValueTask<ValidationResult> ValidateAsync() =>
            (ValueTask<ValidationResult>)validatorType
                .GetMethod("ValidateAsync", [modelType, typeof(CancellationToken)])!
                .Invoke(validator, [_model, CancellationToken.None])!;

        public IValidationDescriptor Describe() =>
            ((IValidationDescriptorProvider)validator).Describe();
    }

    private sealed record GeneratorRun(
        IEnumerable<SyntaxTree> GeneratedTrees,
        IReadOnlyList<Diagnostic> Diagnostics);
}
