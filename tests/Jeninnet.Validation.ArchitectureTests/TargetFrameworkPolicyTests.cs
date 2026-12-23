//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.ArchitectureTests;

/// <summary>
/// Keeps the standard target-framework set defined once: every project that supports exactly
/// the standard set must reference the shared property instead of hardcoding the list.
/// </summary>
[TestClass]
public sealed partial class TargetFrameworkPolicyTests {
    [TestMethod]
    public void RuntimeTargetFrameworks_IsDefinedOnceInTheRootProps() {
        var root = RepositoryRoot;
        var definitions = Directory
            .EnumerateFiles(root, "Directory.Build.props", SearchOption.AllDirectories)
            .Where(path => !IsGeneratedPath(path) && File.ReadAllText(path).Contains("<RuntimeTargetFrameworks>", StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(root, path))
            .OrderBy(static path => path, StringComparer.Ordinal)
            .ToList();

        MSTestAssertions.That(() => definitions.Should().HaveCount(
            1,
            $"only the root Directory.Build.props may define RuntimeTargetFrameworks: {string.Join(", ", definitions)}"));

        MSTestAssertions.That(() => definitions[0].Should().Be("Directory.Build.props"));
    }

    [TestMethod]
    public void Projects_DoNotHardcodeTheStandardRuntimeSet() {
        var root = RepositoryRoot;
        var props = File.ReadAllText(Path.Combine(root, "Directory.Build.props"));
        var match = RuntimeTargetFrameworksPattern().Match(props);

        MSTestAssertions.That(() => match.Success.Should().BeTrue("Directory.Build.props must define RuntimeTargetFrameworks"));

        var runtimeTfms = match.Groups[1].Value.Trim();
        var hardcoded = $"<TargetFrameworks>{runtimeTfms}</TargetFrameworks>";
        var offenders = Directory
            .EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
            .Where(path => !IsGeneratedPath(path) && File.ReadAllText(path).Contains(hardcoded, StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(root, path))
            .OrderBy(static path => path, StringComparer.Ordinal)
            .ToList();

        MSTestAssertions.That(() => offenders.Should().BeEmpty(
            $"these projects hardcode '{runtimeTfms}' instead of using $(RuntimeTargetFrameworks): {string.Join(", ", offenders)}"));
    }

    private static bool IsGeneratedPath(string path) {
        var segments = path.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);

        return segments.Any(static segment =>
            segment is "bin" or "obj" or "artifacts" or "node_modules" or ".git");
    }

    [GeneratedRegex("<RuntimeTargetFrameworks>([^<]+)</RuntimeTargetFrameworks>", RegexOptions.CultureInvariant)]
    private static partial Regex RuntimeTargetFrameworksPattern();

    private static string RepositoryRoot {
        get {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while(directory is not null) {
                if(File.Exists(Path.Combine(directory.FullName, "Jeninnet.Validation.slnx"))) {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("Could not locate the repository root from the test output directory.");
        }
    }
}
