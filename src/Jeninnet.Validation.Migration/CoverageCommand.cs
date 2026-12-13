//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Migration;

internal enum CoverageStatus {
    Covered = 0,
    MemberOnly = 1,
    Uncovered = 2,
    Ignored = 3
}

internal sealed record CoverageRuleResult(string Rule, CoverageStatus Status, IReadOnlyList<string> Tests) {
    public string StatusValue => Status switch {
        CoverageStatus.Covered => "covered",
        CoverageStatus.MemberOnly => "memberOnly",
        CoverageStatus.Uncovered => "uncovered",
        _ => "ignored"
    };
}

internal sealed class CoverageMemberResult(string name) {
    public string Name { get; } = name;

    public List<CoverageRuleResult> Rules { get; } = [];

    public bool IsCovered => Rules.Any(static rule =>
        rule.Status is CoverageStatus.Covered or CoverageStatus.MemberOnly);
}

internal sealed class CoverageValidatorResult(string name, string? type) {
    public string Name { get; } = name;

    public string? Type { get; } = type;

    public List<CoverageMemberResult> Members { get; } = [];
}

/// <summary>
/// A deterministic rule-to-test coverage report. Rule coverage is convention-based: an executed
/// test covers a rule when its identity names the validator/model and the member, and reports
/// rule-level coverage only when the test identity also names the rule kind. The report is a gap
/// finder, not proof that the assertion is meaningful.
/// </summary>
internal sealed class CoverageReport {
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public List<CoverageValidatorResult> Validators { get; } = [];

    public int ValidatorCount => Validators.Count;

    public int MemberCount => Validators.Sum(static validator => validator.Members.Count);

    public int MembersCovered => Validators.Sum(static validator =>
        validator.Members.Count(static member => member.IsCovered));

    public int RuleCount => CountRules(static rule => rule.Status is not CoverageStatus.Ignored);

    public int RulesCovered => CountRules(static rule => rule.Status is CoverageStatus.Covered);

    public int RulesMemberOnly => CountRules(static rule => rule.Status is CoverageStatus.MemberOnly);

    public int RulesUncovered => CountRules(static rule => rule.Status is CoverageStatus.Uncovered);

    public int RulesIgnored => CountRules(static rule => rule.Status is CoverageStatus.Ignored);

    public int RulesExercised => RulesCovered + RulesMemberOnly;

    public double ExercisedPercent => RuleCount is 0
        ? 100d
        : RulesExercised * 100d / RuleCount;

    public string ToJson() {
        var payload = new {
            schemaVersion = 1,
            summary = new {
                validators = ValidatorCount,
                members = MemberCount,
                membersCovered = MembersCovered,
                rules = RuleCount,
                rulesCovered = RulesCovered,
                rulesMemberOnly = RulesMemberOnly,
                rulesUncovered = RulesUncovered,
                rulesIgnored = RulesIgnored,
                exercisedPercent = Math.Round(ExercisedPercent, 2, MidpointRounding.AwayFromZero)
            },
            validators = Validators.Select(static validator => new {
                name = validator.Name,
                type = validator.Type,
                members = validator.Members.Select(static member => new {
                    name = member.Name,
                    status = member.IsCovered ? "covered" : "uncovered",
                    rules = member.Rules.Select(static rule => new {
                        rule = rule.Rule,
                        status = rule.StatusValue,
                        tests = rule.Tests
                    })
                })
            })
        };

        return JsonSerializer.Serialize(payload, _jsonOptions);
    }

    private int CountRules(Func<CoverageRuleResult, bool> predicate) {
        var count = 0;

        foreach(var validator in Validators) {
            foreach(var member in validator.Members) {
                count += member.Rules.Count(predicate);
            }
        }

        return count;
    }
}

