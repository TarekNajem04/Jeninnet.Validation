//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration;

/// <summary>
/// Infers deterministic, review-required validation suggestions from JSON samples.
/// </summary>
internal static class SuggestEngine {
    private const string NOT_NULL_RULE = "NotNull()";
    private static readonly Regex _emailRegex = new(
        "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking | RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _guidRegex = new(
        "^[{(]?[0-9A-Fa-f]{8}(-[0-9A-Fa-f]{4}){3}-[0-9A-Fa-f]{12}[)}]?$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking | RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Reads JSON samples and produces a suggestion report.
    /// </summary>
    /// <param name="samplesPath">Path to a JSON file containing an object or array of objects.</param>
    /// <param name="typeName">The C# type name used in generated output.</param>
    /// <returns>The suggestion report.</returns>
    public static SuggestReport Suggest(string samplesPath, string typeName) {
        ArgumentException.ThrowIfNullOrWhiteSpace(samplesPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(typeName);

        var fullPath = Path.GetFullPath(samplesPath);
        if(!File.Exists(fullPath)) {
            throw new FileNotFoundException($"Samples file not found: {fullPath}", fullPath);
        }

        using var document = JsonDocument.Parse(File.ReadAllText(fullPath));
        var samples = ExtractSamples(document.RootElement);
        var report = new SuggestReport { TypeName = SanitizeTypeName(typeName), SampleCount = samples.Count };

        if(samples.Count == 0) {
            return report;
        }

        foreach(var property in CollectProperties(samples)) {
            AddSuggestions(report, property, samples.Count);
        }

        return report;
    }

    private static List<JsonElement> ExtractSamples(JsonElement root) {
        if(root.ValueKind == JsonValueKind.Object) {
            return [root.Clone()];
        }

        if(root.ValueKind == JsonValueKind.Array) {
            var samples = new List<JsonElement>();
            foreach(var item in root.EnumerateArray()) {
                if(item.ValueKind == JsonValueKind.Object) {
                    samples.Add(item.Clone());
                }
            }

            return samples;
        }

        throw new InvalidOperationException("Samples JSON must be an object or an array of objects.");
    }

    private sealed class PropertyObservation {
        public required string Name { get; init; }
        public int PresentCount { get; set; }
        public int NullCount { get; set; }
        public int StringCount { get; set; }
        public int NumberCount { get; set; }
        public int BooleanCount { get; set; }
        public int ObjectCount { get; set; }
        public int ArrayCount { get; set; }
        public int EmptyStringCount { get; set; }
        public int WhitespaceStringCount { get; set; }
        public int MaxStringLength { get; set; }
        public decimal? MinNumber { get; set; }
        public decimal? MaxNumber { get; set; }
        public bool AllNonNullStringsLookLikeEmail { get; set; } = true;
        public bool AllNonNullStringsLookLikeGuid { get; set; } = true;
        public int NonNullStringCount { get; set; }

        public int NonNullCount => PresentCount - NullCount;
        public bool HasSingleKind => CountKinds() == 1;
        public bool IsStringOnly => HasSingleKind && StringCount > 0;
        public bool IsNumberOnly => HasSingleKind && NumberCount > 0;
        public bool IsArrayOnly => HasSingleKind && ArrayCount > 0;
        public bool IsObjectOnly => HasSingleKind && ObjectCount > 0;

        private int CountKinds() {
            var kinds = 0;
            if(StringCount > 0) {
                kinds++;
            }

            if(NumberCount > 0) {
                kinds++;
            }

            if(BooleanCount > 0) {
                kinds++;
            }

            if(ObjectCount > 0) {
                kinds++;
            }

            if(ArrayCount > 0) {
                kinds++;
            }

            return kinds;
        }
    }

    private static List<PropertyObservation> CollectProperties(List<JsonElement> samples) {
        var map = new Dictionary<string, PropertyObservation>(StringComparer.Ordinal);
        var order = new List<string>();

        foreach(var sample in samples) {
            foreach(var property in sample.EnumerateObject()) {
                if(!map.TryGetValue(property.Name, out var observation)) {
                    observation = new PropertyObservation { Name = property.Name };
                    map[property.Name] = observation;
                    order.Add(property.Name);
                }

                observation.PresentCount++;
                ObserveValue(observation, property.Value);
            }
        }

        return order.ConvertAll(name => map[name]);
    }

    private static void ObserveValue(PropertyObservation observation, JsonElement value) {
        switch(value.ValueKind) {
            case JsonValueKind.Null:
                observation.NullCount++;
                return;
            case JsonValueKind.String:
                observation.StringCount++;
                var s = value.GetString() ?? string.Empty;
                observation.NonNullStringCount++;
                if(s.Length == 0) {
                    observation.EmptyStringCount++;
                }

                if(string.IsNullOrWhiteSpace(s)) {
                    observation.WhitespaceStringCount++;
                }

                if(s.Length > observation.MaxStringLength) {
                    observation.MaxStringLength = s.Length;
                }

                observation.AllNonNullStringsLookLikeEmail &= _emailRegex.IsMatch(s);
                observation.AllNonNullStringsLookLikeGuid &= _guidRegex.IsMatch(s);
                return;
            case JsonValueKind.Number:
                observation.NumberCount++;
                if(value.TryGetDecimal(out var number)) {
                    observation.MinNumber = observation.MinNumber.HasValue ? Math.Min(observation.MinNumber.Value, number) : number;
                    observation.MaxNumber = observation.MaxNumber.HasValue ? Math.Max(observation.MaxNumber.Value, number) : number;
                }

                observation.AllNonNullStringsLookLikeEmail = false;
                observation.AllNonNullStringsLookLikeGuid = false;
                return;
            case JsonValueKind.True:
            case JsonValueKind.False:
                observation.BooleanCount++;
                observation.AllNonNullStringsLookLikeEmail = false;
                observation.AllNonNullStringsLookLikeGuid = false;
                return;
            case JsonValueKind.Object:
                observation.ObjectCount++;
                observation.AllNonNullStringsLookLikeEmail = false;
                observation.AllNonNullStringsLookLikeGuid = false;
                return;
            case JsonValueKind.Array:
                observation.ArrayCount++;
                observation.AllNonNullStringsLookLikeEmail = false;
                observation.AllNonNullStringsLookLikeGuid = false;
                return;
        }
    }

    private static void AddSuggestions(SuggestReport report, PropertyObservation property, int sampleCount) {
        if(!IsValidIdentifier(property.Name)) {
            return;
        }

        var alwaysPresent = property.PresentCount == sampleCount;
        var neverNull = property.NullCount == 0;

        if(property.IsStringOnly) {
            AddStringSuggestions(report, property, alwaysPresent, neverNull, sampleCount);
            return;
        }

        if(property.IsNumberOnly) {
            AddNumberSuggestions(report, property, alwaysPresent, neverNull, sampleCount);
            return;
        }

        if(property.IsArrayOnly) {
            AddArraySuggestions(report, property, alwaysPresent, neverNull, sampleCount);
            return;
        }

        if(property.IsObjectOnly) {
            AddObjectSuggestions(report, property, alwaysPresent, neverNull, sampleCount);
            return;
        }

        if(alwaysPresent && neverNull && property.NonNullCount > 0) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                NOT_NULL_RULE,
                "Property was present and non-null in all samples",
                Evidence(property, sampleCount)));
        }
    }

    private static void AddStringSuggestions(SuggestReport report, PropertyObservation property, bool alwaysPresent, bool neverNull, int sampleCount) {
        var neverEmpty = property.EmptyStringCount == 0;
        var neverWhitespace = property.WhitespaceStringCount == 0;

        if(alwaysPresent && neverNull && neverEmpty && neverWhitespace) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                "NotEmpty()",
                "String was present, non-null, and non-whitespace in all samples",
                Evidence(property, sampleCount)));
        } else if(alwaysPresent && neverNull) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                NOT_NULL_RULE,
                "String was present and non-null in all samples; empty/whitespace values were observed or possible",
                Evidence(property, sampleCount)));
        }

        if(property.NonNullStringCount > 0 && property.AllNonNullStringsLookLikeEmail) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                "Email()",
                "All observed non-null string values look like email addresses",
                Evidence(property, sampleCount)));
        } else if(property.NonNullStringCount > 0 && property.AllNonNullStringsLookLikeGuid) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                "Matches(@\"^[{(]?[0-9A-Fa-f]{8}(-[0-9A-Fa-f]{4}){3}-[0-9A-Fa-f]{12}[)}]?$\")",
                "All observed non-null string values look like GUIDs; confirm the exact format accepted by your domain",
                Evidence(property, sampleCount)));
        }

        if(property.MaxStringLength > 0) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                string.Create(CultureInfo.InvariantCulture, $"MaximumLength({property.MaxStringLength})"),
                "Observed maximum string length in samples; replace with the domain maximum after review",
                Evidence(property, sampleCount)));
        }
    }

    private static void AddNumberSuggestions(SuggestReport report, PropertyObservation property, bool alwaysPresent, bool neverNull, int sampleCount) {
        if(alwaysPresent && neverNull) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                NOT_NULL_RULE,
                "Number was present and non-null in all samples",
                Evidence(property, sampleCount)));
        }

        if(property.MinNumber.HasValue && property.MaxNumber.HasValue) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                string.Create(CultureInfo.InvariantCulture, $"InclusiveBetween({FormatDecimal(property.MinNumber.Value)}, {FormatDecimal(property.MaxNumber.Value)})"),
                "Observed numeric range in samples; replace with the domain range after review",
                Evidence(property, sampleCount)));
        }
    }

    private static void AddArraySuggestions(SuggestReport report, PropertyObservation property, bool alwaysPresent, bool neverNull, int sampleCount) {
        if(alwaysPresent && neverNull) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                NOT_NULL_RULE,
                "Array was present and non-null in all samples; review whether empty collections are allowed",
                Evidence(property, sampleCount)));
        }

        report.Suggestions.Add(new SuggestSuggestion(
            property.Name,
            "TODO:ForEach",
            "Array values were observed; add ForEach/element rules after reviewing the item shape",
            Evidence(property, sampleCount)));
    }

    private static void AddObjectSuggestions(SuggestReport report, PropertyObservation property, bool alwaysPresent, bool neverNull, int sampleCount) {
        if(alwaysPresent && neverNull) {
            report.Suggestions.Add(new SuggestSuggestion(
                property.Name,
                NOT_NULL_RULE,
                "Nested object was present and non-null in all samples",
                Evidence(property, sampleCount)));
        }

        report.Suggestions.Add(new SuggestSuggestion(
            property.Name,
            "TODO:SetValidator",
            "Nested object values were observed; create and review a nested validator before calling SetValidator",
            Evidence(property, sampleCount)));
    }

    private static string Evidence(PropertyObservation property, int sampleCount) {
        var parts = new List<string> {
            string.Create(CultureInfo.InvariantCulture, $"present {property.PresentCount}/{sampleCount}")
        };

        if(property.NullCount > 0) {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"null {property.NullCount}"));
        }

        if(property.StringCount > 0) {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"string {property.StringCount}"));
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"maxLen {property.MaxStringLength}"));
            if(property.EmptyStringCount > 0) {
                parts.Add(string.Create(CultureInfo.InvariantCulture, $"empty {property.EmptyStringCount}"));
            }
        }

        if(property.NumberCount > 0) {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"number {property.NumberCount}"));
            if(property.MinNumber.HasValue && property.MaxNumber.HasValue) {
                parts.Add(string.Create(CultureInfo.InvariantCulture, $"min {FormatDecimal(property.MinNumber.Value)}"));
                parts.Add(string.Create(CultureInfo.InvariantCulture, $"max {FormatDecimal(property.MaxNumber.Value)}"));
            }
        }

        if(property.BooleanCount > 0) {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"bool {property.BooleanCount}"));
        }

        if(property.ArrayCount > 0) {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"array {property.ArrayCount}"));
        }

        if(property.ObjectCount > 0) {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"object {property.ObjectCount}"));
        }

        return string.Join(", ", parts);
    }

    private static string FormatDecimal(decimal value) =>
        value.ToString("0.############################", CultureInfo.InvariantCulture);

    private static bool IsValidIdentifier(string name) {
        if(string.IsNullOrEmpty(name)) {
            return false;
        }

        if(!SyntaxFacts.IsIdentifierStartCharacter(name[0])) {
            return false;
        }

        for(var i = 1; i < name.Length; i++) {
            if(!SyntaxFacts.IsIdentifierPartCharacter(name[i])) {
                return false;
            }
        }

        return SyntaxFacts.IsValidIdentifier(name);
    }

    private static string SanitizeTypeName(string typeName) {
        var trimmed = typeName.Trim();
        return IsValidIdentifier(trimmed) ? trimmed : "Model";
    }
}
