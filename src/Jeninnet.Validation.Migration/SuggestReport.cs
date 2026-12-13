//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration;

/// <summary>
/// Aggregate output of <c>jeninnet suggest</c>.
/// </summary>
internal sealed class SuggestReport {
    private const string TODO_PREFIX = "TODO:";
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    /// <summary>Gets the target type name used in generated output.</summary>
    public required string TypeName { get; init; }

    /// <summary>Gets the number of samples inspected.</summary>
    public required int SampleCount { get; init; }

    /// <summary>Gets the suggestions in deterministic order.</summary>
    public List<SuggestSuggestion> Suggestions { get; } = [];

    /// <summary>Gets whether any suggestion was produced.</summary>
    public bool HasSuggestions => Suggestions.Count > 0;

    /// <summary>Writes the report as JSON.</summary>
    public string ToJson() => JsonSerializer.Serialize(
        new {
            type = TypeName,
            sampleCount = SampleCount,
            reviewRequired = true,
            suggestions = Suggestions.Select(static s => new {
                property = s.Property,
                rule = s.Rule,
                reason = s.Reason,
                evidence = s.Evidence,
                reviewRequired = s.ReviewRequired
            })
        },
        _jsonOptions);

    /// <summary>Writes the report as Markdown.</summary>
    public string ToMarkdown() {
        var builder = new StringBuilder();
        builder.AppendLine("# Jeninnet suggest report")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"- Type: `{TypeName}`")
            .AppendLine(CultureInfo.InvariantCulture, $"- Samples inspected: {SampleCount}")
            .AppendLine("- Review required: **yes** (suggestions are never applied automatically)")
            .AppendLine(CultureInfo.InvariantCulture, $"- Suggestions: {Suggestions.Count}")
            .AppendLine();

        if(Suggestions.Count == 0) {
            builder.AppendLine("No suggestions were inferred from the supplied samples.");
            return builder.ToString();
        }

        builder.AppendLine("| Property | Suggested rule | Reason | Evidence |")
            .AppendLine("|---|---|---|---|");
        foreach(var s in Suggestions) {
            var rule = s.Rule.StartsWith(TODO_PREFIX, StringComparison.Ordinal)
                ? $"TODO: {s.Rule[TODO_PREFIX.Length..]} (review)"
                : s.Rule;
            builder.AppendLine(CultureInfo.InvariantCulture,
                $"| `{Escape(s.Property)}` | `{Escape(rule)}` | {Escape(s.Reason)} | {Escape(s.Evidence)} |");
        }

        builder.AppendLine()
            .AppendLine("> All suggestions are deterministic heuristics. Review each rule before using it.");
        return builder.ToString();
    }

    /// <summary>Writes a C# validator skeleton with review-required review markers.</summary>
    public string ToCSharp() {
        var builder = new StringBuilder();
        builder.AppendLine("// Suggested by `jeninnet suggest`. Review every rule before use.")
            .AppendLine("// Suggestions are deterministic heuristics and are NEVER applied automatically.")
            .AppendLine("using Jeninnet.Validation.Fluent;")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"public sealed class {TypeName}Validator : Validator<{TypeName}> {{")
            .AppendLine(CultureInfo.InvariantCulture, $"    protected override void Configure(ValidatorRuleBuilder<{TypeName}> builder) {{");

        if(Suggestions.Count == 0) {
            builder.AppendLine("        // No suggestions inferred from samples. Add rules after reviewing the model.");
        } else {
            string? currentProperty = null;
            foreach(var s in Suggestions) {
                if(!string.Equals(currentProperty, s.Property, StringComparison.Ordinal)) {
                    if(currentProperty is not null) {
                        builder.AppendLine();
                    }

                    currentProperty = s.Property;
                }

#pragma warning disable S1135 // Generated output intentionally includes review markers for the suggested code.
                builder.AppendLine(CultureInfo.InvariantCulture,
                    $"        // TODO(Jeninnet): review suggested rule - {s.Reason}. Evidence: {s.Evidence}");
#pragma warning restore S1135
                if(s.Rule.StartsWith(TODO_PREFIX, StringComparison.Ordinal)) {
                    var hint = s.Rule[TODO_PREFIX.Length..];
                    builder.AppendLine(CultureInfo.InvariantCulture,
                        $"        // builder.RuleFor(static x => x.{s.Property}, nameof({TypeName}.{s.Property})).{hint}(/* review */);");
                } else {
                    builder.AppendLine(CultureInfo.InvariantCulture,
                        $"        builder.RuleFor(static x => x.{s.Property}, nameof({TypeName}.{s.Property})).{s.Rule};");
                }
            }
        }

        builder.AppendLine("    }")
            .AppendLine("}");
        return builder.ToString();
    }

    private static string Escape(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal).ReplaceLineEndings(" ");
}