/// <summary>
/// Maps validator descriptors (exported as the client-rules JSON) to executed TRX tests and reports
/// rules that no test appears to exercise. The command is read-only, offline, and deterministic.
/// </summary>
internal static partial class CoverageCommand {
    public static int Run(string[] args) {
        ArgumentNullException.ThrowIfNull(args);

        var options = Parse(args, out var exitCode);

        if(options is null) {
            return exitCode;
        }

        if(!TryReadRules(options.RulesPath, out var validators, out var error)) {
            Console.Error.WriteLine(error);
            return 1;
        }

        if(!TryReadIgnorePatterns(options.IgnorePath, out var ignores, out error)) {
            Console.Error.WriteLine(error);
            return 1;
        }

        if(!TryReadTests(options.TrxPath, out var tests, out error)) {
            Console.Error.WriteLine(error);
            return 1;
        }

        var report = BuildReport(validators, tests, ignores);

        if(options.Json) {
            Console.WriteLine(report.ToJson());
        } else {
            RenderHuman(report);
        }

        if(options.FailUnder is { } threshold && report.ExercisedPercent < threshold) {
            Console.Error.WriteLine(
                $"Rule coverage {FormatPercent(report.ExercisedPercent)}% is below the required " +
                $"{FormatPercent(threshold)}%.");
            return 1;
        }

        return 0;
    }

    private static CoverageOptions? Parse(string[] args, out int exitCode) {
        exitCode = 0;
        var options = new CoverageArguments();

        for(var index = 0; index < args.Length; index++) {
            var argument = args[index];

            if(argument is "--help" or "-h") {
                PrintUsage();
                return null;
            }

            if(!TryParseOption(args, ref index, argument, options, out exitCode)) {
                return null;
            }
        }

        var rules = options.Rules;
        var trx = options.Trx;

        if(rules is null || trx is null) {
            Console.Error.WriteLine("Both '--rules' and '--trx' are required.");
            PrintUsage();
            exitCode = 2;
            return null;
        }

        return new CoverageOptions(rules, trx, options.Ignore, options.FailUnder, options.Json);
    }

    private static bool TryParseOption(
        string[] args,
        ref int index,
        string argument,
        CoverageArguments options,
        out int exitCode) {
        exitCode = 0;

        switch(argument) {
            case "--json":
                options.Json = true;
                return true;
            case "--rules":
            case "--trx":
            case "--ignore":
                return TryParseValueOption(args, ref index, argument, options, out exitCode);
            case "--fail-under":
                return TryParseFailUnder(args, ref index, options, out exitCode);
            default:
                ReportUnknownArgument(argument);
                exitCode = 2;
                return false;
        }
    }

    private static bool TryParseValueOption(
        string[] args,
        ref int index,
        string argument,
        CoverageArguments options,
        out int exitCode) {
        if(!TryReadOptionValue(args, ref index, argument, out var value, out exitCode)) {
            return false;
        }

        switch(argument) {
            case "--rules":
                options.Rules = value;
                break;
            case "--trx":
                options.Trx = value;
                break;
            default:
                options.Ignore = value;
                break;
        }

        return true;
    }

    private static bool TryParseFailUnder(
        string[] args,
        ref int index,
        CoverageArguments options,
        out int exitCode) {
        if(!TryReadOptionValue(args, ref index, "--fail-under", out var value, out exitCode)) {
            return false;
        }

        if(!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ||
           parsed is < 0 or > 100) {
            Console.Error.WriteLine("Option '--fail-under' requires a number between 0 and 100.");
            PrintUsage();
            exitCode = 2;
            return false;
        }

        options.FailUnder = parsed;
        return true;
    }

    private static void ReportUnknownArgument(string argument) {
        if(argument.StartsWith("--", StringComparison.Ordinal)) {
            Console.Error.WriteLine($"Unknown coverage option '{argument}'.");
        } else {
            Console.Error.WriteLine($"Unexpected coverage argument '{argument}'.");
        }

        PrintUsage();
    }

    private sealed class CoverageArguments {
        public string? Rules { get; set; }
        public string? Trx { get; set; }
        public string? Ignore { get; set; }
        public double? FailUnder { get; set; }
        public bool Json { get; set; }
    }

