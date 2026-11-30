//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration.Tests;

/// <summary>
/// Covers <see cref="MigrationEngine"/>: safe codemods, untouched patterns, and report lines.
/// </summary>
[TestClass]
public sealed class MigrationEngineTests {
    private const string VALIDATOR_SOURCE = """
        using FluentValidation;

        public class User {
            public string Name { get; set; } = string.Empty;
        }

        public class UserValidator : AbstractValidator<User> {
            public UserValidator() {
                RuleFor(x => x.Name).NotEmpty().WithErrorCode("X1");
            }
        }
        """;

    [TestMethod]
    public void MigrateSource_ConvertsAbstractValidator_ToFluentValidator() {
        var migration = MigrationEngine.MigrateSource("UserValidator.cs", VALIDATOR_SOURCE);

        MSTestAssertions.That(() => migration.Changed.Should().BeTrue());
        MSTestAssertions.That(() => migration.NewText.Should().Contain("Validator<User>"));
        MSTestAssertions.That(() => migration.NewText.Should().Contain("protected override void Configure(ValidatorRuleBuilder<User> builder)"));
        MSTestAssertions.That(() => migration.NewText.Should().Contain("builder.RuleFor(x => x.Name, nameof(User.Name))"));
        MSTestAssertions.That(() => migration.NewText.Should().NotContain("AbstractValidator"));
        MSTestAssertions.That(() => migration.Converted.Should().HaveCount(3));
        MSTestAssertions.That(() => migration.Converted.Select(static finding => finding.Kind).Should()
            .Contain(MigrationFinding.ValidatorConverted)
            .And.Contain(MigrationFinding.RuleForMemberName)
            .And.Contain(MigrationFinding.WithCodeRenamed));
        MSTestAssertions.That(() => migration.Converted
            .Single(static finding => finding.Kind == MigrationFinding.ValidatorConverted).Detail.Should()
            .Contain("source validator"));
        MSTestAssertions.That(() => migration.Converted
            .Single(static finding => finding.Kind == MigrationFinding.RuleForMemberName).Detail.Should()
            .Contain("Jeninnet"));
    }

    [TestMethod]
    public void MigrateSource_RenamesWithErrorCode_ToWithCode() {
        var migration = MigrationEngine.MigrateSource("UserValidator.cs", VALIDATOR_SOURCE);
        var finding = migration.Converted.Single(static f => f.Kind == MigrationFinding.WithCodeRenamed);

        MSTestAssertions.That(() => finding.Line.Should().Be(9));
        MSTestAssertions.That(() => migration.NewText.Should().Contain(".WithCode(\"X1\")"));
        MSTestAssertions.That(() => migration.NewText.Should().NotContain("WithErrorCode"));
    }

    [TestMethod]
    public void MigrateSource_ConvertsRequired_ToNotNullWithTodo() {
        const string source = """
            using System.ComponentModel.DataAnnotations;

            public class Dto {
                [Required]
                public string? Title { get; set; }
            }
            """;

        var migration = MigrationEngine.MigrateSource("Dto.cs", source);

        MSTestAssertions.That(() => migration.Changed.Should().BeTrue());
        MSTestAssertions.That(() => migration.NewText.Should().Contain("[NotNull]"));
        MSTestAssertions.That(() => migration.NewText.Should().Contain("// TODO(Jeninnet)"));
        MSTestAssertions.That(() => migration.NewText.Should().NotContain("[Required]\n"));
        MSTestAssertions.That(() => migration.Converted.Should().HaveCount(1));
        MSTestAssertions.That(() => migration.Converted[0].Detail.Should().Contain("DataAnnotations"));
        MSTestAssertions.That(() => migration.Converted[0].Detail.Should().Contain("Jeninnet"));
        MSTestAssertions.That(() => migration.Converted[0].Line.Should().Be(4));
        MSTestAssertions.That(() => migration.NeedsReview.Should().HaveCount(1));
    }

