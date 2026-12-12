//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Migration.Tests;

[TestClass]
public sealed class DoctorCliTests {
    [TestMethod]
    public void Doctor_HealthyProject_ReturnsZeroAndNoWarnings() {
        var directory = CreateProject(
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Jeninnet.Validation" Version="1.0.0" />
                <PackageReference Include="Jeninnet.Validation.Analyzers" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """,
            """

            [Validate]
            public sealed class Model
            {
                public string? Name { get; set; }
            }

            public static class Startup
            {
                public static void Configure(object services) => services.ToString();
            }
            """,
            "services.AddValidation();");

        var (exitCode, output) = Run("doctor", directory, "--json");

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        var document = JsonDocument.Parse(output);
        var summary = document.RootElement.GetProperty("summary");
        MSTestAssertions.That(() => summary.GetProperty("errors").GetInt32().Should().Be(0));
        MSTestAssertions.That(() => summary.GetProperty("warnings").GetInt32().Should().Be(0));
    }

    [TestMethod]
    public void Doctor_MissingAnalyzerWithValidate_WarnsAndStrictFails() {
        var directory = CreateProject(
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Jeninnet.Validation" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """,
            """

            [Validate]
            public sealed class Model
            {
                public string? Name { get; set; }
            }

            public static class Startup
            {
                public static void Configure(object services) => services.ToString();
            }
            """,
            "services.AddValidation();");

        var (exitCode, output) = Run("doctor", directory, "--json");
        var (ExitCode, _) = Run("doctor", directory, "--strict");

        MSTestAssertions.That(() => exitCode.Should().Be(0));
        MSTestAssertions.That(() => output.Should().Contain("DOCTOR005"));
        MSTestAssertions.That(() => ExitCode.Should().Be(1));
    }

    [TestMethod]
    public void Doctor_MixedPackageVersions_Warns() {
        var directory = CreateProject(
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Jeninnet.Validation" Version="1.0.0" />
                <PackageReference Include="Jeninnet.Validation.Analyzers" Version="1.1.0" />
              </ItemGroup>
            </Project>
            """,
            """

            [Validate]
            public sealed class Model
            {
                public string? Name { get; set; }
            }

            public static class Startup
            {
                public static void Configure(object services) => services.ToString();
            }
            """,
            "services.AddValidation();");

        var (_, output) = Run("doctor", directory, "--json");

        MSTestAssertions.That(() => output.Should().Contain("DOCTOR004"));
        MSTestAssertions.That(() => output.Should().Contain("DOCTOR009"));
    }

    [TestMethod]
    public void Doctor_MissingRegistration_Warns() {
        var directory = CreateProject(
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Jeninnet.Validation" Version="1.0.0" />
                <PackageReference Include="Jeninnet.Validation.Analyzers" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """,
            """

            [Validate]
            public sealed class Model
            {
                public string? Name { get; set; }
            }
            """);

        var (_, output) = Run("doctor", directory, "--json");

        MSTestAssertions.That(() => output.Should().Contain("DOCTOR007"));
    }

    [TestMethod]
    public void Doctor_LocalizationWithoutRegistration_Warns() {
        var directory = CreateProject(
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Jeninnet.Validation" Version="1.0.0" />
                <PackageReference Include="Jeninnet.Validation.Analyzers" Version="1.0.0" />
                <PackageReference Include="Jeninnet.Validation.Localization" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """,
            """

            [Validate]
            public sealed class Model
            {
                public string? Name { get; set; }
            }
            """,
            "services.AddValidation();");

        var (_, output) = Run("doctor", directory, "--json");

        MSTestAssertions.That(() => output.Should().Contain("DOCTOR008"));
    }

    [TestMethod]
    public void Doctor_UnknownOption_ReturnsUsageError() {
        var (exitCode, output) = Run("doctor", "--unknown");

        MSTestAssertions.That(() => exitCode.Should().Be(2));
        MSTestAssertions.That(() => output.Should().Contain("Unknown doctor option"));
    }

    [TestMethod]
    public void Doctor_MissingPath_ReturnsOne() {
        var (exitCode, output) = Run("doctor", Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")), "--json");

        MSTestAssertions.That(() => exitCode.Should().Be(1));
        MSTestAssertions.That(() => output.Should().Contain("No project file found"));
    }

    private static string CreateProject(string csproj, params string[] sources) {
        var directory = Path.Combine(Path.GetTempPath(), $"jeninnet-doctor-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "Project.csproj"), csproj);

        for(var i = 0; i < sources.Length; i++) {
            File.WriteAllText(Path.Combine(directory, $"Source{i}.cs"), sources[i]);
        }

        return directory;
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