    private static bool TryReadOptionValue(
        string[] args,
        ref int index,
        string option,
        out string? value,
        out int exitCode) {
        exitCode = 0;
        value = null;

        if(index + 1 >= args.Length) {
            Console.Error.WriteLine($"Option '{option}' requires a value.");
            PrintUsage();
            exitCode = 2;
            return false;
        }

        value = args[++index];
        return true;
    }

    private static bool TryReadRules(
        string path,
        out List<ValidatorDefinition> validators,
        out string? error) {
        validators = [];
        error = null;

        if(!File.Exists(path)) {
            error = $"Rules file '{path}' does not exist.";
            return false;
        }

        JsonDocument document;

        try {
            document = JsonDocument.Parse(File.ReadAllText(path));
        }
        catch(JsonException exception) {
            error = $"Rules file '{path}' is not valid JSON: {exception.Message}";
            return false;
        }

        using(document) {
            if(document.RootElement.ValueKind is not JsonValueKind.Object ||
               !document.RootElement.TryGetProperty("validators", out var validatorArray) ||
               validatorArray.ValueKind is not JsonValueKind.Array) {
                error = "Rules JSON must contain a 'validators' array (the client-rules payload).";
                return false;
            }

            foreach(var validatorElement in validatorArray.EnumerateArray()) {
                if(!TryReadValidator(validatorElement, out var validator, out error)) {
                    return false;
                }

                validators.Add(validator);
            }
        }

        var ruleCount = 0;

        foreach(var validator in validators) {
            foreach(var member in validator.Members) {
                ruleCount += member.Rules.Count;
            }
        }

        if(ruleCount is 0) {
            error = "Rules JSON contains no rules to map.";
            return false;
        }

        return true;
    }

    private static bool TryReadValidator(
        JsonElement element,
        out ValidatorDefinition validator,
        out string? error) {
        validator = new ValidatorDefinition(string.Empty, null, []);
        error = null;

        if(element.ValueKind is not JsonValueKind.Object ||
           !TryGetRequiredString(element, "name", out var name)) {
            error = "Every validator must be an object with a 'name' string.";
            return false;
        }

        var members = new List<MemberDefinition>();

        if(element.TryGetProperty("members", out var memberArray)) {
            if(memberArray.ValueKind is not JsonValueKind.Array) {
                error = $"Validator '{name}' has a non-array 'members' value.";
                return false;
            }

            foreach(var memberElement in memberArray.EnumerateArray()) {
                if(!TryReadMember(name, memberElement, out var member, out error)) {
                    return false;
                }

                members.Add(member);
            }
        }

        validator = new ValidatorDefinition(name, TryGetString(element, "type"), members);
        return true;
    }

    private static bool TryReadMember(
        string validatorName,
        JsonElement element,
        out MemberDefinition member,
        out string? error) {
        member = new MemberDefinition(string.Empty, []);
        error = null;

        if(element.ValueKind is not JsonValueKind.Object ||
           !TryGetRequiredString(element, "name", out var name)) {
            error = $"Every member of validator '{validatorName}' must be an object with a 'name' string.";
            return false;
        }

        var rules = new List<string>();

        if(element.TryGetProperty("rules", out var ruleArray)) {
            if(ruleArray.ValueKind is not JsonValueKind.Array) {
                error = $"Member '{validatorName}.{name}' has a non-array 'rules' value.";
                return false;
            }

            foreach(var ruleElement in ruleArray.EnumerateArray()) {
                if(!TryGetRequiredString(ruleElement, "rule", out var rule)) {
                    error = $"Every rule of member '{validatorName}.{name}' must be an object with a 'rule' string.";
                    return false;
                }

                // Duplicate rule kinds (for example two Length rules) share one coverage entry.
                if(!rules.Contains(rule, StringComparer.Ordinal)) {
                    rules.Add(rule);
                }
            }
        }

        member = new MemberDefinition(name, rules);
        return true;
    }

