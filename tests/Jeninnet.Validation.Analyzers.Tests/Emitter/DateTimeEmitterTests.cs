//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Analyzers.Tests.Emitter;

[TestClass]
public class DateTimeEmitterTests {
    [TestMethod]
    public void DateTimeRuleEmitterTest() {
        const string source =
            """
            using System.IO;
            using Jeninnet.Validation.Files;
            using Jeninnet.Validation.Formats;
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
            using System;
            using Jeninnet.Validation.Attributes;

            namespace TestNamespace;

            [Validate]
            public class Appointment
            {
                [After("2023-01-01")]
                public DateTime StartTime { get; set; }

                [Before("2023-12-31")]
                public DateTimeOffset EndTime { get; set; }

                [After("2023-01-01")]
                public DateOnly StartDate { get; set; }

                [Before("14:30")]
                public TimeOnly EndTimeOfDay { get; set; }

                [After("2023-01-01T00:00:00+02:00")]
                public DateTime OffsetDateTime { get; set; }
            }
            """;

        var generatedCode = GetGeneratedCode(source, "TestNamespace.Appointment");

        MSTestAssertions.That(() => generatedCode.Should().Contain(
            "new AfterRule<Appointment, System.DateTime>(ValidatorFactory.Accessor<Appointment, System.DateTime>(x => x.StartTime, \"StartTime\"), " +
            "global::System.DateTime.Parse(\"2023-01-01T00:00:00.0000000\", global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.RoundtripKind), null)"));

        MSTestAssertions.That(() => generatedCode.Should().Contain(
            "new BeforeRule<Appointment, System.DateTimeOffset>(ValidatorFactory.Accessor<Appointment, System.DateTimeOffset>(x => x.EndTime, \"EndTime\"), " +
            "global::System.DateTimeOffset.Parse(\"2023-12-31T00:00:00.0000000+00:00\", global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.AssumeUniversal), null)"));

        MSTestAssertions.That(() => generatedCode.Should().Contain(
            "new AfterRule<Appointment, System.DateOnly>(ValidatorFactory.Accessor<Appointment, System.DateOnly>(x => x.StartDate, \"StartDate\"), " +
            "global::System.DateOnly.Parse(\"2023-01-01\", global::System.Globalization.CultureInfo.InvariantCulture), null)"));

        MSTestAssertions.That(() => generatedCode.Should().Contain(
            "new BeforeRule<Appointment, System.TimeOnly>(ValidatorFactory.Accessor<Appointment, System.TimeOnly>(x => x.EndTimeOfDay, \"EndTimeOfDay\"), " +
            "global::System.TimeOnly.Parse(\"14:30:00.0000000\", global::System.Globalization.CultureInfo.InvariantCulture), null)"));

        MSTestAssertions.That(() => generatedCode.Should().Contain(
            "new AfterRule<Appointment, System.DateTime>(ValidatorFactory.Accessor<Appointment, System.DateTime>(x => x.OffsetDateTime, \"OffsetDateTime\"), " +
            "global::System.DateTime.Parse(\"2022-12-31T22:00:00.0000000Z\", global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.RoundtripKind), null)"));
    }

    private static string GetGeneratedCode(string source, string typeName) {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);

        var references = new[]
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Attributes.ValidateAttribute).Assembly.Location),
            MetadataReference.CreateFromFile(AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "System.Runtime").Location),
            MetadataReference.CreateFromFile(typeof(DateTime).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(DateTimeOffset).Assembly.Location),
        };

        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithUsings("System", "System.Collections.Generic", "System.Threading", "System.Threading.Tasks", "Jeninnet.Validation", "Jeninnet.Validation.Attributes", "Jeninnet.Validation.Core", "Jeninnet.Validation.Fluent", "Jeninnet.Validation.Metadata", "Jeninnet.Validation.Rules", "Jeninnet.Validation.Sanitization"));

        var symbol = compilation.GetTypeByMetadataName(typeName) ?? throw new ArgumentException($"Type {typeName} not found in compilation");

        var descriptor = ValidatorMetadataBuilder.TryBuildValidatorDescriptor(symbol) ?? throw new InvalidOperationException("Failed to build ValidatorDescriptor");
        return ValidatorEmitter.Emit(descriptor);
    }
}
