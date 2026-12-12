//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Generator;

/// <summary>
/// Covers the generated attribute path for the email, URL, and phone policy options.
/// </summary>
[TestClass]
public sealed class GeneratedFormatPolicyTests {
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

        namespace FormatPolicyModels;

        [Validate("FormatPolicyModels")]
        public sealed class Contact {
            [Email(Mode = EmailMode.Html5)]
            public string? Email { get; set; }

            [Url(Policy = UrlPolicy.HttpOrHttps)]
            public string? Website { get; set; }

            [Phone(Policy = PhonePolicy.E164)]
            public string? Phone { get; set; }
        }
        """;

    [TestMethod]
    public void GeneratedPolicies_ExecuteTheSelectedGrammar() {
        var generated = BuildGenerated();
        var model = generated.Create();

        generated.Set(model, "Email", "user@localhost");
        generated.Set(model, "Website", "https://example.com");
        generated.Set(model, "Phone", "+14155552671");
        ValidationAssert.IsValid(generated.Validate(model));

        generated.Set(model, "Email", "bad");
        generated.Set(model, "Website", "ftp://example.com");
        generated.Set(model, "Phone", "14155552671");
        var invalid = generated.Validate(model);
        ValidationAssert.HasError(invalid, "Email");
        ValidationAssert.HasError(invalid, "Website");
        ValidationAssert.HasError(invalid, "Phone");
    }

    [TestMethod]
    public void GeneratedPolicies_ExposeTheSelectedPolicyInTheDescriptor() {
        var generated = BuildGenerated();
        var descriptor = generated.Describe();

        MSTestAssertions.That(() => descriptor.RulesForMember("Email").Single().Parameters["Mode"].Should().Be(EmailMode.Html5));
        MSTestAssertions.That(() => descriptor.RulesForMember("Website").Single().Parameters["Policy"].Should().Be(UrlPolicy.HttpOrHttps));
        MSTestAssertions.That(() => descriptor.RulesForMember("Phone").Single().Parameters["Policy"].Should().Be(PhonePolicy.E164));
    }

    [TestMethod]
    public void NonDefaultPolicies_AreServerOnlyInClientRules() {
        var generated = BuildGenerated();
        var json = ClientRulesWriter.WriteToString([generated.Describe()]);
        var document = JsonNode.Parse(json)!;
        var members = document["validators"]![0]!["members"]!.AsArray();

        foreach(var memberName in new[] { "Email", "Website", "Phone" }) {
            var rule = members
                .Single(member => member!["name"]!.GetValue<string>() == memberName)!["rules"]!
                .AsArray()
                .Single()!;

            MSTestAssertions.That(() => rule["serverOnly"]!.GetValue<bool>().Should().BeTrue());
        }
    }

    [TestMethod]
    public void GeneratedSource_UsesThePolicyInitializer() {
        var run = RunGenerator(SOURCE);
        var text = string.Join(Environment.NewLine, run.Trees.Select(static tree => tree.ToString()));

        MSTestAssertions.That(() => text.Should().Contain("global::Jeninnet.Validation.Rules.EmailMode.Html5"));
        MSTestAssertions.That(() => text.Should().Contain("global::Jeninnet.Validation.Rules.UrlPolicy.HttpOrHttps"));
        MSTestAssertions.That(() => text.Should().Contain("global::Jeninnet.Validation.Rules.PhonePolicy.E164", text));
        MSTestAssertions.That(() => text.Should().Contain("{ Mode = "));
        MSTestAssertions.That(() => text.Should().Contain("{ Policy = "));
    }

    private static (IEnumerable<SyntaxTree> Trees, IReadOnlyList<Diagnostic> Diagnostics) RunGenerator(string source) {
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        return (result.GeneratedTrees, [.. result.Diagnostics]);
    }

    private static GeneratedContact BuildGenerated() {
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
        var modelType = assembly.GetType("FormatPolicyModels.Contact", throwOnError: true)!;
        var validatorType = assembly.GetType("FormatPolicyModels.ContactValidator", throwOnError: true)!;

        return new GeneratedContact(modelType, validatorType, Activator.CreateInstance(validatorType)!);
    }

    private static CSharpCompilation CreateCompilation(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
                                  .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                                  .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                                  .Cast<MetadataReference>()
                                  .ToArray();

        return CSharpCompilation.Create(
            $"FormatPolicyAssembly_{Guid.NewGuid():N}",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));
    }

    private sealed class GeneratedContact(Type modelType, Type validatorType, object validator) {
        private readonly object _model = Activator.CreateInstance(modelType)!;

        public object Create() => _model;

        public void Set(object model, string property, object? value) =>
            modelType.GetProperty(property)!.SetValue(model, value);

        public ValidationResult Validate(object model) =>
            (ValidationResult)validatorType.GetMethod("Validate", [modelType])!.Invoke(validator, [model])!;

        public IValidationDescriptor Describe() =>
            ((IValidationDescriptorProvider)validator).Describe();
    }
}
