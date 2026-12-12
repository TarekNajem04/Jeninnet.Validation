//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Analyzers.Tests.Emitter;

/// <summary>
/// End-to-end coverage for user-defined validation attributes: the generator must translate the
/// factory marker into a direct construction expression, and the emitted rule must execute with the
/// definition's metadata and the attribute's rule-set selection.
/// </summary>
[TestClass]
public sealed class UserDefinedAttributeRuleTests {
    private const string VALID_SOURCE =
        """
        using System.IO;
        using Jeninnet.Validation.Files;
        using Jeninnet.Validation.Formats;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using Jeninnet.Validation.Core;
        using Jeninnet.Validation.Fluent;
        using Jeninnet.Validation.Metadata;
        using Jeninnet.Validation.Rules;
        using Jeninnet.Validation.Sanitization;
        #nullable enable
        using System;
        using Jeninnet.Validation;
        using Jeninnet.Validation.Abstractions;
        using Jeninnet.Validation.Attributes;

        namespace P4_002
        {
            [ValidationAttributeRuleFactory(typeof(ReferencePrefixFactory))]
            public sealed class ReferencePrefixAttribute : ValidationAttribute
            {
                public ReferencePrefixAttribute(string prefix) => Prefix = prefix;

                public string Prefix { get; }
            }

            public sealed class ReferencePrefixFactory : IValidationAttributeRuleFactory
            {
                public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context)
                {
                    var prefix = context.GetArgument<string>("prefix")
                        ?? throw new InvalidOperationException("The prefix argument is required.");

                    return new UserDefinedRuleDefinition(
                        "Sample.ReferencePrefix",
                        value => value is string text && text.StartsWith(prefix, StringComparison.Ordinal),
                        errorMessage: "Reference must start with " + prefix + ".");
                }
            }

            [ValidationAttributeRuleFactory(typeof(InternalDepartmentFactory))]
            public sealed class InternalDepartmentAttribute : ValidationAttribute
            {
            }

            public sealed class InternalDepartmentFactory : IValidationAttributeRuleFactory
            {
                public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context) =>
                    new(
                        "Sample.InternalDepartment",
                        value => value is "Engineering",
                        errorCode: "department_not_allowed",
                        severity: ValidationErrorSeverity.Warning,
                        customState: "internal");
            }

            [Validate]
            public sealed class Request
            {
                [ReferencePrefix("JIN-")]
                public string? Reference { get; set; }

                [InternalDepartment(RuleSet = "Internal")]
                public string? Department { get; set; }
            }
        }
        """;

    [TestMethod]
    public void GeneratedValidator_WithUserDefinedAttributes_ExecutesBothFactories() {
        var cancellationToken = TestContext?.CancellationToken ?? CancellationToken.None;
        var (assembly, run) = Compile(VALID_SOURCE, "P4_002_ValidAssembly", cancellationToken);

        var generatedSource = string.Join(
            Environment.NewLine,
            run.Results.SelectMany(static result => result.GeneratedSources)
                .Select(static source => source.SourceText.ToString()));

        MSTestAssertions.That(() => generatedSource.Should().Contain(
            "new global::P4_002.ReferencePrefixFactory().CreateRule(new ValidationAttributeRuleContext("));
        MSTestAssertions.That(() => generatedSource.Should().NotContain("Activator.CreateInstance"));
        MSTestAssertions.That(() => generatedSource.Should().NotContain("MethodInfo"));

        var validatorType = assembly.GetType("P4_002.Validators.RequestValidator", throwOnError: true)!;
        var modelType = assembly.GetType("P4_002.Request", throwOnError: true)!;
        var validator = Activator.CreateInstance(validatorType)!;
        var model = Activator.CreateInstance(modelType)!;
        modelType.GetProperty("Reference")!.SetValue(model, "ABC-1");
        modelType.GetProperty("Department")!.SetValue(model, "Sales");

        var validate = validatorType.GetMethod("Validate", [modelType])!;
        object?[] arguments = [model];
        var result = (ValidationResult)validate.Invoke(validator, arguments)!;

        var referenceError = result.Errors.Single(static error => error.MemberName == "Reference");
        MSTestAssertions.That(() => referenceError.Message.Should().Be("Reference must start with JIN-."));
        MSTestAssertions.That(() => referenceError.MessageKey.Should().Be("Sample.ReferencePrefix"));

        var validateInternal = validatorType.GetMethods().Single(static method => {
            var parameters = method.GetParameters();
            if(method.Name != "Validate" || parameters is not { Length: 2 }) {
                return false;
            }

            var ruleSetParameter = parameters[1];
            return typeof(IEnumerable<string>).IsAssignableFrom(ruleSetParameter.ParameterType);
        });
        string[] ruleSets = ["Internal"];
        object?[] internalArguments = [model, ruleSets];
        var internalResult = (ValidationResult)validateInternal.Invoke(validator, internalArguments)!;

        var departmentError = internalResult.Errors.Single(static error => error.MemberName == "Department");
        MSTestAssertions.That(() => departmentError.MessageKey.Should().Be("Sample.InternalDepartment"));
        MSTestAssertions.That(() => departmentError.ErrorCode.Should().Be("department_not_allowed"));
        MSTestAssertions.That(() => departmentError.Severity.Should().Be(ValidationErrorSeverity.Warning));
        MSTestAssertions.That(() => departmentError.CustomState.Should().Be("internal"));
    }

