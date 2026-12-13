//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Migration;

internal enum DoctorSeverity {
    Info = 0,
    Warning = 1,
    Error = 2
}

internal sealed record DoctorFinding(
    string Code,
    DoctorSeverity Severity,
    string Message,
    string? Evidence = null);

internal sealed class DoctorProjectReport(string projectPath) {
    public string ProjectPath { get; } = projectPath;

    public List<DoctorFinding> Findings { get; } = [];
}

internal sealed class DoctorReport {
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public List<DoctorProjectReport> Projects { get; } = [];

    public int ErrorCount => Projects.Sum(static project => project.Findings.Count(static finding => finding.Severity is DoctorSeverity.Error));

    public int WarningCount => Projects.Sum(static project => project.Findings.Count(static finding => finding.Severity is DoctorSeverity.Warning));

    public int InfoCount => Projects.Sum(static project => project.Findings.Count(static finding => finding.Severity is DoctorSeverity.Info));

    public string ToJson() {
        var payload = new {
            schemaVersion = 1,
            projects = Projects.Select(static project => new {
                path = project.ProjectPath,
                findings = project.Findings.Select(static finding => new {
                    code = finding.Code,
                    severity = finding.Severity.ToString(),
                    message = finding.Message,
                    evidence = finding.Evidence
                })
            }),
            summary = new {
                projects = Projects.Count,
                errors = ErrorCount,
                warnings = WarningCount,
                info = InfoCount
            }
        };

        return JsonSerializer.Serialize(payload, _jsonOptions);
    }
}

/// <summary>
/// Read-only project diagnostics for the <c>jeninnet doctor</c> command. The checks are
/// deliberately heuristic: they inspect project files and source text, never build or modify the
/// project, and never call the network.
/// </summary>
internal static class DoctorCommand {
    public static int Run(string[] args) {
        ArgumentNullException.ThrowIfNull(args);

        var options = Parse(args, out var exitCode);

        if(options is null) {
            return exitCode;
        }

        var projects = DiscoverProjects(options.Path);

        if(projects.Count is 0) {
            Console.Error.WriteLine($"No project file found at '{options.Path}'. Pass a .csproj file or a directory.");
            return 1;
        }

        var report = new DoctorReport();

        foreach(var project in projects) {
            report.Projects.Add(AnalyzeProject(project));
        }

        if(options.Json) {
            Console.WriteLine(report.ToJson());
        } else {
            RenderHuman(report);
        }

        return report.ErrorCount > 0 || (options.Strict && report.WarningCount > 0) ? 1 : 0;
    }

    private static DoctorOptions? Parse(string[] args, out int exitCode) {
        exitCode = 0;
        var path = (string?)null;
        var json = false;
        var strict = false;

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            switch(argument) {
                case "--json":
                    json = true;
                    break;
                case "--strict":
                    strict = true;
                    break;
                case "--help":
                case "-h":
                    PrintUsage();
                    return null;
                default:
                    if(argument.StartsWith("--", StringComparison.Ordinal)) {
                        Console.Error.WriteLine($"Unknown doctor option '{argument}'.");
                        PrintUsage();
                        exitCode = 2;
                        return null;
                    }

                    if(path is not null) {
                        Console.Error.WriteLine("Doctor accepts a single project or directory path.");
                        PrintUsage();
                        exitCode = 2;
                        return null;
                    }

                    path = argument;
                    break;
            }
        }

