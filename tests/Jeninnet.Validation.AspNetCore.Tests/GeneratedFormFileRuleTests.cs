//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AspNetCore.Tests;

/// <summary>
/// Covers generated file attributes on <c>IFormFile</c> members and the AspNetCore reader emission.
/// </summary>
[TestClass]
public sealed class GeneratedFormFileRuleTests {
    private const string SOURCE = """
        using System.IO;
        using Microsoft.AspNetCore.Http;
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
            [FileSize(Min = 1, Max = 100)]
            [ContentType("image/png")]
            [FileSignature(FileFormat.Png)]
            [ImageDimensions(MinWidth = 10, MaxWidth = 200, MinHeight = 10, MaxHeight = 200)]
            public IFormFile? File { get; set; }
        }
        """;

    [TestMethod]
    public async Task GeneratedFormFileAttributes_ValidateWithTheAspNetCoreReaderAsync() {
        var generated = BuildGenerated(SOURCE);

        generated.Set("File", CreateFile(Png(100, 50), "image/png"));
        var valid = await generated.ValidateAsync();

        MSTestAssertions.That(() => valid.IsValid.Should().BeTrue(
            string.Join(Environment.NewLine, valid.Errors.Select(static error => error.Message))));

        generated.Set("File", CreateFile("%PDF-1.7"u8.ToArray(), "image/png"));
        var invalid = await generated.ValidateAsync();

        MSTestAssertions.That(() => invalid.Errors.Should().Contain(
            static error => error.MessageKey == ValidationMessageKeys.FILE_SIGNATURE));
        MSTestAssertions.That(() => invalid.Errors.Should().Contain(
            static error => error.MessageKey == ValidationMessageKeys.IMAGE_DIMENSIONS));
    }

    [TestMethod]
    public void GeneratedSource_EmitsTheFormFileReader() {
        var compilation = CreateCompilation(SOURCE, $"FormFileAssembly_{Guid.NewGuid():N}");
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation, TestContext.CancellationToken);
        var result = driver.GetRunResult();
        var text = string.Join(Environment.NewLine, result.GeneratedTrees.Select(static tree => tree.ToString()));

        MSTestAssertions.That(() => text.Should().Contain("ReadFormFileAsync"));
        MSTestAssertions.That(() => text.Should().Contain("ContentTypeRule"));
    }

    private static GeneratedUpload BuildGenerated(string source) {
        var compilation = CreateCompilation(source, $"FormFileAssembly_{Guid.NewGuid():N}");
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

    private static FormFile CreateFile(byte[] content, string contentType) {
        var stream = new MemoryStream(content);

        return new FormFile(stream, 0, content.Length, "file", "upload.bin") {
            Headers = new HeaderDictionary {
                ["Content-Type"] = contentType
            }
        };
    }

    private static byte[] Png(int width, int height) {
        var bytes = new byte[24];
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        signature.CopyTo(bytes, 0);
        bytes[12] = (byte)'I';
        bytes[13] = (byte)'H';
        bytes[14] = (byte)'D';
        bytes[15] = (byte)'R';
        WriteBigEndian(bytes, 16, width);
        WriteBigEndian(bytes, 20, height);
        return bytes;
    }

    private static void WriteBigEndian(byte[] target, int offset, int value) {
        target[offset] = (byte)(value >> 24);
        target[offset + 1] = (byte)(value >> 16);
        target[offset + 2] = (byte)(value >> 8);
        target[offset + 3] = (byte)value;
    }

    private sealed class GeneratedUpload(Type modelType, Type validatorType, object validator) {
        private readonly object _model = Activator.CreateInstance(modelType)!;

        public void Set(string property, object? value) =>
            modelType.GetProperty(property)!.SetValue(_model, value);

        public ValueTask<ValidationResult> ValidateAsync() =>
            (ValueTask<ValidationResult>)validatorType
                .GetMethod("ValidateAsync", [modelType, typeof(CancellationToken)])!
                .Invoke(validator, [_model, CancellationToken.None])!;
    }

    public TestContext TestContext { get; set; } = null!;
}