    [TestMethod]
    public void Generator_WithFactoryOnBuiltInAttributeName_UsesFactoryInsteadOfBuiltInRule() {
        const string source =
            """
            using System.IO;
            using Jeninnet.Validation.Files;
            using Jeninnet.Validation.Formats;
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using Jeninnet.Validation.Core;
            using Jeninnet.Validation.Fluent;
            using Jeninnet.Validation.Metadata;
            using Jeninnet.Validation.Rules;
            using Jeninnet.Validation.Sanitization;
            #nullable enable
            using Jeninnet.Validation;
            using Jeninnet.Validation.Abstractions;
            using Jeninnet.Validation.Attributes;

            namespace P4_002_Precedence
            {
                [ValidationAttributeRuleFactory(typeof(Factory))]
                public sealed class NotEmptyAttribute : ValidationAttribute
                {
                }

                public sealed class Factory : IValidationAttributeRuleFactory
                {
                    public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context) =>
                        new("Sample.Precedence", static value => true, "Factory rule never fails.");
                }

                [Validate]
                public sealed class Model
                {
                    [NotEmpty]
                    public string? Value { get; set; }
                }
            }
            """;

        var cancellationToken = TestContext?.CancellationToken ?? CancellationToken.None;
        var (assembly, _) = Compile(source, "P4_002_PrecedenceAssembly", cancellationToken);

        var validatorType = assembly.GetType("P4_002_Precedence.Validators.ModelValidator", throwOnError: true)!;
        var modelType = assembly.GetType("P4_002_Precedence.Model", throwOnError: true)!;
        var validator = Activator.CreateInstance(validatorType)!;
        var model = Activator.CreateInstance(modelType)!;

        var validate = validatorType.GetMethod("Validate", [modelType])!;
        object?[] arguments = [model];
        var result = (ValidationResult)validate.Invoke(validator, arguments)!;

        MSTestAssertions.That(() => result.IsValid.Should().BeTrue(
            "the factory predicate must win over the built-in [NotEmpty] name mapping"));
    }

