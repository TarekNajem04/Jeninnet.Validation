//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Migration.Tests;

[TestClass]
public sealed class CoverageCliTests {
    private const string RULES_JSON = """
        {
          "schemaVersion": "1.0",
          "validators": [
            {
              "name": "Sample.UserValidator",
              "type": "Sample.User",
              "members": [
                { "name": "Email", "rules": [ { "rule": "Email" } ] },
                { "name": "Name", "rules": [ { "rule": "NotEmpty" } ] },
                { "name": "Age", "rules": [ { "rule": "InclusiveBetween" } ] }
              ]
            }
          ]
        }
        """;

    [TestMethod]
    public void Coverage_ReportsCoveredMemberOnlyAndUncoveredRules() {
        var directory = CreateWorkspace(
            RULES_JSON,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "Passed"),
            ("Sample.UserValidatorTests", "Validate_Name_Invalid_ReturnsError", "Passed"));

        var (exitCode, output) = Run(
            "coverage",
            "--rules", Path.Combine(directory, "rules.json"),
            "--trx", directory,
            "--json");

        MSTestAssertions.That(() => exitCode.Should().Be(0));

        var root = JsonElement.Parse(output);
        var summary = root.GetProperty("summary");
        MSTestAssertions.That(() => summary.GetProperty("members").GetInt32().Should().Be(3));
        MSTestAssertions.That(() => summary.GetProperty("membersCovered").GetInt32().Should().Be(2));
        MSTestAssertions.That(() => summary.GetProperty("rules").GetInt32().Should().Be(3));
        MSTestAssertions.That(() => summary.GetProperty("rulesCovered").GetInt32().Should().Be(1));
        MSTestAssertions.That(() => summary.GetProperty("rulesMemberOnly").GetInt32().Should().Be(1));
        MSTestAssertions.That(() => summary.GetProperty("rulesUncovered").GetInt32().Should().Be(1));
        MSTestAssertions.That(() => summary.GetProperty("exercisedPercent").GetDouble().Should().Be(66.67));

        var email = FindMember(root, "Email");
        MSTestAssertions.That(() => email.GetProperty("status").GetString().Should().Be("covered"));
        var emailRule = email.GetProperty("rules")[0];
        MSTestAssertions.That(() => emailRule.GetProperty("status").GetString().Should().Be("covered"));
        MSTestAssertions.That(() => emailRule.GetProperty("tests")[0].GetString().Should().Contain("Validate_Email_"));

        var name = FindMember(root, "Name");
        MSTestAssertions.That(() => name.GetProperty("status").GetString().Should().Be("covered"));
        MSTestAssertions.That(() => name.GetProperty("rules")[0].GetProperty("status").GetString().Should().Be("memberOnly"));

