//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Migration;

internal enum MessagesSeverity {
    Warning = 0,
    Error = 1
}

internal sealed record MessagesFinding(
    string Code,
    MessagesSeverity Severity,
    string? Culture,
    string? Key,
    string Message);

internal sealed class MessagesReport {
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public List<MessagesFinding> Findings { get; } = [];

    public int ErrorCount => Findings.Count(static finding => finding.Severity is MessagesSeverity.Error);

    public int WarningCount => Findings.Count(static finding => finding.Severity is MessagesSeverity.Warning);

    public string ToJson(int cultures, int keys) =>
        JsonSerializer.Serialize(
            new {
                schemaVersion = 1,
                summary = new {
                    cultures,
                    keys,
                    errors = ErrorCount,
                    warnings = WarningCount
                },
                findings = Findings
                    .OrderBy(static finding => finding.Culture, StringComparer.Ordinal)
                    .ThenBy(static finding => finding.Key, StringComparer.Ordinal)
                    .ThenBy(static finding => finding.Code, StringComparer.Ordinal)
                    .Select(static finding => new {
                        code = finding.Code,
                        severity = finding.Severity.ToString(),
                        culture = finding.Culture,
                        key = finding.Key,
                        message = finding.Message
                    })
            },
            _jsonOptions);
}

/// <summary>
/// Authoring commands for the built-in message packs. The command reads the same JSON files and
/// <c>ValidationMessageKeys.cs</c> constants that the localization package ships; it never loads the
/// runtime package or rewrites a pack.
/// </summary>
internal static partial class MessagesCommand {
    private const string KEYS_FILE_NAME = "ValidationMessageKeys.cs";
    private const string PARSE_ERROR_CODE = "MSG001";
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public static int Run(string[] args) {
        ArgumentNullException.ThrowIfNull(args);

        if(args.Length == 0) {
            PrintUsage();
            return 2;
        }

        if(IsHelp(args[0])) {
            PrintUsage();
            return 0;
        }

        return args[0].ToLowerInvariant() switch {
            "extract" => Extract(args[1..]),
            "diff" => Diff(args[1..]),
            "validate" => Validate(args[1..]),
            _ => Unknown(args[0])
        };
    }

    private static int Unknown(string command) {
        Console.Error.WriteLine($"Unknown messages subcommand '{command}'. Expected 'extract', 'diff', or 'validate'.");
        PrintUsage();
        return 2;
    }

    private static int Extract(string[] args) {
        var options = new ExtractArguments();

        if(!TryParseExtractArguments(args, options, out var exitCode)) {
            return exitCode;
        }

        var source = options.Source ??
                     FindUpwards(KEYS_FILE_NAME) ??
                     FindUpwards(Path.Combine("src", "Jeninnet.Validation.Abstractions", "Configuration", KEYS_FILE_NAME));

        if(source is null) {
            Console.Error.WriteLine("Could not find ValidationMessageKeys.cs. Pass --source <file>.");
            return 1;
        }

        if(!File.Exists(source)) {
            Console.Error.WriteLine($"Keys source '{source}' does not exist.");
            return 1;
        }

        if(!TryReadKeys(source, out var keys, out var error)) {
            Console.Error.WriteLine(error);
            return 1;
        }

        WriteKeys(options, keys);
        return 0;
    }

    private static bool TryParseExtractArguments(string[] args, ExtractArguments options, out int exitCode) {
        exitCode = 0;

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            if(IsHelp(argument)) {
                PrintUsage();
                return false;
            }

            if(argument is "--source" or "--output" or "--format") {
                if(!TryReadValue(args, ref index, argument, out var value)) {
                    exitCode = 2;
                    return false;
                }

                AssignExtractOption(options, argument, value);
                continue;
            }

            Console.Error.WriteLine($"Unknown extract argument '{argument}'.");
            exitCode = 2;
            return false;
        }

        if(options.Format is not ("json" or "text")) {
            Console.Error.WriteLine("The extract format must be 'json' or 'text'.");
            exitCode = 2;
            return false;
        }