    [TestMethod]
    public void GeneratedUserDefinedRule_AndEquivalentFluentRule_ProduceIdenticalErrors() {
        const string source =
            """
            using System.IO;
            using Jeninnet.Validation.Files;
            using Jeninnet.Validation.Formats;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using Jeninnet.Validation.Metadata;
            using Jeninnet.Validation.Sanitization;
            #nullable enable
            using System;
            using Jeninnet.Validation;
            using Jeninnet.Validation.Abstractions;
            using Jeninnet.Validation.Attributes;
            using Jeninnet.Validation.Core;
            using Jeninnet.Validation.Fluent;
            using Jeninnet.Validation.Rules;

            namespace P4_002_Parity
            {
                [ValidationAttributeRuleFactory(typeof(SkuFactory))]
                public sealed class SkuAttribute : ValidationAttribute
                {
                    public SkuAttribute(string prefix, string? message = null) : base(message) => Prefix = prefix;

                    public string Prefix { get; }
                }

                public sealed class SkuFactory : IValidationAttributeRuleFactory
                {
                    public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context)
                    {
                        var prefix = context.GetArgument<string>(0)
                            ?? throw new InvalidOperationException("The prefix argument is required.");

                        return new UserDefinedRuleDefinition(
                            "Sample.Sku",
                            value => value is string text && text.StartsWith(prefix, StringComparison.Ordinal),
                            "SKU must start with SKU-.",
                            "sku_invalid",
                            ValidationErrorSeverity.Warning,
                            "catalog");
                    }
                }

                [Validate]
                public sealed class Model
                {
                    [Sku("SKU-", "SKU code is invalid.")]
                    public string? Code { get; set; }
                }

                public sealed class FluentModelValidator : Validator<Model>
                {
                    protected override void Configure(ValidatorRuleBuilder<Model> builder)
                    {
                        var rule = builder.RuleFor(static x => x.Code, nameof(Model.Code));
                        rule.AddRule(new MustRule<Model, string?>(
                            ValidatorFactory.Accessor<Model, string?>(
                                static x => x.Code,
                                nameof(Model.Code)),
                            static value => value is string text && text.StartsWith("SKU-", StringComparison.Ordinal),
                            "SKU must start with SKU-.",
                            "Sample.Sku"));
                        rule.WithMessage("SKU code is invalid.")
                            .WithCode("sku_invalid")
                            .WithSeverity(ValidationErrorSeverity.Warning)
                            .WithState("catalog");
                    }
                }

                public static class ParityHarness
                {
                    public static string Run()
                    {
                        var model = new Model { Code = "ABC-1" };
                        var generated = new Validators.ModelValidator().Validate(model);
                        var fluent = new FluentModelValidator().Validate(model);

                        if(generated.IsValid != fluent.IsValid)
                        {
                            return "IsValid differs.";
                        }

                        if(generated.Errors.Count != fluent.Errors.Count)
                        {
                            return $"Error counts differ: {generated.Errors.Count} vs {fluent.Errors.Count}.";
                        }

                        for(var i = 0; i < generated.Errors.Count; i++)
                        {
                            var left = generated.Errors[i];
                            var right = fluent.Errors[i];

                            if(left.MemberName != right.MemberName)
                            {
                                return $"Error {i} member differs: '{left.MemberName}' vs '{right.MemberName}'.";
                            }

                            if(left.MessageKey != right.MessageKey)
                            {
                                return $"Error {i} key differs: '{left.MessageKey}' vs '{right.MessageKey}'.";
                            }

                            if(left.Message != right.Message)
                            {
                                return $"Error {i} message differs: '{left.Message}' vs '{right.Message}'.";
                            }

                            if(left.ErrorCode != right.ErrorCode)
                            {
                                return $"Error {i} code differs: '{left.ErrorCode}' vs '{right.ErrorCode}'.";
                            }

                            if(left.Severity != right.Severity)
                            {
                                return $"Error {i} severity differs: '{left.Severity}' vs '{right.Severity}'.";
                            }

                            if(!Equals(left.CustomState, right.CustomState))
                            {
                                return $"Error {i} state differs: '{left.CustomState}' vs '{right.CustomState}'.";
                            }
                        }

                        return string.Empty;
                    }
                }
            }
            """;

        var cancellationToken = TestContext?.CancellationToken ?? CancellationToken.None;
        var (assembly, _) = Compile(source, "P4_002_ParityAssembly", cancellationToken);
        var harness = assembly.GetType("P4_002_Parity.ParityHarness", throwOnError: true)!;
        var report = (string)harness.GetMethod("Run")!.Invoke(null, null)!;

        MSTestAssertions.That(() => report.Should().BeEmpty());
    }