        var age = FindMember(root, "Age");
        MSTestAssertions.That(() => age.GetProperty("status").GetString().Should().Be("uncovered"));
        MSTestAssertions.That(() => age.GetProperty("rules")[0].GetProperty("status").GetString().Should().Be("uncovered"));
    }

    [TestMethod]
    public void Coverage_FailedTestStillExercisesTheRule() {
        var directory = CreateWorkspace(
            RULES_JSON,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "Failed"));

        var (exitCode, output) = Run(
            "coverage",
            "--rules", Path.Combine(directory, "rules.json"),
            "--trx", Path.Combine(directory, "results.trx"),
            "--json");

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        var summary = JsonElement.Parse(output).GetProperty("summary");
        MSTestAssertions.That(() => summary.GetProperty("rulesCovered").GetInt32().Should().Be(1));
    }

    [TestMethod]
    public void Coverage_ThresholdFailsBelowTheRequiredPercentage() {
        var directory = CreateWorkspace(
            RULES_JSON,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "Passed"),
            ("Sample.UserValidatorTests", "Validate_Name_Invalid_ReturnsError", "Passed"));

        var (exitCode, output) = Run(
            "coverage",
            "--rules", Path.Combine(directory, "rules.json"),
            "--trx", directory,
            "--fail-under", "100");

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("66.67%"));
        MSTestAssertions.That(() => output.Should().Contain("below the required 100%"));
    }

    [TestMethod]
    public void Coverage_IgnoreFileExcludesIntentionalGaps() {
        var directory = CreateWorkspace(
            RULES_JSON,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "Passed"),
            ("Sample.UserValidatorTests", "Validate_Name_Invalid_ReturnsError", "Passed"));
        var ignore = WriteFile(directory, "coverage.ignore", """
            # Age is covered by an integration test that does not use TRX.
            *|Age|*
            """);

        var (exitCode, output) = Run(
            "coverage",
            "--rules", Path.Combine(directory, "rules.json"),
            "--trx", directory,
            "--ignore", ignore,
            "--fail-under", "100",
            "--json");

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        var summary = JsonElement.Parse(output).GetProperty("summary");
        MSTestAssertions.That(() => summary.GetProperty("rulesIgnored").GetInt32().Should().Be(1));
        MSTestAssertions.That(() => summary.GetProperty("rules").GetInt32().Should().Be(2));
        MSTestAssertions.That(() => summary.GetProperty("exercisedPercent").GetDouble().Should().Be(100));
    }

    [TestMethod]
    public void Coverage_MissingRequiredArguments_ReturnsUsageError() {
        var (exitCode, output) = Run("coverage");

        MSTestAssertions.That(() => exitCode.Should().Be(2));
        MSTestAssertions.That(() => output.Should().Contain("Both '--rules' and '--trx' are required."));
    }

    [TestMethod]
    public void Coverage_InvalidThreshold_ReturnsUsageError() {
        var (exitCode, output) = Run(
            "coverage",
            "--rules", "rules.json",
            "--trx", "results.trx",
            "--fail-under", "101");

        MSTestAssertions.That(() => exitCode.Should().Be(2));
        MSTestAssertions.That(() => output.Should().Contain("between 0 and 100"));
    }

    [TestMethod]
    public void Coverage_MissingRulesFile_ReturnsOne() {
        var directory = CreateWorkspace(
            RULES_JSON,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "Passed"));

        var (exitCode, output) = Run(
            "coverage",
            "--rules", Path.Combine(directory, "missing.json"),
            "--trx", Path.Combine(directory, "results.trx"));

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("does not exist"));
    }

    [TestMethod]
    public void Coverage_NoExecutedTests_ReturnsOne() {
        var directory = CreateWorkspace(
            RULES_JSON,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "NotExecuted"));

        var (exitCode, output) = Run(
            "coverage",
            "--rules", Path.Combine(directory, "rules.json"),
            "--trx", Path.Combine(directory, "results.trx"));

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("No executed tests"));
    }

    [TestMethod]
    public void Coverage_EmptyRulesDocument_ReturnsOne() {
        var directory = CreateWorkspace(
            """
            {
              "schemaVersion": "1.0",
              "validators": [
                { "name": "Sample.UserValidator", "members": [] }
              ]
            }
            """,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "Passed"));

        var (exitCode, output) = Run(
            "coverage",
            "--rules", Path.Combine(directory, "rules.json"),
            "--trx", Path.Combine(directory, "results.trx"));

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("no rules to map"));
    }

    [TestMethod]
    public void Coverage_OutputIsDeterministic() {
        var directory = CreateWorkspace(
            RULES_JSON,
            ("Sample.UserValidatorTests", "Validate_Email_Invalid_ReturnsError", "Passed"),
            ("Sample.UserValidatorTests", "Validate_Name_Invalid_ReturnsError", "Passed"));
        var arguments = new[] {
            "coverage",
            "--rules", Path.Combine(directory, "rules.json"),
            "--trx", directory,
            "--json"
        };

        var (ExitCode, Output) = Run(arguments);
        var second = Run(arguments);

        MSTestAssertions.That(() => ExitCode.Should().Be(0));
        MSTestAssertions.That(() => second.ExitCode.Should().Be(0));
        MSTestAssertions.That(() => second.Output.Should().Be(Output));
    }

    private static JsonElement FindMember(JsonElement root, string name) =>
        root.GetProperty("validators")[0]
            .GetProperty("members")
            .EnumerateArray()
            .Single(member => member.GetProperty("name").GetString() == name);

    private static string CreateWorkspace(
        string rules,
        params (string ClassName, string MethodName, string Outcome)[] tests) {
        var directory = Path.Combine(Path.GetTempPath(), $"jeninnet-coverage-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        WriteFile(directory, "rules.json", rules);
        WriteFile(directory, "results.trx", BuildTrx(tests));
        return directory;
    }

    private static string WriteFile(string directory, string name, string content) {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static string BuildTrx(params (string ClassName, string MethodName, string Outcome)[] tests) {
        var lines = new List<string> {
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>",
            "<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\">",
            "  <TestDefinitions>"
        };

        for(var index = 0; index < tests.Length; index++) {
            var (className, methodName, _) = tests[index];
            var id = index.ToString(CultureInfo.InvariantCulture);
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"    <UnitTest name=\"{className}.{methodName}\" id=\"test-{id}\">"));
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"      <TestMethod className=\"{className}\" name=\"{methodName}\" />"));
            lines.Add("    </UnitTest>");
        }

        lines.Add("  </TestDefinitions>");
        lines.Add("  <Results>");

        for(var index = 0; index < tests.Length; index++) {
            var (className, methodName, outcome) = tests[index];
            var id = index.ToString(CultureInfo.InvariantCulture);
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"    <UnitTestResult testId=\"test-{id}\" testName=\"{className}.{methodName}\" " +
                $"outcome=\"{outcome}\" />"));
        }

        lines.Add("  </Results>");
        lines.Add("</TestRun>");
        return string.Join('\n', lines);
    }

    private static (int ExitCode, string Output) Run(params string[] args) {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var writer = new StringWriter();

        try {
            Console.SetOut(writer);
            Console.SetError(writer);
            var exitCode = MigrationCli.Run(args);
            return (exitCode, writer.ToString());
        }
        finally {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }
}