    [TestMethod]
    public void MigrateSource_LeavesCustomCall_WithNeedsReview() {
        const string source = """
            using FluentValidation;

            public class UserValidator : AbstractValidator<User> {
                public UserValidator() {
                    RuleFor(x => x.Name).NotEmpty().Custom((value, context) => { });
                }
            }
            """;

        var migration = MigrationEngine.MigrateSource("UserValidator.cs", source);

        MSTestAssertions.That(() => migration.NewText.Should().Contain(".Custom("));
        MSTestAssertions.That(() => migration.NeedsReview.Should().HaveCount(1));
        MSTestAssertions.That(() => migration.NeedsReview[0].Line.Should().Be(5));
        MSTestAssertions.That(() => migration.NeedsReview[0].Detail.Should().Contain("Custom"));
    }

    [TestMethod]
    public void MigrateSource_LeavesParameterizedConstructor_Untouched() {
        const string source = """
            using FluentValidation;

            public class UserValidator : AbstractValidator<User> {
                public UserValidator(string connectionString) {
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("This constructor shape cannot become Jeninnet Configure"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("AbstractValidator<User>"));
        MSTestAssertions.That(() => first.NeedsReview.Should().HaveCount(1));
        MSTestAssertions.That(() => first.NeedsReview[0].Line.Should().Be(3));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_LeavesComplexSelector_WithNeedsReview() {
        const string source = """
            using FluentValidation;

            public class UserValidator : AbstractValidator<User> {
                public UserValidator() {
                    RuleFor(x => x.Name.Trim()).NotEmpty();
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("This rule pattern cannot be converted safely"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("RuleFor(x => x.Name.Trim())"));
        MSTestAssertions.That(() => first.NewText.Should().NotContain("builder.RuleFor"));
        MSTestAssertions.That(() => first.NeedsReview.Should().HaveCount(1));
        MSTestAssertions.That(() => first.NeedsReview[0].Line.Should().Be(5));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_ConvertsDottedPath_ToStringLiteral() {
        const string source = """
            using FluentValidation;

            public class UserValidator : AbstractValidator<User> {
                public UserValidator() {
                    RuleFor(x => x.Address.City).NotEmpty();
                }
            }
            """;

        var migration = MigrationEngine.MigrateSource("UserValidator.cs", source);

        MSTestAssertions.That(() => migration.NewText.Should().Contain("builder.RuleFor(x => x.Address.City, \"Address.City\")"));
    }

    [TestMethod]
    public void MigrateSource_IsIdempotent() {
        var first = MigrationEngine.MigrateSource("UserValidator.cs", VALIDATOR_SOURCE);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NewText.Should().Be(first.NewText));
        MSTestAssertions.That(() => second.Converted.Should().BeEmpty());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_ConvertsParameterizedConstructor_WithFieldInjectedRule() {
        const string source = """
            using FluentValidation;

            public class Customer {
                public string? Code { get; set; }
            }

            public interface ICodePolicy {
                bool IsAllowed(string? code);
            }

            public class CustomerValidator : AbstractValidator<Customer> {
                private readonly ICodePolicy _policy;

                public CustomerValidator(ICodePolicy policy) {
                    _policy = policy;
                    RuleFor(x => x.Code).Must(code => _policy.IsAllowed(code)).WithErrorCode("CODE");
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("CustomerValidator.cs", source);
        var second = MigrationEngine.MigrateSource("CustomerValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("public CustomerValidator(ICodePolicy policy)"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("_policy = policy;"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("builder.RuleFor(x => x.Code, nameof(Customer.Code))"));
        MSTestAssertions.That(() => first.NewText.Should().Contain(".WithCode(\"CODE\")"));
        MSTestAssertions.That(() => first.Converted.Select(static finding => finding.Kind).Should()
            .Contain(MigrationFinding.ConstructorRulesExtracted)
            .And.Contain(MigrationFinding.ValidatorConverted)
            .And.Contain(MigrationFinding.RuleForMemberName)
            .And.Contain(MigrationFinding.WithCodeRenamed));
        MSTestAssertions.That(() => first.NeedsReview.Should().BeEmpty());
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NewText.Should().Be(first.NewText));
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_LeavesParameterReference_InParameterizedConstructor() {
        const string source = """
            using FluentValidation;

            public class UserValidator : AbstractValidator<User> {
                public UserValidator(Func<string, bool> predicate) {
                    RuleFor(x => x.Name).Must(predicate);
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("This constructor shape cannot become Jeninnet Configure"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("AbstractValidator<User>"));
        MSTestAssertions.That(() => first.NeedsReview.Should().HaveCount(1));
        MSTestAssertions.That(() => first.NeedsReview[0].Detail.Should().Contain("constructor-local state"));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_AddsCustomAndTransformMarkers_Once() {
        const string source = """
            using FluentValidation;

            public class User {
                public string? Name { get; set; }
                public string? Code { get; set; }
            }

            public class UserValidator : AbstractValidator<User> {
                public UserValidator() {
                    RuleFor(x => x.Name).Custom((value, context) => { });
                    RuleFor(x => x.Code).Transform(value => value?.Trim()).NotEmpty();
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.NewText.Should().Contain("'Custom' has no direct Jeninnet equivalent"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("'Transform' has no Jeninnet equivalent"));
        MSTestAssertions.That(() => first.NeedsReview.Should().HaveCount(2));
        MSTestAssertions.That(() => first.NeedsReview.Select(static finding => finding.Line).Should().Equal(10, 11));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NewText.Should().Be(first.NewText));
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
        MSTestAssertions.That(() => CountOccurrences(second.NewText, "TODO(Jeninnet)").Should().Be(2));
    }

    [TestMethod]
    public void MigrateSource_ConvertsStackedAttributes_WithSingleTodo() {
        const string source = """
            using System.ComponentModel.DataAnnotations;

            public class Dto {
                [Required, StringLength(50), EmailAddress]
                public string? Email { get; set; }
            }
            """;

        var first = MigrationEngine.MigrateSource("Dto.cs", source);
        var second = MigrationEngine.MigrateSource("Dto.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("[NotNull, MaximumLength(50), Email]"));
        MSTestAssertions.That(() => CountOccurrences(first.NewText, "TODO(Jeninnet)").Should().Be(1));
        MSTestAssertions.That(() => first.Converted.Should().HaveCount(3));
        MSTestAssertions.That(() => first.Converted.Select(static finding => finding.Kind).Should()
            .Contain(MigrationFinding.RequiredConverted)
            .And.Contain(MigrationFinding.AttributeConverted));
        MSTestAssertions.That(() => first.NeedsReview.Should().HaveCount(3));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NewText.Should().Be(first.NewText));
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_ConvertsExplicitRuleSet_ToBuilderRuleSet() {
        const string source = """
            using FluentValidation;

            public class Customer {
                public string? Name { get; set; }
            }

            public class CustomerValidator : AbstractValidator<Customer> {
                public CustomerValidator() {
                    RuleSet("Admin", () => {
                        RuleFor(x => x.Name).NotEmpty();
                    });
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("CustomerValidator.cs", source);
        var second = MigrationEngine.MigrateSource("CustomerValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.NewText.Should().Contain("builder.RuleSet(\"Admin\", rules =>"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("rules.RuleFor(x => x.Name, nameof(Customer.Name))"));
        MSTestAssertions.That(() => first.Converted.Select(static finding => finding.Kind).Should()
            .Contain(MigrationFinding.RuleSetConverted)
            .And.Contain(MigrationFinding.RuleForMemberName)
            .And.Contain(MigrationFinding.ValidatorConverted));
        MSTestAssertions.That(() => first.NeedsReview.Should().BeEmpty());
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NewText.Should().Be(first.NewText));
    }

    [TestMethod]
    public void MigrateSource_ConvertsRangeAttribute_ToInclusiveBetween() {
        const string source = """
            using System.ComponentModel.DataAnnotations;

            public class Dto {
                [Range(1, 10)]
                public int Age { get; set; }
            }
            """;

        var first = MigrationEngine.MigrateSource("Dto.cs", source);
        var second = MigrationEngine.MigrateSource("Dto.cs", first.NewText);

        MSTestAssertions.That(() => first.NewText.Should().Contain("[InclusiveBetween(1, 10)]"));
        MSTestAssertions.That(() => first.Converted.Should().ContainSingle(static finding =>
            finding.Kind == MigrationFinding.AttributeConverted));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_MarksConstructorInitializer_Once() {
        const string source = """
            using FluentValidation;

            public class User {
                public string? Name { get; set; }
            }

            public class UserValidator : AbstractValidator<User> {
                public UserValidator() : base() {
                    RuleFor(x => x.Name).NotEmpty();
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("This constructor shape cannot become Jeninnet Configure"));
        MSTestAssertions.That(() => first.NewText.Should().Contain(": base()"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("AbstractValidator<User>"));
        MSTestAssertions.That(() => first.NeedsReview.Should().ContainSingle(static finding =>
            finding.Detail.Contains("base/this initializer", StringComparison.Ordinal)));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_MarksNonRuleConstructorStatements_Once() {
        const string source = """
            using FluentValidation;

            public class User {
                public string? Name { get; set; }
            }

            public class UserValidator : AbstractValidator<User> {
                public UserValidator() {
                    var prefix = "User";
                    RuleFor(x => x.Name).NotEmpty();
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("This constructor shape cannot become Jeninnet Configure"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("var prefix = \"User\";"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("AbstractValidator<User>"));
        MSTestAssertions.That(() => first.NeedsReview.Should().ContainSingle(static finding =>
            finding.Detail.Contains("statements Jeninnet Configure cannot preserve", StringComparison.Ordinal)));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_MarksConstructorLocalReferencedByRule_Once() {
        const string source = """
            using FluentValidation;

            public class User {
                public string? Name { get; set; }
            }

            public class UserValidator : AbstractValidator<User> {
                public UserValidator(string prefix) {
                    var message = prefix + " is required";
                    RuleFor(x => x.Name).WithMessage(message);
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("This constructor shape cannot become Jeninnet Configure"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("AbstractValidator<User>"));
        MSTestAssertions.That(() => first.NeedsReview.Should().ContainSingle(static finding =>
            finding.Detail.Contains("constructor-local state", StringComparison.Ordinal)));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_MarksMalformedRuleSet_Once() {
        const string source = """
            using FluentValidation;

            public class User {
                public string? Name { get; set; }
            }

            public class UserValidator : AbstractValidator<User> {
                public UserValidator() {
                    RuleSet("Admin", () => RuleFor(x => x.Name).NotEmpty());
                }
            }
            """;

        var first = MigrationEngine.MigrateSource("UserValidator.cs", source);
        var second = MigrationEngine.MigrateSource("UserValidator.cs", first.NewText);

        MSTestAssertions.That(() => first.Changed.Should().BeTrue());
        MSTestAssertions.That(() => first.NewText.Should().Contain("This rule pattern cannot be converted safely"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("RuleSet(\"Admin\", () => RuleFor"));
        MSTestAssertions.That(() => first.NeedsReview.Should().ContainSingle(static finding =>
            finding.Line == 9 && finding.Detail.Contains("RuleSet needs a name", StringComparison.Ordinal)));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NeedsReview.Should().BeEmpty());
    }

    [TestMethod]
    public void MigrateSource_ConvertsMultipleAttributeLists_WithOneMarkerPerList() {
        const string source = """
            using System.ComponentModel.DataAnnotations;

            public class Dto {
                [Required]
                [StringLength(20)]
                public string? Name { get; set; }
            }
            """;

        var first = MigrationEngine.MigrateSource("Dto.cs", source);
        var second = MigrationEngine.MigrateSource("Dto.cs", first.NewText);

        MSTestAssertions.That(() => first.NewText.Should().Contain("[NotNull]"));
        MSTestAssertions.That(() => first.NewText.Should().Contain("[MaximumLength(20)]"));
        MSTestAssertions.That(() => CountOccurrences(first.NewText, "TODO(Jeninnet)").Should().Be(2));
        MSTestAssertions.That(() => first.Converted.Should().HaveCount(2));
        MSTestAssertions.That(() => first.NeedsReview.Should().HaveCount(2));
        MSTestAssertions.That(() => second.Changed.Should().BeFalse());
        MSTestAssertions.That(() => second.NewText.Should().Be(first.NewText));
    }

    private static int CountOccurrences(string text, string value) {
        var count = 0;
        var index = 0;

        while((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0) {
            count++;
            index += value.Length;
        }

        return count;
    }
}