    [TestMethod]
    public void Generator_WithInvalidFactory_ReportsVAL0035() {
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
            using Jeninnet.Validation.Core;
            using Jeninnet.Validation.Fluent;
            using Jeninnet.Validation.Metadata;
            using Jeninnet.Validation.Rules;
            using Jeninnet.Validation.Sanitization;
            #nullable enable
            using Jeninnet.Validation.Abstractions;
            using Jeninnet.Validation.Attributes;

            namespace P4_002_Diagnostics
            {
                [ValidationAttributeRuleFactory(typeof(string))]
                public sealed class BadFactoryAttribute : ValidationAttribute
                {
                }

                [Validate]
                public sealed class Model
                {
                    [BadFactory]
                    public string? Value { get; set; }
                }
            }
            """;

        var diagnostics = RunGenerator(source);

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0035").Should().Be(1));
    }

    [TestMethod]
    public void Generator_WithUnmarkedValidationBase_ReportsVAL0036() {
        const string source =
            """
            using System.IO;
            using Jeninnet.Validation.Files;
            using Jeninnet.Validation.Formats;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using Jeninnet.Validation;
            using Jeninnet.Validation.Core;
            using Jeninnet.Validation.Fluent;
            using Jeninnet.Validation.Metadata;
            using Jeninnet.Validation.Rules;
            using Jeninnet.Validation.Sanitization;
            #nullable enable
            using System;
            using Jeninnet.Validation.Abstractions;
            using Jeninnet.Validation.Attributes;

            namespace P4_002_Diagnostics
            {
                [ValidationAttributeRuleFactory(typeof(Factory))]
                public sealed class NotAValidationAttribute : Attribute
                {
                }

                public sealed class Factory : IValidationAttributeRuleFactory
                {
                    public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context) =>
                        new("Sample.Never", static _ => true);
                }

                [Validate]
                public sealed class Model
                {
                    [NotAValidation]
                    public string? Value { get; set; }
                }
            }
            """;

        var diagnostics = RunGenerator(source);

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0036").Should().Be(1));
    }

    [TestMethod]
    public void Generator_WithUnsupportedArgument_ReportsVAL0036() {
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
            using Jeninnet.Validation.Core;
            using Jeninnet.Validation.Fluent;
            using Jeninnet.Validation.Metadata;
            using Jeninnet.Validation.Rules;
            using Jeninnet.Validation.Sanitization;
            #nullable enable
            using Jeninnet.Validation.Abstractions;
            using Jeninnet.Validation.Attributes;

            namespace P4_002_Diagnostics
            {
                [ValidationAttributeRuleFactory(typeof(Factory))]
                public sealed class ArrayArgumentAttribute : ValidationAttribute
                {
                    public ArrayArgumentAttribute(params string[] values) => Values = values;

                    public string[] Values { get; }
                }

                public sealed class Factory : IValidationAttributeRuleFactory
                {
                    public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context) =>
                        new("Sample.Never", static _ => true);
                }

                [Validate]
                public sealed class Model
                {
                    [ArrayArgument("a", "b")]
                    public string? Value { get; set; }
                }
            }
            """;

        var diagnostics = RunGenerator(source);

        MSTestAssertions.That(() => diagnostics.Count(static diagnostic => diagnostic.Id == "VAL0036").Should().Be(1));
    }

    private static (Assembly Assembly, GeneratorDriverRunResult Run) Compile(
        string source,
        string assemblyName,
        CancellationToken cancellationToken) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken);
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [syntaxTree],
            CreateReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var outputCompilation,
            out var generatorDiagnostics,
            cancellationToken);

        MSTestAssertions.That(() => generatorDiagnostics.Should().BeEmpty(
            string.Join(Environment.NewLine, generatorDiagnostics.Select(static diagnostic => diagnostic.ToString()))));

        var compilationErrors = outputCompilation.GetDiagnostics(cancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToImmutableArray();
        MSTestAssertions.That(() => compilationErrors.Should().BeEmpty(
            string.Join(Environment.NewLine, compilationErrors.Select(static diagnostic => diagnostic.ToString()))));

        using var stream = new MemoryStream();
        var emit = outputCompilation.Emit(stream, cancellationToken: cancellationToken);
        MSTestAssertions.That(() => emit.Success.Should().BeTrue(
            string.Join(Environment.NewLine, emit.Diagnostics.Select(static diagnostic => diagnostic.ToString()))));

        return (Assembly.Load(stream.ToArray()), driver.GetRunResult());
    }

    private static ImmutableArray<Diagnostic> RunGenerator(string source) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "P4_002_DiagnosticsAssembly",
            [syntaxTree],
            CreateReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization")
                .WithNullableContextOptions(NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ValidatorGenerator());
        driver = driver.RunGenerators(compilation);

        return driver.GetRunResult().Diagnostics;
    }

    private static MetadataReference[] CreateReferences() {
        var requiredAssemblies = new[] {
            typeof(Jeninnet.Validation.Abstractions.UserDefinedRuleDefinition).Assembly,
            typeof(Jeninnet.Validation.Attributes.ValidateAttribute).Assembly,
            typeof(Jeninnet.Validation.DataAnnotations.JeninnetValidatableAttribute).Assembly,
            typeof(Jeninnet.Validation.Rules.UserDefinedAttributeRule<,>).Assembly
        };

        return [
            ..requiredAssemblies
                .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location))
                .Concat(AppDomain.CurrentDomain
                    .GetAssemblies()
                    .Where(static assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                    .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location)))
                .GroupBy(static reference => reference.Display, StringComparer.Ordinal)
                .Select(static group => group.First())
        ];
    }

    public TestContext TestContext { get; set; } = null!;
}
