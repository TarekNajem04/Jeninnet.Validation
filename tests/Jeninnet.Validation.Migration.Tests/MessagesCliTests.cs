//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Migration.Tests;

[TestClass]
public sealed class MessagesCliTests {
    private const string KEYS_SOURCE = """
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
        namespace Sample;

        public static class Keys {
            public const string Alpha = "Alpha";
            public const string Beta = "Beta";
        }
        """;

    private const string ENGLISH_PACK = """
        {
          "Alpha": "{PropertyName} is required.",
          "Beta": "{PropertyName} must be valid."
        }
        """;

    private const string ARABIC_PACK = """
        {
          "Alpha": "قيمة {PropertyName} مطلوبة.",
          "Beta": "قيمة {PropertyName} غير صالحة."
        }
        """;

    [TestMethod]
    public void Extract_WritesCanonicalKeyList() {
        var directory = CreateWorkspace();
        var source = WriteFile(directory, "Keys.cs", KEYS_SOURCE);
        var output = Path.Combine(directory, "keys.json");

        var (exitCode, _) = Run("messages", "extract", "--source", source, "--output", output);

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        var keys = JsonSerializer.Deserialize<string[]>(File.ReadAllText(output))!;
        MSTestAssertions.That(() => keys.Should().Equal("Alpha", "Beta"));
    }

    [TestMethod]
    public void Validate_HealthyPacks_ReturnsZero() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", ARABIC_PACK);

        var (exitCode, output) = Run("messages", "validate", "--resources", directory, "--keys", keys);

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        MSTestAssertions.That(() => output.Should().Contain("0 error(s)"));
        MSTestAssertions.That(() => output.Should().NotContain("MSG005"));
    }

    [TestMethod]
    public void Validate_ReportsMissingAndExtraKeys() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", """{"Alpha":"قيمة {PropertyName} مطلوبة.","Gamma":"قيمة {PropertyName}."}""");

        var (exitCode, output) = Run("messages", "validate", "--resources", directory, "--keys", keys);

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("MSG002"));
        MSTestAssertions.That(() => output.Should().Contain("MSG003"));
    }

    [TestMethod]
    public void Validate_ReportsDuplicateAndEmptyEntries() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", """{"Alpha":"one","Alpha":"","Beta":"b"}""");

        var (exitCode, output) = Run("messages", "validate", "--resources", directory, "--keys", keys);

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("MSG006"));
        MSTestAssertions.That(() => output.Should().Contain("MSG007"));
    }

    [TestMethod]
    public void Validate_ReportsPlaceholderDriftAndMalformedTemplates() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", """{"Alpha":"{Other}","Beta":"{PropertyName"}""");

        var (exitCode, output) = Run("messages", "validate", "--resources", directory, "--keys", keys);

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("Placeholder drift"));
        MSTestAssertions.That(() => output.Should().Contain("Malformed placeholder"));
    }

    [TestMethod]
    public void Validate_StrictFailsOnCanonicalText() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", ENGLISH_PACK);

        var (ExitCode, Output) = Run("messages", "validate", "--resources", directory, "--keys", keys);
        var strictRun = Run("messages", "validate", "--resources", directory, "--keys", keys, "--strict");

        MSTestAssertions.That(() => ExitCode.Should().Be(0));
        MSTestAssertions.That(() => Output.Should().Contain("warning(s)"));
        MSTestAssertions.That(() => strictRun.ExitCode.Should().Be(1));
    }

    [TestMethod]
    public void Validate_ReportsMalformedJson() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", "{ not json");

        var (exitCode, output) = Run("messages", "validate", "--resources", directory, "--keys", keys);

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("MSG001"));
    }

    [TestMethod]
    public void Diff_ReportsMissingExtraAndPlaceholderDrift() {
        var directory = CreateWorkspace();
        var left = WriteFile(directory, "en.json", ENGLISH_PACK);
        var right = WriteFile(directory, "ar.json", """{"Alpha":"{Other}","Gamma":"x"}""");

        var (exitCode, output) = Run("messages", "diff", "--left", left, "--right", right);

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("MSG002"));
        MSTestAssertions.That(() => output.Should().Contain("MSG003"));
        MSTestAssertions.That(() => output.Should().Contain("Placeholder drift"));
    }

    [TestMethod]
    public void Diff_IdenticalPacks_ReturnsZero() {
        var directory = CreateWorkspace();
        var left = WriteFile(directory, "en.json", ENGLISH_PACK);
        var right = WriteFile(directory, "ar.json", ENGLISH_PACK);

        var (exitCode, output) = Run("messages", "diff", "--left", left, "--right", right);

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        MSTestAssertions.That(() => output.Should().Contain("match"));
    }

    [TestMethod]
    public void Validate_JsonOutputIsDeterministic() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", """{"Alpha":"{Other}","Gamma":"x"}""");
        var arguments = new[] {
            "messages", "validate",
            "--resources", directory,
            "--keys", keys,
            "--json"
        };

        var (_, Output) = Run(arguments);
        var second = Run(arguments);

        MSTestAssertions.That(() => Output.Should().Be(second.Output));
    }

    [TestMethod]
    public void Messages_UsageErrors_ReturnTwo() {
        var (ExitCode, _) = Run("messages");
        var unknown = Run("messages", "validate", "--unknown");
        var missingDiff = Run("messages", "diff", "--left", "a.json");

        MSTestAssertions.That(() => ExitCode.Should().Be(2));
        MSTestAssertions.That(() => unknown.ExitCode.Should().Be(2));
        MSTestAssertions.That(() => missingDiff.ExitCode.Should().Be(2));
    }

    [TestMethod]
    public void Extract_MissingSource_ReturnsOne() {
        var directory = CreateWorkspace();

        var (exitCode, output) = Run(
            "messages", "extract",
            "--source", Path.Combine(directory, "missing.cs"));

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("does not exist"));
    }

    [TestMethod]
    public void Validate_ReportsPackRootErrors() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", """["Alpha"]""");

        var (exitCode, output) = Run("messages", "validate", "--resources", directory, "--keys", keys);

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("pack root must be a JSON object"));
    }

    [TestMethod]
    public void Validate_ReportsNonStringPackValues() {
        var directory = CreateWorkspace();
        var keys = WriteFile(directory, "keys.json", """["Alpha","Beta"]""");
        WriteFile(directory, "en.json", ENGLISH_PACK);
        WriteFile(directory, "ar.json", """{"Alpha":42,"Beta":{"Nested":"x"}}""");

        var (exitCode, output) = Run("messages", "validate", "--resources", directory, "--keys", keys);

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("Value for 'Alpha' must be a JSON string."));
        MSTestAssertions.That(() => output.Should().Contain("Value for 'Beta' must be a JSON string."));
    }

    [TestMethod]
    public void Extract_DiscoversCanonicalKeysFile() {
        var directory = CreateWorkspace();
        var output = Path.Combine(directory, "keys.json");

        var (exitCode, _) = Run("messages", "extract", "--output", output);

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        MSTestAssertions.That(() => File.Exists(output).Should().BeTrue());
    }

    private static string CreateWorkspace() {
        var directory = Path.Combine(Path.GetTempPath(), $"jeninnet-messages-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static string WriteFile(string directory, string name, string content) {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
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
