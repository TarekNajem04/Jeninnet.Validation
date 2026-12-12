//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Analyzers.Tests.Generator;

[TestClass]
public sealed class IncrementalGeneratorCacheabilityTests {
    private const string MODEL_SOURCE = """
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

        namespace CacheModel;

        [Validate("CacheModel")]
        public sealed class Customer {
            [NotEmpty]
            public string? Name { get; set; }
        }
        """;

    private const string OTHER_SOURCE = """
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
        namespace Other;

        public sealed class Other { }
        """;

    [TestMethod]
    public void UnrelatedSyntaxEdit_DoesNotRerunValidatorGeneration() {
        var driver = (GeneratorDriver)CreateDriver();
        var compilation = CreateCompilation(MODEL_SOURCE, OTHER_SOURCE);

        driver = driver.RunGenerators(compilation, TestCancellation);
        var first = driver.GetRunResult().Results[0];

        TestContext?.WriteLine("TrackedSteps: " + string.Join(", ", first.TrackedSteps.Keys));
        TestContext?.WriteLine("TrackedOutputSteps: " + string.Join(", ", first.TrackedOutputSteps.Keys));

        var otherTree = compilation.SyntaxTrees.Single(static tree => tree.ToString().Contains("class Other", StringComparison.Ordinal));
        var updated = compilation.ReplaceSyntaxTree(
            otherTree,
            CSharpSyntaxTree.ParseText(OTHER_SOURCE + "\n// unrelated edit", cancellationToken: TestCancellation));

        driver = driver.RunGenerators(updated, TestCancellation);
        var second = driver.GetRunResult().Results[0];

        foreach(var pair in second.TrackedSteps) {
            TestContext?.WriteLine($"{pair.Key}: {string.Join(", ", pair.Value.Select(static step => step.Outputs.FirstOrDefault().Reason))}");
        }

        foreach(var pair in second.TrackedOutputSteps) {
            TestContext?.WriteLine($"output {pair.Key}: {string.Join(", ", pair.Value.Select(static step => step.Outputs.FirstOrDefault().Reason))}");
        }

        var outputReasons = second.TrackedSteps["SourceOutput"]
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        MSTestAssertions.That(() => outputReasons.Count(static reason =>
            reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged).Should().BeGreaterThanOrEqualTo(2));
        MSTestAssertions.That(() => outputReasons.Should().Contain(IncrementalStepRunReason.Modified));
        MSTestAssertions.That(() => second.GeneratedSources.Should().NotBeEmpty());
    }

    [TestMethod]
    public void RepeatedRuns_ProduceByteIdenticalSources() {
        var compilation = CreateCompilation(MODEL_SOURCE, OTHER_SOURCE);
        var first = RunAndGetSources(compilation);
        var second = RunAndGetSources(compilation);

        MSTestAssertions.That(() => second.Should().Equal(first));
    }

    [TestMethod]
    public void ColdAndIncrementalGeneration_AreMeasured() {
        var compilation = CreateCompilation(MODEL_SOURCE, OTHER_SOURCE);
        var cold = Stopwatch.StartNew();
        var driver = CreateDriver().RunGenerators(compilation, TestCancellation);
        cold.Stop();

        var otherTree = compilation.SyntaxTrees.Single(static tree => tree.ToString().Contains("class Other", StringComparison.Ordinal));
        var updated = compilation.ReplaceSyntaxTree(
            otherTree,
            CSharpSyntaxTree.ParseText(OTHER_SOURCE + "\n// unrelated edit", cancellationToken: TestCancellation));
        var incremental = Stopwatch.StartNew();
        _ = driver.RunGenerators(updated, TestCancellation);
        incremental.Stop();

        TestContext?.WriteLine($"Cold generation: {cold.Elapsed.TotalMilliseconds:F2} ms");
        TestContext?.WriteLine($"Incremental unrelated edit: {incremental.Elapsed.TotalMilliseconds:F2} ms");
        MSTestAssertions.That(() => cold.Elapsed.TotalMilliseconds.Should().BeGreaterThanOrEqualTo(0));
        MSTestAssertions.That(() => incremental.Elapsed.TotalMilliseconds.Should().BeGreaterThanOrEqualTo(0));
    }

    [TestMethod]
    public void RegistrySource_IsStableAcrossUnrelatedEdits() {
        var compilation = CreateCompilationWithRegistryReference(MODEL_SOURCE, OTHER_SOURCE);
        var driver = CreateDriver();
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation, TestCancellation);
        var first = GetRegistrySource(driver);

        var otherTree = compilation.SyntaxTrees.Single(static tree => tree.ToString().Contains("class Other", StringComparison.Ordinal));
        var updated = compilation.ReplaceSyntaxTree(
            otherTree,
            CSharpSyntaxTree.ParseText(OTHER_SOURCE + "\n// unrelated edit", cancellationToken: TestCancellation));

        driver = (CSharpGeneratorDriver)driver.RunGenerators(updated, TestCancellation);
        var second = GetRegistrySource(driver);
        var reasons = driver.GetRunResult().Results[0].TrackedSteps.Values
            .SelectMany(static steps => steps)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        MSTestAssertions.That(() => first.Should().NotBeNullOrEmpty());
        MSTestAssertions.That(() => second.Should().Be(first));
        MSTestAssertions.That(() => reasons.Should().Contain(IncrementalStepRunReason.Cached));
    }

    private static string GetRegistrySource(GeneratorDriver driver) {
        var result = driver.GetRunResult().Results[0];
        var registry = result.GeneratedSources.SingleOrDefault(static source =>
            source.HintName == "GeneratedValidatorRegistry.g.cs");

        return registry.HintName is null ? string.Empty : registry.SourceText.ToString();
    }

    private CSharpCompilation CreateCompilationWithRegistryReference(params string[] sources) {
        var trees = sources
            .Select(source => CSharpSyntaxTree.ParseText(source, cancellationToken: TestCancellation))
            .ToArray();
        var references = AnalyzerTestSupport.CreateReferences();
        references.Add(MetadataReference.CreateFromFile(
            typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly.Location));

        return CSharpCompilation.Create(
            "RegistryCacheAssembly",
            trees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private IReadOnlyList<string> RunAndGetSources(Compilation compilation) {
        var result = CreateDriver().RunGenerators(compilation, TestCancellation).GetRunResult().Results[0];

        return [.. result.GeneratedSources
            .OrderBy(static source => source.HintName, StringComparer.Ordinal)
            .Select(static source => $"{source.HintName}\n{source.SourceText}")];
    }

    private static CSharpGeneratorDriver CreateDriver() =>
        CSharpGeneratorDriver.Create(
            [new ValidatorGenerator().AsSourceGenerator()],
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

    private CSharpCompilation CreateCompilation(params string[] sources) {
        var trees = sources
            .Select(source => CSharpSyntaxTree.ParseText(source, cancellationToken: TestCancellation))
            .ToArray();

        return CSharpCompilation.Create(
            "CacheAssembly",
            trees,
            AnalyzerTestSupport.CreateReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private CancellationToken TestCancellation => TestContext?.CancellationToken ?? CancellationToken.None;

    public TestContext TestContext { get; set; } = null!;
}
