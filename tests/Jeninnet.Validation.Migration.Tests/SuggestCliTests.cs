//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration.Tests;

/// <summary>
/// Covers <c>jeninnet suggest</c> CLI behavior and deterministic suggestion output.
/// </summary>
[TestClass]
public sealed class SuggestCliTests {
    private const string SAMPLES = """
        [
          { "name": "Alice", "email": "alice@example.com", "age": 30, "id": "8f3f0d8e-3d2e-4e6b-9db2-5f8a9e1f2c3d" },
          { "name": "Bob", "email": "bob@example.com", "age": 42, "id": "1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d" }
        ]
        """;

    [TestMethod]
    public void Run_Suggest_WritesCSharpSkeleton() {
        var directory = CreateWorkspace(("samples.json", SAMPLES));

        try {
            var exit = RunCli(out var output, "suggest", "--samples", Path.Combine(directory, "samples.json"), "--type", "User");

            MSTestAssertions.That(() => exit.Should().Be(0));
            MSTestAssertions.That(() => output.Should().Contain("public sealed class UserValidator : Validator<User>"));
            MSTestAssertions.That(() => output.Should().Contain("builder.RuleFor(static x => x.name, nameof(User.name)).NotEmpty();"));
            MSTestAssertions.That(() => output.Should().Contain("Email()"));
            MSTestAssertions.That(() => output.Should().Contain("InclusiveBetween(30, 42)"));
            MSTestAssertions.That(() => output.Should().Contain("TODO(Jeninnet): review suggested rule"));
            MSTestAssertions.That(() => output.Should().Contain("NEVER applied automatically"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_Suggest_WritesJsonReport() {
        var directory = CreateWorkspace(("samples.json", SAMPLES));
        var outputPath = Path.Combine(directory, "suggest.json");

        try {
            var exit = RunCli(out var output, "suggest", "--samples", Path.Combine(directory, "samples.json"), "--type", "User", "--format", "json", "--output", outputPath);

            MSTestAssertions.That(() => exit.Should().Be(0));
            MSTestAssertions.That(() => File.Exists(outputPath).Should().BeTrue());
            var json = File.ReadAllText(outputPath);
            MSTestAssertions.That(() => json.Should().Contain("\"type\": \"User\""));
            MSTestAssertions.That(() => json.Should().Contain("\"reviewRequired\": true"));
            MSTestAssertions.That(() => json.Should().Contain("\"property\": \"name\""));
            MSTestAssertions.That(() => output.Should().Contain("suggest.json"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_Suggest_WritesMarkdownReport() {
        var directory = CreateWorkspace(("samples.json", SAMPLES));

        try {
            var exit = RunCli(out var output, "suggest", "--samples", Path.Combine(directory, "samples.json"), "--format", "markdown");

            MSTestAssertions.That(() => exit.Should().Be(0));
            MSTestAssertions.That(() => output.Should().Contain("# Jeninnet suggest report"));
            MSTestAssertions.That(() => output.Should().Contain("| Property | Suggested rule | Reason | Evidence |"));
            MSTestAssertions.That(() => output.Should().Contain("Review required"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_SuggestCheck_FailsWhenSuggestionsExist() {
        var directory = CreateWorkspace(("samples.json", SAMPLES));

        try {
            var exit = RunCli(out var output, "suggest", "--samples", Path.Combine(directory, "samples.json"), "--check");

            MSTestAssertions.That(() => exit.Should().Be(1));
            MSTestAssertions.That(() => output.Should().Contain("suggestion(s) require review"));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_SuggestCheck_PassesWhenNoSuggestions() {
        var directory = CreateWorkspace(("samples.json", "[]"));

        try {
            var exit = RunCli(out _, "suggest", "--samples", Path.Combine(directory, "samples.json"), "--check");

            MSTestAssertions.That(() => exit.Should().Be(0));
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_Suggest_MissingSamples_ReturnsUsageError() {
        var exit = RunCli(out var output, "suggest", "--type", "User");

        MSTestAssertions.That(() => exit.Should().Be(2));
        MSTestAssertions.That(() => output.Should().Contain("--samples"));
    }

    [TestMethod]
    public void Run_Suggest_InvalidJson_ReturnsError() {
        var directory = CreateWorkspace(("samples.json", "{ not json"));

        try {
            var exit = RunCli(out var output, "suggest", "--samples", Path.Combine(directory, "samples.json"));

            MSTestAssertions.That(() => exit.Should().Be(1));
            MSTestAssertions.That(() => output.Should().NotBeEmpty());
        }
        finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_Suggest_UnknownArgument_ReturnsUsageError() {
        var exit = RunCli(out _, "suggest", "--samples", "samples.json", "--bogus");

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