    private static bool TryReadIgnorePatterns(
        string? path,
        out List<IgnorePattern> patterns,
        out string? error) {
        patterns = [];
        error = null;

        if(path is null) {
            return true;
        }

        if(!File.Exists(path)) {
            error = $"Ignore file '{path}' does not exist.";
            return false;
        }

        var lines = File.ReadAllLines(path);

        for(var index = 0; index < lines.Length; index++) {
            var line = lines[index].Trim();

            if(line.Length is 0 || line.StartsWith('#')) {
                continue;
            }

            var parts = line.Split('|');

            if(parts.Length is not 3 || parts.Any(string.IsNullOrWhiteSpace)) {
                error = $"Ignore file '{path}' line {index + 1} must be 'validator|member|rule' " +
                        "(use '*' as a wildcard).";
                return false;
            }

            patterns.Add(new IgnorePattern(parts[0].Trim(), parts[1].Trim(), parts[2].Trim()));
        }

        return true;
    }

    private static bool TryReadTests(string path, out List<ExecutedTest> tests, out string? error) {
        tests = [];
        error = null;

        List<string> files;

        if(File.Exists(path)) {
            files = [Path.GetFullPath(path)];
        } else if(Directory.Exists(path)) {
            files = [.. Directory.EnumerateFiles(path, "*.trx", SearchOption.AllDirectories)
                .OrderBy(static file => file, StringComparer.Ordinal)];
        } else {
            error = $"Test results path '{path}' does not exist.";
            return false;
        }

        if(files.Count is 0) {
            error = $"No .trx files found under '{path}'.";
            return false;
        }

        var identities = new HashSet<string>(StringComparer.Ordinal);

        foreach(var file in files) {
            XDocument document;

            try {
                document = XDocument.Load(file);
            }
            catch(System.Xml.XmlException exception) {
                error = $"Test results file '{file}' is not valid TRX XML: {exception.Message}";
                return false;
            }

            var definitions = ReadTestDefinitions(document);
            CollectExecutedTests(document, definitions, identities);
        }

        if(identities.Count is 0) {
            error = $"No executed tests found in '{path}'.";
            return false;
        }

        tests = [.. identities
            .OrderBy(static identity => identity, StringComparer.Ordinal)
            .Select(static identity => new ExecutedTest(identity, Tokenize(identity)))];

        return true;
    }

    private static Dictionary<string, TestDefinition> ReadTestDefinitions(XDocument document) {
        var definitions = new Dictionary<string, TestDefinition>(StringComparer.Ordinal);

        foreach(var unitTest in document.Descendants()
                    .Where(static element => element.Name.LocalName is "UnitTest")) {
            var id = unitTest.Attribute("id")?.Value;
            var method = unitTest.Descendants()
                .FirstOrDefault(static element => element.Name.LocalName is "TestMethod");

            if(id is null || method is null) {
                continue;
            }

            var className = method.Attribute("className")?.Value;
            var methodName = method.Attribute("name")?.Value;

            if(className is not null && methodName is not null) {
                definitions[id] = new TestDefinition(className, methodName);
            }
        }

        return definitions;
    }

