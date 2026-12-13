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
        string? source = null;
        string? output = null;
        var format = "json";

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            if(IsHelp(argument)) {
                PrintUsage();
                return 0;
            }

            if(argument is "--source" or "--output" or "--format") {
                if(!TryReadValue(args, ref index, argument, out var value)) {
                    return 2;
                }

                if(argument is "--source") {
                    source = value;
                } else if(argument is "--output") {
                    output = value;
                } else {
                    format = value.ToLowerInvariant();
                }

                continue;
            }

            Console.Error.WriteLine($"Unknown extract argument '{argument}'.");
            return 2;
        }

        if(format is not ("json" or "text")) {
            Console.Error.WriteLine("The extract format must be 'json' or 'text'.");
            return 2;
        }

        source ??= FindUpwards(KEYS_FILE_NAME) ??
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

        var text = format is "text"
            ? string.Join(Environment.NewLine, keys) + Environment.NewLine
            : JsonSerializer.Serialize(keys, _jsonOptions);

        if(output is null) {
            Console.Write(text);
        } else {
            var directory = Path.GetDirectoryName(Path.GetFullPath(output));

            if(directory is not null) {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(output, text);
        }

        return 0;
    }

    private static int Diff(string[] args) {
        string? left = null;
        string? right = null;
        var json = false;

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            if(IsHelp(argument)) {
                PrintUsage();
                return 0;
            }

            if(argument is "--left" or "--right") {
                if(!TryReadValue(args, ref index, argument, out var value)) {
                    return 2;
                }

                if(argument is "--left") {
                    left = value;
                } else {
                    right = value;
                }

                continue;
            }

            if(argument is "--json") {
                json = true;
                continue;
            }

            Console.Error.WriteLine($"Unknown diff argument '{argument}'.");
            return 2;
        }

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

        if(json) {
            Console.WriteLine(report.ToJson(cultures: 2, keys: leftPack.Count));
        } else {
            RenderFindings(report, includeWarnings: true);
        }

        return 1;
    }

    private static int Validate(string[] args) {
        string? resources = null;
        string? keysPath = null;
        var canonicalCulture = "en";
        var strict = false;
        var json = false;
        var showWarnings = false;

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            if(IsHelp(argument)) {
                PrintUsage();
                return 0;
            }

            if(argument is "--resources" or "--keys" or "--canonical") {
                if(!TryReadValue(args, ref index, argument, out var value)) {
                    return 2;
                }

                if(argument is "--resources") {
                    resources = value;
                } else if(argument is "--keys") {
                    keysPath = value;
                } else {
                    canonicalCulture = value;
                }

                continue;
            }

            if(argument is "--strict") {
                strict = true;
                continue;
            }

            if(argument is "--warnings") {
                showWarnings = true;
                continue;
            }

            if(argument is "--json") {
                json = true;
                continue;
            }

            Console.Error.WriteLine($"Unknown validate argument '{argument}'.");
            return 2;
        }

        resources ??= FindUpwards(Path.Combine("src", "Jeninnet.Validation.Localization", "Resources"));

        if(resources is null || !Directory.Exists(resources)) {
            Console.Error.WriteLine("Could not find the message-pack directory. Pass --resources <dir>.");
            return 1;
        }

        List<string>? expectedKeys = null;

        if(keysPath is not null) {
            if(!TryReadKeysFile(keysPath, out expectedKeys, out var keysError)) {
                Console.Error.WriteLine(keysError);
                return 1;
            }
        } else {
            var source = FindUpwards(KEYS_FILE_NAME) ??
                         FindUpwards(Path.Combine("src", "Jeninnet.Validation.Abstractions", "Configuration", KEYS_FILE_NAME));

            if(source is null || !File.Exists(source)) {
                Console.Error.WriteLine("Could not find ValidationMessageKeys.cs. Pass --keys <file> or --source is not available.");
                return 1;
            }

            if(!TryReadKeys(source, out expectedKeys, out var sourceError)) {
                Console.Error.WriteLine(sourceError);
                return 1;
            }
        }

        var files = Directory.EnumerateFiles(resources, "*.json", SearchOption.TopDirectoryOnly)
            .Where(file => keysPath is null ||
                           !string.Equals(
                               Path.GetFullPath(file),
                               Path.GetFullPath(keysPath),
                               StringComparison.OrdinalIgnoreCase))
            .OrderBy(static file => file, StringComparer.Ordinal)
            .ToList();

        if(files.Count is 0) {
            Console.Error.WriteLine($"No JSON message packs found in '{resources}'.");
            return 1;
        }

        var canonicalPath = Path.Combine(resources, canonicalCulture + ".json");

        if(!files.Any(file => string.Equals(Path.GetFullPath(file), Path.GetFullPath(canonicalPath), StringComparison.OrdinalIgnoreCase))) {
            Console.Error.WriteLine($"The canonical pack '{canonicalCulture}.json' was not found.");
            return 1;
        }

        var report = new MessagesReport();
        var canonical = ReadPack(canonicalPath, report);
        var cultures = 0;
        var keys = canonical.Count;

        foreach(var file in files) {
            cultures++;
            var culture = Path.GetFileNameWithoutExtension(file);
            var pack = string.Equals(file, canonicalPath, StringComparison.OrdinalIgnoreCase)
                ? canonical
                : ReadPack(file, report);

            CompareWithCanonical(canonical, pack, culture, canonicalCulture, expectedKeys, report);
        }

        if(json) {
            Console.WriteLine(report.ToJson(cultures, keys));
        } else {
            RenderFindings(report, showWarnings);
        }

        return report.ErrorCount > 0 || (strict && report.WarningCount > 0) ? 1 : 0;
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

            while(reader.Read()) {
                if(reader.TokenType is JsonTokenType.EndObject) {
                    break;
                }

                if(reader.TokenType is not JsonTokenType.PropertyName) {
                    report.Findings.Add(new MessagesFinding(PARSE_ERROR_CODE, MessagesSeverity.Error, culture, null, "The pack contains an unexpected JSON token."));
                    return false;
                }

                var key = reader.GetString()!;

                if(messages.ContainsKey(key)) {
                    report.Findings.Add(new MessagesFinding(
                        "MSG006",
                        MessagesSeverity.Error,
                        culture,
                        key,
                        $"Pack '{culture}' contains duplicate key '{key}'."));
                }

                if(!reader.Read() || reader.TokenType is not JsonTokenType.String) {
                    report.Findings.Add(new MessagesFinding(
                        PARSE_ERROR_CODE,
                        MessagesSeverity.Error,
                        culture,
                        key,
                        $"Value for '{key}' must be a JSON string."));

                    if(reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray) {
                        reader.Skip();
                    }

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

            if(reader.Read()) {
                report.Findings.Add(new MessagesFinding(
                    PARSE_ERROR_CODE,
                    MessagesSeverity.Error,
                    culture,
                    null,
                    "The pack contains trailing content after the root object."));
                return false;
            }
        }
        catch(JsonException exception) {
            report.Findings.Add(new MessagesFinding(PARSE_ERROR_CODE, MessagesSeverity.Error, culture, null, exception.Message));
            return false;
        }

        return true;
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
