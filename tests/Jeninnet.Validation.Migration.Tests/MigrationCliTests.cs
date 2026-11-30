//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration.Tests;

/// <summary>
/// Covers <see cref="MigrationCli"/> exit codes: 0 success, 1 pending/error, 2 usage.
/// </summary>
[TestClass]
public sealed class MigrationCliTests {
    private const string VALIDATOR_SOURCE = """
        using FluentValidation;

        public class User {
            public string Name { get; set; } = string.Empty;
        }

        public class UserValidator : AbstractValidator<User> {
            public UserValidator() {
                RuleFor(x => x.Name).NotEmpty();
            }
        }
        """;

    private const string CLEAN_SOURCE = """
        public class UserValidator : Validator<User> {
            protected override void Configure(ValidatorRuleBuilder<User> builder) {
                builder.RuleFor(static x => x.Name, nameof(User.Name)).NotEmpty();
            }
        }
        """;

    [TestMethod]
    public void Run_Analyze_WritesMarkdownReport() {
        var directory = CreateWorkspace(("UserValidator.cs", VALIDATOR_SOURCE));
        var report = Path.Combine(directory, "report.md");

        try {
            var exit = RunCli(out var output, "migrate", "analyze", directory, "--output", report);

            MSTestAssertions.That(() => exit.Should().Be(0));
            MSTestAssertions.That(() => File.Exists(report).Should().BeTrue());
            MSTestAssertions.That(() => File.ReadAllText(report).Should().Contain("# Jeninnet migration report"));
            MSTestAssertions.That(() => File.ReadAllText(report).Should().Contain("rulefor-member-name"));
            MSTestAssertions.That(() => output.Should().Contain("report.md"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_AnalyzeCheck_FailsWhenChangesPending() {
        var directory = CreateWorkspace(("UserValidator.cs", VALIDATOR_SOURCE));

        try {
            var exit = RunCli(out _, "migrate", "analyze", directory, "--check");

            MSTestAssertions.That(() => exit.Should().Be(1));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_AnalyzeCheck_PassesOnCLEAN_SOURCEs() {
        var directory = CreateWorkspace(("UserValidator.cs", CLEAN_SOURCE));

        try {
            var exit = RunCli(out _, "migrate", "analyze", directory, "--check");

            MSTestAssertions.That(() => exit.Should().Be(0));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_ApplyDryRun_WritesNothing() {
        var directory = CreateWorkspace(("UserValidator.cs", VALIDATOR_SOURCE));
        var file = Path.Combine(directory, "UserValidator.cs");

        try {
            var exit = RunCli(out var output, "migrate", "apply", directory, "--dry-run");

            MSTestAssertions.That(() => exit.Should().Be(0));
            MSTestAssertions.That(() => File.ReadAllText(file).Should().Be(VALIDATOR_SOURCE));
            MSTestAssertions.That(() => output.Should().Contain("Would change"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_Apply_RewritesFilesInPlace() {
        var directory = CreateWorkspace(("UserValidator.cs", VALIDATOR_SOURCE));
        var file = Path.Combine(directory, "UserValidator.cs");

        try {
            var exit = RunCli(out _, "migrate", "apply", directory);

            MSTestAssertions.That(() => exit.Should().Be(0));
            MSTestAssertions.That(() => File.ReadAllText(file).Should().Contain("Validator<User>"));
            MSTestAssertions.That(() => File.ReadAllText(file).Should().Contain("nameof(User.Name)"));

            var second = RunCli(out _, "migrate", "apply", directory, "--check");

            MSTestAssertions.That(() => second.Should().Be(0));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    private const string EXPANDED_CONSTRUCTOR_SOURCE = """
        using FluentValidation;

        public class Customer {
            public string? Name { get; set; }
        }

        public interface INamePolicy {
            bool IsAllowed(string? name);
        }

        public class CustomerValidator : AbstractValidator<Customer> {
            private readonly INamePolicy _policy;

            public CustomerValidator(INamePolicy policy) {
                _policy = policy;
                RuleFor(x => x.Name).Must(name => _policy.IsAllowed(name)).WithErrorCode("NAME");
            }
        }
        """;

    private const string EXPANDED_RULESET_SOURCE = """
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

    private const string EXPANDED_ESCAPE_SOURCE = """
        using FluentValidation;

        public class Customer {
            public string? Name { get; set; }
        }

        public class CustomerValidator : AbstractValidator<Customer> {
            public CustomerValidator() {
                RuleFor(x => x.Name).Custom((value, context) => { });
            }
        }
        """;

    private const string EXPANDED_ATTRIBUTE_SOURCE = """
        using System.ComponentModel.DataAnnotations;

        public class Dto {
            [Required, StringLength(50), EmailAddress]
            public string? Email { get; set; }
        }
        """;

    [TestMethod]
    public void Run_Apply_IsIdempotentForExpandedPatterns() {
        var directory = CreateWorkspace(
            ("ConstructorValidator.cs", EXPANDED_CONSTRUCTOR_SOURCE),
            ("RuleSets.cs", EXPANDED_RULESET_SOURCE),
            ("Escapes.cs", EXPANDED_ESCAPE_SOURCE),
            ("Attributes.cs", EXPANDED_ATTRIBUTE_SOURCE));

        try {
            var first = RunCli(out _, "migrate", "apply", directory);

            MSTestAssertions.That(() => first.Should().Be(0));

            var afterFirst = Directory.GetFiles(directory, "*.cs")
                .ToDictionary(file => Path.GetFileName(file) ?? string.Empty, File.ReadAllText, StringComparer.Ordinal);
            var second = RunCli(out var secondOutput, "migrate", "apply", directory);

            MSTestAssertions.That(() => second.Should().Be(0));
            MSTestAssertions.That(() => secondOutput.Should().Contain("Done: 0 file(s) changed"));
            MSTestAssertions.That(() => Directory.GetFiles(directory, "*.cs")
                .ToDictionary(file => Path.GetFileName(file) ?? string.Empty, File.ReadAllText, StringComparer.Ordinal)
                .Should().BeEquivalentTo(afterFirst));

            var check = RunCli(out _, "migrate", "apply", directory, "--check");

            MSTestAssertions.That(() => check.Should().Be(0));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_ApplyCheck_WritesNothingForExpandedPatterns() {
        var directory = CreateWorkspace(
            ("ConstructorValidator.cs", EXPANDED_CONSTRUCTOR_SOURCE),
            ("Attributes.cs", EXPANDED_ATTRIBUTE_SOURCE));

        try {
            var exit = RunCli(out var output, "migrate", "apply", directory, "--check");

            MSTestAssertions.That(() => exit.Should().Be(1));
            MSTestAssertions.That(() => output.Should().Contain("Would change"));
            MSTestAssertions.That(() => File.ReadAllText(Path.Combine(directory, "ConstructorValidator.cs"))
                .Should().Be(EXPANDED_CONSTRUCTOR_SOURCE));
            MSTestAssertions.That(() => File.ReadAllText(Path.Combine(directory, "Attributes.cs"))
                .Should().Be(EXPANDED_ATTRIBUTE_SOURCE));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_AnalyzeCheck_ReportsNeedsReviewForUnconvertedPattern() {
        var directory = CreateWorkspace(("Escapes.cs", EXPANDED_ESCAPE_SOURCE));
        var report = Path.Combine(directory, "report.json");

        try {
            var exit = RunCli(out _, "migrate", "analyze", directory, "--format", "json", "--output", report, "--check");

            MSTestAssertions.That(() => exit.Should().Be(1));
            MSTestAssertions.That(() => File.Exists(report).Should().BeTrue());
            MSTestAssertions.That(() => File.ReadAllText(report).Should().Contain("\"kind\": \"needs-review\""));
            MSTestAssertions.That(() => File.ReadAllText(report).Should().Contain("\"line\": 9"));

            var plain = RunCli(out _, "migrate", "analyze", directory);

            MSTestAssertions.That(() => plain.Should().Be(0));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_UnknownCommand_ReturnsUsageError() {
        var exit = RunCli(out _, "migrate", "bogus");

        MSTestAssertions.That(() => exit.Should().Be(2));
    }

    private static string CreateWorkspace(params (string Name, string Content)[] files) {
        var directory = Path.Combine(Path.GetTempPath(), "Jeninnet.Migration.Tests", Path.GetRandomFileName());
        Directory.CreateDirectory(directory);

        foreach(var (name, content) in files) {
            File.WriteAllText(Path.Combine(directory, name), content);
        }

        return directory;
    }

    private static int RunCli(out string output, params string[] args) {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var originalOut = Console.Out;
        var originalError = Console.Error;
        Console.SetOut(writer);
        Console.SetError(writer);

        try {
            return MigrationCli.Run(args);
        }
        finally {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
            output = writer.ToString();
        }
    }
}
