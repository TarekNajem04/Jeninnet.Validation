//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Analyzers.Tests.Diagnostics;

[TestClass]
public sealed class UniqueItemsDiagnosticsTests {
    public TestContext TestContext { get; set; } = null!;
    [TestMethod]
    public void UniqueItems_OnNonCollection_ReportsIncompatibleType() {
        const string source =
            """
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

            namespace TestNamespace;

            [Validate]
            public class User
            {
                [UniqueItems]
                public string? Name { get; set; }
            }
            """;

        var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.CancellationToken);
        var references = new[]
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Attributes.ValidateAttribute).Assembly.Location),
            MetadataReference.CreateFromFile(AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "System.Runtime").Location),
        };

        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization"));

        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        _ = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var _,
            out var diagnostics,
            TestContext.CancellationToken);

        MSTestAssertions.That(() => diagnostics.Should().Contain(d =>
            d.Id == "VAL0002" &&
            d.Severity == DiagnosticSeverity.Error &&
            d.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("UniqueItems", StringComparison.Ordinal)));
    }
}