    private static void CollectExecutedTests(
        XDocument document,
        Dictionary<string, TestDefinition> definitions,
        HashSet<string> identities) {
        foreach(var result in document.Descendants()
                    .Where(static element => element.Name.LocalName is "UnitTestResult")) {
            var outcome = result.Attribute("outcome")?.Value;

            // Skipped/inconclusive tests did not exercise the rule. Failed tests still ran.
            if(outcome is null) {
                continue;
            }

            if(outcome.Equals("NotExecuted", StringComparison.OrdinalIgnoreCase) ||
               outcome.Equals("Inconclusive", StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            var testName = result.Attribute("testName")?.Value;
            var testId = result.Attribute("testId")?.Value;

            if(!string.IsNullOrWhiteSpace(testName)) {
                identities.Add(testName);
            }

            if(testId is not null && definitions.TryGetValue(testId, out var definition)) {
                identities.Add($"{definition.ClassName}.{definition.MethodName}");
            }
        }
    }

    private static CoverageReport BuildReport(
        List<ValidatorDefinition> validators,
        List<ExecutedTest> tests,
        List<IgnorePattern> ignores) {
        var report = new CoverageReport();

        foreach(var definition in validators.OrderBy(static validator => validator.Name, StringComparer.Ordinal)) {
            var validator = new CoverageValidatorResult(definition.Name, definition.Type);
            var validatorWords = BuildValidatorWords(definition.Name, definition.Type);

            foreach(var memberDefinition in definition.Members.OrderBy(static member => member.Name, StringComparer.Ordinal)) {
                if(memberDefinition.Rules.Count is 0) {
                    continue;
                }

                var member = new CoverageMemberResult(memberDefinition.Name);
                var memberWords = Tokenize(memberDefinition.Name);

                foreach(var ruleName in memberDefinition.Rules.OrderBy(static rule => rule, StringComparer.Ordinal)) {
                    var (status, matches) = IsIgnored(definition.Name, memberDefinition.Name, ruleName, ignores)
                        ? (CoverageStatus.Ignored, (IReadOnlyList<string>)[])
                        : Classify(ruleName, memberWords, validatorWords, tests);

                    member.Rules.Add(new CoverageRuleResult(ruleName, status, matches));
                }

                validator.Members.Add(member);
            }

            report.Validators.Add(validator);
        }

        return report;
    }

    private static (CoverageStatus Status, IReadOnlyList<string> Tests) Classify(
        string rule,
        List<string> memberWords,
        List<List<string>> validatorWords,
        List<ExecutedTest> tests) {
        var memberMatches = tests
            .Where(test => MatchesSequence(test.Words, memberWords) &&
                           validatorWords.Any(candidate => MatchesSequence(test.Words, candidate)))
            .ToList();

        if(memberMatches.Count is 0) {
            return (CoverageStatus.Uncovered, []);
        }

        var ruleWords = BuildRuleWords(rule);
        var ruleMatches = memberMatches
            .Where(test => MatchesSequence(test.Words, ruleWords))
            .Select(static test => test.Identity)
            .ToList();

        return ruleMatches.Count > 0
            ? (CoverageStatus.Covered, ruleMatches)
            : (CoverageStatus.MemberOnly, [.. memberMatches.Select(static test => test.Identity)]);
    }

    private static bool IsIgnored(
        string validator,
        string member,
        string rule,
        List<IgnorePattern> patterns) =>
        patterns.Any(pattern =>
            MatchesPattern(pattern.Validator, validator) &&
            MatchesPattern(pattern.Member, member) &&
            MatchesPattern(pattern.Rule, rule));

    private static bool MatchesPattern(string pattern, string value) =>
        pattern is "*" || string.Equals(pattern, value, StringComparison.OrdinalIgnoreCase);

    private static List<List<string>> BuildValidatorWords(string name, string? type) {
        var candidates = new List<List<string>>();
        var shortName = ShortName(name);
        candidates.Add(Tokenize(shortName));

        if(shortName.EndsWith("Validator", StringComparison.Ordinal) &&
           shortName.Length > "Validator".Length) {
            candidates.Add(Tokenize(shortName[..^"Validator".Length]));
        }

        if(type is not null) {
            candidates.Add(Tokenize(ShortName(type)));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<List<string>>();

        foreach(var candidate in candidates) {
            if(candidate.Count is 0 || !seen.Add(string.Join('\u001F', candidate))) {
                continue;
            }

            result.Add(candidate);
        }

        return result;
    }

    private static List<string> BuildRuleWords(string rule) {
        var words = Tokenize(rule);

        // String*/Property* kinds name the value family, not the rule; tests rarely repeat it.
        if(words.Count > 1 && words[0] is "string" or "property") {
            words.RemoveAt(0);
        }

        return words;
    }

    private static string ShortName(string name) =>
        name.Split(['.', '+'], StringSplitOptions.RemoveEmptyEntries)[^1];

    private static bool MatchesSequence(List<string> words, List<string> candidate) {
        if(candidate.Count is 0 || candidate.Count > words.Count) {
            return false;
        }

        for(var start = 0; start <= words.Count - candidate.Count; start++) {
            var matched = true;

            for(var offset = 0; offset < candidate.Count; offset++) {
                if(!string.Equals(words[start + offset], candidate[offset], StringComparison.Ordinal)) {
                    matched = false;
                    break;
                }
            }

            if(matched) {
                return true;
            }
        }

        return false;
    }

    private static List<string> Tokenize(string value) {
        var words = new List<string>();

        foreach(var chunk in NonAlphanumeric().Split(value)) {
            if(chunk.Length is 0) {
                continue;
            }

            foreach(var word in CamelBoundary().Split(chunk)) {
                if(word.Length > 0) {
                    words.Add(word.ToLowerInvariant());
                }
            }
        }

        return words;
    }

    private static void RenderHuman(CoverageReport report) {
        Console.WriteLine(
            $"Rule coverage: {report.RulesExercised}/{report.RuleCount} exercised " +
            $"({FormatPercent(report.ExercisedPercent)}%); {report.RulesCovered} covered, " +
            $"{report.RulesMemberOnly} member-only, {report.RulesUncovered} uncovered, " +
            $"{report.RulesIgnored} ignored.");
        Console.WriteLine(
            $"Members: {report.MembersCovered}/{report.MemberCount} covered across " +
            $"{report.ValidatorCount} validator(s).");

        foreach(var validator in report.Validators) {
            Console.WriteLine();
            Console.WriteLine(validator.Type is null
                ? $"Validator: {validator.Name}"
                : $"Validator: {validator.Name} ({validator.Type})");

            foreach(var member in validator.Members) {
                Console.WriteLine($"  {member.Name}: {(member.IsCovered ? "covered" : "uncovered")}");

                foreach(var rule in member.Rules.Where(static rule => rule.Status is not CoverageStatus.Covered)) {
                    var detail = rule.Status is CoverageStatus.MemberOnly
                        ? $" ({rule.Tests.Count} member test(s); rule name not found)"
                        : string.Empty;
                    Console.WriteLine($"    {rule.Rule}: {rule.StatusValue}{detail}");
                }
            }
        }
    }

    private static string FormatPercent(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private static bool TryGetRequiredString(JsonElement element, string property, out string value) {
        value = string.Empty;

        if(element.ValueKind is not JsonValueKind.Object ||
           !element.TryGetProperty(property, out var propertyValue) ||
           propertyValue.ValueKind is not JsonValueKind.String) {
            return false;
        }

        var text = propertyValue.GetString();

        if(string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        value = text;
        return true;
    }

    private static string? TryGetString(JsonElement element, string property) {
        if(element.TryGetProperty(property, out var value) &&
           value.ValueKind is JsonValueKind.String &&
           !string.IsNullOrWhiteSpace(value.GetString())) {
            return value.GetString();
        }

        return null;
    }

    private static void PrintUsage() {
        Console.WriteLine("Usage:");
        Console.WriteLine(
            "  jeninnet coverage --rules <client-rules.json> --trx <file|directory> " +
            "[--ignore <file>] [--fail-under <percent>] [--json]");
        Console.WriteLine("    --rules       Client-rules JSON exported with ClientRulesWriter.WriteToString.");
        Console.WriteLine("    --trx         A .trx file or a directory searched recursively for .trx files.");
        Console.WriteLine("    --ignore      Optional file of 'validator|member|rule' patterns; '*' is a wildcard.");
        Console.WriteLine("    --fail-under  Exit with code 1 when exercised rule coverage is below this percentage.");
        Console.WriteLine("    --json        Print a machine-readable report.");
    }

    [GeneratedRegex(@"[^A-Za-z0-9]+")]
    private static partial Regex NonAlphanumeric();

    [GeneratedRegex(@"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex CamelBoundary();

    private sealed record ValidatorDefinition(string Name, string? Type, List<MemberDefinition> Members);

    private sealed record MemberDefinition(string Name, List<string> Rules);

    private sealed record ExecutedTest(string Identity, List<string> Words);

    private sealed record IgnorePattern(string Validator, string Member, string Rule);

    private sealed record TestDefinition(string ClassName, string MethodName);

    private sealed record CoverageOptions(
        string RulesPath,
        string TrxPath,
        string? IgnorePath,
        double? FailUnder,
        bool Json);
}