        return true;
    }

    private static void AssignExtractOption(ExtractArguments options, string argument, string value) {
        switch(argument) {
            case "--source":
                options.Source = value;
                break;
            case "--output":
                options.Output = value;
                break;
            default:
                options.Format = value.ToLowerInvariant();
                break;
        }
    }

    private static void WriteKeys(ExtractArguments options, List<string> keys) {
        var text = options.Format is "text"
            ? string.Join(Environment.NewLine, keys) + Environment.NewLine
            : JsonSerializer.Serialize(keys, _jsonOptions);

        if(options.Output is null) {
            Console.Write(text);
            return;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(options.Output));

        if(directory is not null) {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(options.Output, text);
    }

    private static int Diff(string[] args) {
        var options = new DiffArguments();

        if(!TryParseDiffArguments(args, options, out var exitCode)) {
            return exitCode;
        }

        var left = options.Left;
        var right = options.Right;

        if(left is null || right is null) {
            Console.Error.WriteLine("The diff command requires --left <pack.json> and --right <pack.json>.");
            return 2;
        }

        if(!File.Exists(left) || !File.Exists(right)) {
            Console.Error.WriteLine("Both diff packs must exist.");
            return 1;
        }

        var report = new MessagesReport();
        var leftPack = ReadPack(left, report);
        var rightPack = ReadPack(right, report);
        var leftCulture = Path.GetFileNameWithoutExtension(left);
        var rightCulture = Path.GetFileNameWithoutExtension(right);

        ComparePacks(leftPack, rightPack, leftCulture, rightCulture, report);

        if(report.Findings.Count is 0) {
            Console.WriteLine($"Message packs '{leftCulture}' and '{rightCulture}' match.");
            return 0;
        }

        RenderReport(report, options.Json, cultures: 2, keys: leftPack.Count, includeWarnings: true);
        return 1;
    }

    private static bool TryParseDiffArguments(string[] args, DiffArguments options, out int exitCode) {
        exitCode = 0;

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            if(IsHelp(argument)) {
                PrintUsage();
                return false;
            }

            if(argument is "--left" or "--right") {
                if(!TryReadValue(args, ref index, argument, out var value)) {
                    exitCode = 2;
                    return false;
                }

                if(argument is "--left") {
                    options.Left = value;
                } else {
                    options.Right = value;
                }

                continue;
            }

            if(argument is "--json") {
                options.Json = true;
                continue;
            }

            Console.Error.WriteLine($"Unknown diff argument '{argument}'.");
            exitCode = 2;
            return false;
        }

        return true;
    }

    private static int Validate(string[] args) {
        var options = new ValidateArguments();

        if(!TryParseValidateArguments(args, options, out var exitCode)) {
            return exitCode;
        }

        if(!TryResolveValidateInputs(options, out var expectedKeys, out exitCode)) {
            return exitCode;
        }

        var files = GetPackFiles(options.Resources!, options.KeysPath);

        if(files.Count is 0) {
            Console.Error.WriteLine($"No JSON message packs found in '{options.Resources}'.");
            return 1;
        }

        var canonicalPath = Path.Combine(options.Resources!, options.CanonicalCulture + ".json");

        if(!files.Any(file => PathsEqual(file, canonicalPath))) {
            Console.Error.WriteLine($"The canonical pack '{options.CanonicalCulture}.json' was not found.");
            return 1;
        }

        var (report, keys) = ValidatePacks(files, canonicalPath, options.CanonicalCulture, expectedKeys);

        RenderReport(report, options.Json, files.Count, keys, options.ShowWarnings);
        return report.ErrorCount > 0 || (options.Strict && report.WarningCount > 0) ? 1 : 0;
    }

    private static bool TryParseValidateArguments(string[] args, ValidateArguments options, out int exitCode) {
        exitCode = 0;

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            if(IsHelp(argument)) {
                PrintUsage();
                return false;
            }

            if(argument is "--resources" or "--keys" or "--canonical") {
                if(!TryReadValue(args, ref index, argument, out var value)) {
                    exitCode = 2;
                    return false;
                }

                AssignValidateValueOption(options, argument, value);
                continue;
            }

            if(!TryApplyValidateFlag(options, argument)) {
                Console.Error.WriteLine($"Unknown validate argument '{argument}'.");
                exitCode = 2;
                return false;
            }
        }

        return true;
    }

    private static void AssignValidateValueOption(ValidateArguments options, string argument, string value) {
        switch(argument) {
            case "--resources":
                options.Resources = value;
                break;
            case "--keys":
                options.KeysPath = value;
                break;
            default:
                options.CanonicalCulture = value;
                break;
        }
    }

    private static bool TryApplyValidateFlag(ValidateArguments options, string argument) {
        switch(argument) {
            case "--strict":
                options.Strict = true;
                return true;
            case "--warnings":
                options.ShowWarnings = true;
                return true;
            case "--json":
                options.Json = true;
                return true;
            default:
                return false;
        }
    }

    private static bool TryResolveValidateInputs(
        ValidateArguments options,
        out List<string> expectedKeys,
        out int exitCode) {
        expectedKeys = [];
        exitCode = 0;
        options.Resources ??= FindUpwards(Path.Combine("src", "Jeninnet.Validation.Localization", "Resources"));

        if(options.Resources is null || !Directory.Exists(options.Resources)) {
            Console.Error.WriteLine("Could not find the message-pack directory. Pass --resources <dir>.");
            exitCode = 1;
            return false;
        }

        if(options.KeysPath is not null) {
            if(TryReadKeysFile(options.KeysPath, out expectedKeys, out var keysError)) {
                return true;
            }

            Console.Error.WriteLine(keysError);
            exitCode = 1;
            return false;
        }

        var source = FindUpwards(KEYS_FILE_NAME) ??
                     FindUpwards(Path.Combine("src", "Jeninnet.Validation.Abstractions", "Configuration", KEYS_FILE_NAME));

        if(source is null || !File.Exists(source)) {
            Console.Error.WriteLine("Could not find ValidationMessageKeys.cs. Pass --keys <file> or --source is not available.");
            exitCode = 1;
            return false;
        }

        if(TryReadKeys(source, out expectedKeys, out var sourceError)) {
            return true;
        }

        Console.Error.WriteLine(sourceError);
        exitCode = 1;
        return false;
    }

    private static List<string> GetPackFiles(string resources, string? keysPath) =>
        [.. Directory.EnumerateFiles(resources, "*.json", SearchOption.TopDirectoryOnly)
            .Where(file => keysPath is null || !PathsEqual(file, keysPath))
            .OrderBy(static file => file, StringComparer.Ordinal)];

    private static bool PathsEqual(string left, string right) =>
        string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);

    private static (MessagesReport Report, int Keys) ValidatePacks(
        List<string> files,
        string canonicalPath,
        string canonicalCulture,
        List<string> expectedKeys) {
        var report = new MessagesReport();
        var canonical = ReadPack(canonicalPath, report);

        foreach(var file in files) {
            var culture = Path.GetFileNameWithoutExtension(file);
            var pack = string.Equals(file, canonicalPath, StringComparison.OrdinalIgnoreCase)
                ? canonical
                : ReadPack(file, report);

            CompareWithCanonical(canonical, pack, culture, canonicalCulture, expectedKeys, report);
        }

        return (report, canonical.Count);
    }

    private static void RenderReport(
        MessagesReport report,
        bool json,
        int cultures,
        int keys,
        bool includeWarnings) {
        if(json) {
            Console.WriteLine(report.ToJson(cultures, keys));
        } else {
            RenderFindings(report, includeWarnings);
        }
    }

    private sealed class ExtractArguments {
        public string? Source { get; set; }
        public string? Output { get; set; }
        public string Format { get; set; } = "json";
    }

    private sealed class DiffArguments {
        public string? Left { get; set; }
        public string? Right { get; set; }
        public bool Json { get; set; }
    }

    private sealed class ValidateArguments {
        public string? Resources { get; set; }
        public string? KeysPath { get; set; }
        public string CanonicalCulture { get; set; } = "en";
        public bool Strict { get; set; }
        public bool Json { get; set; }
        public bool ShowWarnings { get; set; }
    }

    private static void ComparePacks(
        SortedDictionary<string, string> left,
        SortedDictionary<string, string> right,
        string leftCulture,
        string rightCulture,
        MessagesReport report) {
        foreach(var key in left.Keys.Except(right.Keys, StringComparer.Ordinal)) {
            report.Findings.Add(new MessagesFinding(
                "MSG002",
                MessagesSeverity.Error,
                rightCulture,
                key,
                $"Key '{key}' exists in '{leftCulture}' but is missing from '{rightCulture}'."));
        }

        foreach(var key in right.Keys.Except(left.Keys, StringComparer.Ordinal)) {
            report.Findings.Add(new MessagesFinding(
                "MSG003",
                MessagesSeverity.Error,
                rightCulture,
                key,
                $"Key '{key}' exists in '{rightCulture}' but is missing from '{leftCulture}'."));
        }

        foreach(var key in left.Keys.Intersect(right.Keys, StringComparer.Ordinal)) {
            CompareTemplate(key, left[key], right[key], rightCulture, report);
        }
    }

    private static void CompareWithCanonical(
        SortedDictionary<string, string> canonical,
        SortedDictionary<string, string> pack,
        string culture,
        string canonicalCulture,
        List<string> expectedKeys,
        MessagesReport report) {
        foreach(var key in expectedKeys.Except(pack.Keys, StringComparer.Ordinal)) {
            report.Findings.Add(new MessagesFinding(
                "MSG002",
                MessagesSeverity.Error,
                culture,
                key,
                $"Pack '{culture}' is missing key '{key}'."));
        }

        foreach(var key in pack.Keys.Except(expectedKeys, StringComparer.Ordinal)) {
            report.Findings.Add(new MessagesFinding(
                "MSG003",
                MessagesSeverity.Error,
                culture,
                key,
                $"Pack '{culture}' contains extra key '{key}'."));
        }

        foreach(var key in canonical.Keys.Intersect(pack.Keys, StringComparer.Ordinal)) {
            CompareTemplate(key, canonical[key], pack[key], culture, report);

            if(!string.Equals(culture, canonicalCulture, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(canonical[key], pack[key], StringComparison.Ordinal)) {
                report.Findings.Add(new MessagesFinding(
                    "MSG005",
                    MessagesSeverity.Warning,
                    culture,
                    key,
                    $"Pack '{culture}' uses the canonical template for '{key}'; review the translation."));
            }
        }
    }

    private static void CompareTemplate(
        string key,
        string canonicalTemplate,
        string template,
        string culture,
        MessagesReport report) {
        if(!TryGetPlaceholders(template, out var placeholders, out var error)) {
            report.Findings.Add(new MessagesFinding("MSG004", MessagesSeverity.Error, culture, key, error));
            return;
        }

        if(!TryGetPlaceholders(canonicalTemplate, out var canonicalPlaceholders, out _)) {
            return;
        }

        var missing = canonicalPlaceholders.Except(placeholders, StringComparer.Ordinal).OrderBy(static value => value, StringComparer.Ordinal).ToList();
        var extra = placeholders.Except(canonicalPlaceholders, StringComparer.Ordinal).OrderBy(static value => value, StringComparer.Ordinal).ToList();

        if(missing.Count > 0 || extra.Count > 0) {
            report.Findings.Add(new MessagesFinding(
                "MSG004",
                MessagesSeverity.Error,
                culture,
                key,
                $"Placeholder drift for '{key}': missing [{string.Join(", ", missing)}], extra [{string.Join(", ", extra)}]."));
        }
    }

    private static bool TryGetPlaceholders(string template, out HashSet<string> placeholders, out string error) {
        placeholders = [with(StringComparer.Ordinal)];
        error = string.Empty;

        foreach(var match in PlaceholderRegex().Matches(template).Cast<Match>()) {
            placeholders.Add(match.Groups["key"].Value);
        }

        var stripped = PlaceholderRegex().Replace(template, string.Empty);

        if(stripped.Contains('{') || stripped.Contains('}')) {
            error = $"Malformed placeholder in template '{template}'.";
            return false;
        }

        return true;
    }

    private static SortedDictionary<string, string> ReadPack(string path, MessagesReport report) {
        var culture = Path.GetFileNameWithoutExtension(path);
        var messages = new SortedDictionary<string, string>(StringComparer.Ordinal);

        if(!TryReadPackJson(path, culture, messages, report)) {
            return messages;
        }

        return messages;
    }

    private static bool TryReadPackJson(
        string path,
        string culture,
        SortedDictionary<string, string> messages,
        MessagesReport report) {
        string text;

        try {
            text = File.ReadAllText(path);
        }
        catch(IOException exception) {
            report.Findings.Add(new MessagesFinding(PARSE_ERROR_CODE, MessagesSeverity.Error, culture, null, exception.Message));
            return false;
        }

        try {
            var reader = new Utf8JsonReader(
                Encoding.UTF8.GetBytes(text),
                new JsonReaderOptions {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow
                });

            if(!reader.Read() || reader.TokenType is not JsonTokenType.StartObject) {
                report.Findings.Add(new MessagesFinding(PARSE_ERROR_CODE, MessagesSeverity.Error, culture, null, "The pack root must be a JSON object."));
                return false;
            }

            ReadPackEntries(ref reader, culture, messages, report);
        }
        catch(JsonException exception) {
            report.Findings.Add(new MessagesFinding(PARSE_ERROR_CODE, MessagesSeverity.Error, culture, null, exception.Message));
            return false;
        }

        return true;
    }

    private static void ReadPackEntries(
        ref Utf8JsonReader reader,
        string culture,
        SortedDictionary<string, string> messages,
        MessagesReport report) {
        while(reader.Read()) {
            if(reader.TokenType is JsonTokenType.EndObject) {
                return;
            }

            var key = reader.GetString()!;
            ReportDuplicatePackKey(messages, report, culture, key);

            if(!reader.Read() || reader.TokenType is not JsonTokenType.String) {
                ReportNonStringPackValue(ref reader, report, culture, key);
                continue;
            }

            var template = reader.GetString()!;

            if(template.Length is 0) {
                report.Findings.Add(new MessagesFinding(
                    "MSG007",
                    MessagesSeverity.Error,
                    culture,
                    key,
                    $"Template for '{key}' must not be empty."));
            }

            messages.TryAdd(key, template);
        }
    }

    private static void ReportDuplicatePackKey(
        SortedDictionary<string, string> messages,
        MessagesReport report,
        string culture,
        string key) {
        if(!messages.ContainsKey(key)) {
            return;
        }

        report.Findings.Add(new MessagesFinding(
            "MSG006",
            MessagesSeverity.Error,
            culture,
            key,
            $"Pack '{culture}' contains duplicate key '{key}'."));
    }

    private static void ReportNonStringPackValue(
        ref Utf8JsonReader reader,
        MessagesReport report,
        string culture,
        string key) {
        report.Findings.Add(new MessagesFinding(
            PARSE_ERROR_CODE,
            MessagesSeverity.Error,
            culture,
            key,
            $"Value for '{key}' must be a JSON string."));

        if(reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray) {
            reader.Skip();
        }
    }

    private static bool TryReadKeysFile(string path, out List<string> keys, out string error) {
        keys = [];
        error = string.Empty;

        if(!File.Exists(path)) {
            error = $"Keys file '{path}' does not exist.";
            return false;
        }

        try {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;

            if(root.ValueKind is JsonValueKind.Array) {
                foreach(var item in root.EnumerateArray()) {
                    if(item.ValueKind is not JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString())) {
                        error = "The keys array must contain non-empty strings.";
                        return false;
                    }

                    keys.Add(item.GetString()!);
                }
            } else if(root.ValueKind is JsonValueKind.Object) {
                foreach(var property in root.EnumerateObject()) {
                    keys.Add(property.Name);
                }
            } else {
                error = "The keys file must be a JSON array or object.";
                return false;
            }
        }
        catch(JsonException exception) {
            error = $"Keys file '{path}' is not valid JSON: {exception.Message}";
            return false;
        }

        keys = [.. keys.Distinct(StringComparer.Ordinal).OrderBy(static key => key, StringComparer.Ordinal)];

        if(keys.Count is 0) {
            error = "The keys file contains no keys.";
            return false;
        }

        return true;
    }

    private static bool TryReadKeys(string sourcePath, out List<string> keys, out string error) {
        keys = [];
        error = string.Empty;

        if(!File.Exists(sourcePath)) {
            error = $"Keys source '{sourcePath}' does not exist.";
            return false;
        }

        var root = CSharpSyntaxTree.ParseText(File.ReadAllText(sourcePath)).GetRoot();
        var values = new SortedSet<string>(StringComparer.Ordinal);

        foreach(var field in root.DescendantNodes().OfType<FieldDeclarationSyntax>()) {
            if(!field.Modifiers.Any(SyntaxKind.PublicKeyword) ||
               !field.Modifiers.Any(SyntaxKind.ConstKeyword) ||
               field.Declaration.Type is not PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.StringKeyword }) {
                continue;
            }

            foreach(var variable in field.Declaration.Variables) {
                if(variable.Initializer?.Value is LiteralExpressionSyntax literal &&
                   literal.IsKind(SyntaxKind.StringLiteralExpression)) {
                    values.Add(literal.Token.ValueText);
                }
            }
        }

        if(values.Count is 0) {
            error = $"No public const string keys found in '{sourcePath}'.";
            return false;
        }

        keys = [.. values];
        return true;
    }

    private static void RenderFindings(MessagesReport report, bool includeWarnings) {
        foreach(var finding in report.Findings
                    .Where(finding => includeWarnings || finding.Severity is MessagesSeverity.Error)
                    .OrderBy(static finding => finding.Culture, StringComparer.Ordinal)
                    .ThenBy(static finding => finding.Key, StringComparer.Ordinal)
                    .ThenBy(static finding => finding.Code, StringComparer.Ordinal)) {
            Console.WriteLine($"[{finding.Severity}] {finding.Code} {finding.Culture}: {finding.Message}");
        }

        Console.WriteLine(
            $"Messages: {report.ErrorCount} error(s), {report.WarningCount} warning(s).");
    }

    private static bool IsHelp(string argument) =>
        string.Equals(argument, "--help", StringComparison.Ordinal) ||
        string.Equals(argument, "-h", StringComparison.Ordinal);

    private static bool TryReadValue(string[] args, ref int index, string option, out string value) {
        value = string.Empty;

        if(index + 1 >= args.Length) {
            Console.Error.WriteLine($"Option '{option}' requires a value.");
            return false;
        }

        value = args[++index];
        return true;
    }

    private static string? FindUpwards(string fileName) {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

        while(directory is not null) {
            var candidate = Path.Combine(directory.FullName, fileName);

            if(File.Exists(candidate) || Directory.Exists(candidate)) {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static void PrintUsage() {
        Console.WriteLine("Usage:");
        Console.WriteLine("  jeninnet messages extract [--source <ValidationMessageKeys.cs>] [--output <file>] [--format json|text]");
        Console.WriteLine("  jeninnet messages diff --left <pack.json> --right <pack.json> [--json]");
        Console.WriteLine("  jeninnet messages validate [--resources <dir>] [--keys <file>] [--canonical <culture>] [--strict] [--warnings] [--json]");
    }

    [GeneratedRegex(@"\{(?<key>[A-Za-z0-9_]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderRegex();
}