        return new DoctorOptions(path ?? Directory.GetCurrentDirectory(), json, strict);
    }

    private static List<string> DiscoverProjects(string path) {
        if(File.Exists(path)) {
            if(path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)) {
                return [Path.GetFullPath(path)];
            }

            if(path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)) {
                return ReadSlnxProjects(path);
            }

            return [];
        }

        if(!Directory.Exists(path)) {
            return [];
        }

        return [.. Directory.EnumerateFiles(path, "*.csproj", SearchOption.AllDirectories)
            .Where(static file => !IsGeneratedPath(file))
            .OrderBy(static file => file, StringComparer.Ordinal)];
    }

    private static List<string> ReadSlnxProjects(string solutionPath) {
        try {
            var document = XDocument.Load(solutionPath);
            var directory = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;

            return [.. document.Descendants()
                .Where(static element => element.Name.LocalName is "Project")
                .Select(static element => element.Attribute("Path")?.Value)
                .Where(static value => value?.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) == true)
                .Select(value => Path.GetFullPath(Path.Combine(directory, value!)))
                .OrderBy(static value => value, StringComparer.Ordinal)];
        }
        catch(System.Xml.XmlException) {
            return [];
        }
    }

    private static DoctorProjectReport AnalyzeProject(string projectPath) {
        var report = new DoctorProjectReport(Path.GetFullPath(projectPath));
        var projectDirectory = Path.GetDirectoryName(report.ProjectPath)!;
        XDocument document;

        try {
            document = XDocument.Load(report.ProjectPath);
        }
        catch(System.Xml.XmlException exception) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR001",
                DoctorSeverity.Error,
                "The project file is not valid XML.",
                exception.Message));
            return report;
        }

        var ns = document.Root?.Name.Namespace ?? XNamespace.None;
        string? Property(string name) => document.Descendants(ns + name).FirstOrDefault()?.Value.Trim();

        var frameworks = (Property("TargetFrameworks") ?? Property("TargetFramework") ?? string.Empty)
            .Split([';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var packages = ReadPackages(document, ns);
        var validationPackages = packages
            .Where(static package => package.Id.StartsWith("Jeninnet.Validation", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if(validationPackages.Count is 0) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR003",
                DoctorSeverity.Warning,
                "No Jeninnet.Validation package reference was found.",
                "Add Jeninnet.Validation, or the Quickstart meta-package, to the project."));
            return report;
        }

        ReportFrameworkFindings(report, frameworks);
        ReportVersionFindings(report, validationPackages);

        var sources = ReadSources(projectDirectory);
        var usesValidateAttribute = sources.Any(static source => source.Contains("[Validate", StringComparison.Ordinal));
        var usesFluentValidator = sources.Any(static source => source.Contains("Validator<", StringComparison.Ordinal));

        ReportAnalyzerFindings(report, validationPackages, usesValidateAttribute);
        ReportRegistrationFindings(report, sources);

        var publishAot = string.Equals(Property("PublishAot"), "true", StringComparison.OrdinalIgnoreCase);
        var aotCompatible = string.Equals(Property("IsAotCompatible"), "true", StringComparison.OrdinalIgnoreCase);
        ReportAotFindings(report, publishAot, aotCompatible, validationPackages, usesValidateAttribute);

        ReportLocalizationFindings(report, validationPackages, sources);
        ReportUsageFindings(report, usesValidateAttribute, usesFluentValidator);

        report.Findings.Sort(static (left, right) => {
            var severity = right.Severity.CompareTo(left.Severity);
            return severity != 0 ? severity : string.CompareOrdinal(left.Code, right.Code);
        });

        return report;
    }

    private static void ReportFrameworkFindings(DoctorProjectReport report, string[] frameworks) {
        if(frameworks.Length > 0 && !frameworks.Any(static framework => framework is "net10.0" or "net11.0")) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR002",
                DoctorSeverity.Warning,
                "The project does not target net10.0 or net11.0.",
                $"Target framework(s): {string.Join(", ", frameworks)}."));
        }
    }

    private static void ReportVersionFindings(DoctorProjectReport report, List<PackageReference> validationPackages) {
        var versions = validationPackages
            .Where(static package => !string.IsNullOrWhiteSpace(package.Version))
            .Select(static package => package.Version!)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static version => version, StringComparer.Ordinal)
            .ToList();

        if(versions.Count > 1) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR004",
                DoctorSeverity.Warning,
                "Jeninnet.Validation package versions are mixed.",
                string.Join(", ", versions)));
        }
    }

    private static void ReportAnalyzerFindings(
        DoctorProjectReport report,
        List<PackageReference> validationPackages,
        bool usesValidateAttribute) {
        var core = validationPackages.FirstOrDefault(static package => package.Id is "Jeninnet.Validation");
        var analyzer = validationPackages.FirstOrDefault(static package => package.Id is "Jeninnet.Validation.Analyzers");

        if(analyzer is null) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR005",
                usesValidateAttribute ? DoctorSeverity.Warning : DoctorSeverity.Info,
                usesValidateAttribute
                    ? "The analyzer/source-generator package is missing while [Validate] is used."
                    : "The analyzer/source-generator package is not referenced.",
                "Add Jeninnet.Validation.Analyzers for generated validators and compile-time diagnostics."));
        }

        if(core?.Version is not null &&
           analyzer?.Version is not null &&
           !string.Equals(core.Version, analyzer.Version, StringComparison.Ordinal)) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR009",
                DoctorSeverity.Warning,
                "The core and analyzer package versions differ.",
                $"Core: {core.Version}; analyzers: {analyzer.Version}."));
        }

        if(validationPackages.Any(static package => package.Id is "Jeninnet.Validation.Quickstart") &&
           validationPackages.Count > 1) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR010",
                DoctorSeverity.Info,
                "Quickstart already bundles the common packages; explicit references may be redundant.",
                "Keep explicit references only when they are intentionally pinned or optional."));
        }
    }

    private static void ReportRegistrationFindings(DoctorProjectReport report, List<string> sources) {
        var hasRegistration = sources.Any(static source =>
            source.Contains("AddValidation(", StringComparison.Ordinal) ||
            source.Contains("AddValidationCore(", StringComparison.Ordinal) ||
            source.Contains("AddGeneratedValidators(", StringComparison.Ordinal) ||
            source.Contains("AddValidatorsFromAssembly(", StringComparison.Ordinal));

        if(!hasRegistration) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR007",
                DoctorSeverity.Warning,
                "No AddValidation-style DI registration was found.",
                "Register validators with AddValidation(), AddValidationCore(), AddGeneratedValidators(), or AddValidatorsFromAssembly()."));
        }
    }

    private static void ReportAotFindings(
        DoctorProjectReport report,
        bool publishAot,
        bool aotCompatible,
        List<PackageReference> validationPackages,
        bool usesValidateAttribute) {
        if(publishAot || aotCompatible) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR011",
                DoctorSeverity.Info,
                "AOT or trimming is enabled for this project.",
                "Verify the package matrix and prefer generated or fluent validators; see the AOT and trimming guide."));
        }

        var hasAnalyzer = validationPackages.Any(static package => package.Id is "Jeninnet.Validation.Analyzers");

        if(publishAot && usesValidateAttribute && !hasAnalyzer) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR006",
                DoctorSeverity.Warning,
                "PublishAot is enabled without the analyzer/source-generator package.",
                "Generated validators are the AOT-friendly path; add Jeninnet.Validation.Analyzers or use fluent validators."));
        }
    }

    private static void ReportLocalizationFindings(
        DoctorProjectReport report,
        List<PackageReference> validationPackages,
        List<string> sources) {
        var hasLocalizationPackage = validationPackages.Any(static package =>
            package.Id is "Jeninnet.Validation.Localization" or "Jeninnet.Validation.Localization.AspNetCore");

        if(!hasLocalizationPackage) {
            return;
        }

        var hasLocalizationRegistration = sources.Any(static source =>
            source.Contains("AddValidationLocalization(", StringComparison.Ordinal) ||
            source.Contains("AddLocalization(", StringComparison.Ordinal));

        if(!hasLocalizationRegistration) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR008",
                DoctorSeverity.Warning,
                "A localization package is referenced but no localization registration was found.",
                "Register the localization pipeline with AddValidationLocalization() or the host's AddLocalization()."));
        }
    }

    private static void ReportUsageFindings(
        DoctorProjectReport report,
        bool usesValidateAttribute,
        bool usesFluentValidator) {
        if(!usesValidateAttribute && !usesFluentValidator) {
            report.Findings.Add(new DoctorFinding(
                "DOCTOR012",
                DoctorSeverity.Info,
                "No [Validate] model or fluent Validator<T> was found in the project sources.",
                "The package is referenced, but this project does not appear to author validators."));
        }
    }

    private static List<PackageReference> ReadPackages(XDocument document, XNamespace ns) {
        var packages = new List<PackageReference>();

        foreach(var element in document.Descendants(ns + "PackageReference")) {
            var id = element.Attribute("Include")?.Value ?? element.Attribute("Update")?.Value;

            if(string.IsNullOrWhiteSpace(id)) {
                continue;
            }

            var version = element.Attribute("Version")?.Value ??
                          element.Elements(ns + "Version").FirstOrDefault()?.Value;
            packages.Add(new PackageReference(id.Trim(), version?.Trim()));
        }

        return packages;
    }

    private static List<string> ReadSources(string projectDirectory) =>
        [.. Directory.EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(static file => !IsGeneratedPath(file))
            .OrderBy(static file => file, StringComparer.Ordinal)
            .Select(static file => File.ReadAllText(file))];

    private static bool IsGeneratedPath(string path) {
        var directory = Path.GetDirectoryName(path) ?? string.Empty;

        return directory.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries)
            .Any(static segment => string.Equals(segment, "obj", StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(segment, "bin", StringComparison.OrdinalIgnoreCase));
    }

    private static void RenderHuman(DoctorReport report) {
        foreach(var project in report.Projects) {
            Console.WriteLine($"Project: {project.ProjectPath}");

            if(project.Findings.Count is 0) {
                Console.WriteLine("  No findings.");
                continue;
            }

            foreach(var finding in project.Findings) {
                Console.WriteLine($"  [{finding.Severity}] {finding.Code}: {finding.Message}");

                if(finding.Evidence is not null) {
                    Console.WriteLine($"      {finding.Evidence}");
                }
            }
        }

        Console.WriteLine(
            $"Summary: {report.Projects.Count} project(s), {report.ErrorCount} error(s), " +
            $"{report.WarningCount} warning(s), {report.InfoCount} info.");
    }

    private static void PrintUsage() {
        Console.WriteLine("Usage:");
        Console.WriteLine("  jeninnet doctor [<project|directory|.slnx>] [--json] [--strict]");
        Console.WriteLine("    --json    Print a machine-readable report.");
        Console.WriteLine("    --strict  Return a non-zero exit code for warnings too.");
    }

    private sealed record DoctorOptions(string Path, bool Json, bool Strict);

    private sealed record PackageReference(string Id, string? Version);
}
