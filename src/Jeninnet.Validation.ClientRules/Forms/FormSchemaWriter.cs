//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.ClientRules.Forms;

/// <summary>
/// Projects validator descriptors into a deterministic, framework-neutral form schema.
/// </summary>
/// <remarks>
/// The schema carries labels, input-kind hints, required state, nesting, and the exact per-member
/// client rules. Client safety is not re-derived here: every rule node comes from
/// <see cref="ClientRulesWriter"/>, including its <c>serverOnly</c> flag and reason. The server
/// remains authoritative, and read-only or visibility state is only what the caller supplied in
/// <see cref="FormSchemaOptions.Hints"/>.
/// </remarks>
public static class FormSchemaWriter {
    private static readonly JsonSerializerOptions _indentedOptions = new() { WriteIndented = true };

    /// <summary>
    /// Writes a form-schema document from validator descriptors.
    /// </summary>
    /// <param name="descriptors">The validator descriptors.</param>
    /// <param name="options">Optional projection options.</param>
    /// <returns>The document as a JSON object.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="descriptors"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// A descriptor is null, <see cref="FormSchemaOptions.SchemaVersion"/> is empty, or
    /// <see cref="FormSchemaOptions.MaxDepth"/> is negative.
    /// </exception>
    public static JsonObject Write(
        IEnumerable<IValidationDescriptor> descriptors,
        FormSchemaOptions? options = null) {
        ArgumentNullException.ThrowIfNull(descriptors);

        options ??= new FormSchemaOptions();
        ArgumentException.ThrowIfNullOrWhiteSpace(options.SchemaVersion);

        if(options.MaxDepth < 0) {
            throw new ArgumentException("MaxDepth must be zero or greater.", nameof(options));
        }

        var exported = new Dictionary<string, IValidationDescriptor>(StringComparer.Ordinal);

        foreach(var descriptor in descriptors) {
            if(descriptor is null) {
                throw new ArgumentException("The descriptor sequence contains a null entry.", nameof(descriptors));
            }

            if(options.ClientRules.IncludedValidators.Count > 0 &&
               !options.ClientRules.IncludedValidators.Contains(descriptor.ValidatorName)) {
                continue;
            }

            exported[descriptor.ValidatorName] = descriptor;
        }

        var root = new JsonObject {
            ["schemaVersion"] = options.SchemaVersion
        };

        var forms = new JsonArray();

        foreach(var descriptor in exported.Values.OrderBy(
                    static descriptor => descriptor.ValidatorName, StringComparer.Ordinal)) {
            forms.Add((JsonNode)WriteForm(descriptor, options));
        }

        root["forms"] = forms;
        return root;
    }

    /// <summary>
    /// Writes a form-schema document from validator descriptor providers.
    /// </summary>
    /// <param name="providers">The descriptor providers.</param>
    /// <param name="options">Optional projection options.</param>
    /// <returns>The document as a JSON object.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="providers"/> is null.</exception>
    public static JsonObject WriteProviders(
        IEnumerable<IValidationDescriptorProvider> providers,
        FormSchemaOptions? options = null) {
        ArgumentNullException.ThrowIfNull(providers);

        return Write(providers.Select(static provider => {
            ArgumentNullException.ThrowIfNull(provider);
            return provider.Describe();
        }), options);
    }

    /// <summary>
    /// Writes a form-schema document as indented JSON.
    /// </summary>
    /// <param name="descriptors">The validator descriptors.</param>
    /// <param name="options">Optional projection options.</param>
    /// <returns>The indented JSON document.</returns>
    public static string WriteToString(
        IEnumerable<IValidationDescriptor> descriptors,
        FormSchemaOptions? options = null) =>
        Write(descriptors, options).ToJsonString(_indentedOptions);

    /// <summary>
    /// Writes a form-schema document from validator descriptor providers as indented JSON.
    /// </summary>
    /// <param name="providers">The descriptor providers.</param>
    /// <param name="options">Optional projection options.</param>
    /// <returns>The indented JSON document.</returns>
    public static string WriteProvidersToString(
        IEnumerable<IValidationDescriptorProvider> providers,
        FormSchemaOptions? options = null) =>
        WriteProviders(providers, options).ToJsonString(_indentedOptions);

    private static JsonObject WriteForm(IValidationDescriptor descriptor, FormSchemaOptions options) {
        var form = new JsonObject {
            ["validator"] = descriptor.ValidatorName
        };

        if(descriptor.ValidatedType is { } validatedType) {
            form["model"] = validatedType.FullName ?? validatedType.Name;
        }

        form["fields"] = WriteFields(descriptor.Members, prefix: string.Empty, depth: 0, options);
        return form;
    }

    private static JsonArray WriteFields(
        IReadOnlyList<IValidationMemberDescriptor> members,
        string prefix,
        int depth,
        FormSchemaOptions options) {
        var fields = new JsonArray();

        foreach(var member in members.OrderBy(static member => member.Name, StringComparer.Ordinal)) {
            fields.Add((JsonNode)WriteField(member, prefix, depth, options));
        }

        return fields;
    }

    private static JsonObject WriteField(
        IValidationMemberDescriptor member,
        string prefix,
        int depth,
        FormSchemaOptions options) {
        var path = prefix.Length == 0 ? member.Name : prefix + "." + member.Name;
        var hint = options.Hints.TryGetValue(path, out var configuredHint) ? configuredHint : null;
        var rules = ClientRulesWriter.WriteMemberRules(member.Rules, options.ClientRules);
        var nested = FindNestedDescriptor(member, out var isCollection);
        var (Count, Names) = CollectServerOnlyReasons(rules);
        var allRulesServerOnly = rules.Count > 0 && Count == rules.Count;

        var field = new JsonObject {
            ["name"] = member.Name,
            ["path"] = path,
            ["label"] = hint?.Label ?? FindDisplayName(member.Rules),
            ["input"] = hint?.Input ?? InferInput(member, rules, nested, isCollection),
            ["required"] = HasUnconditionalPresenceRule(member.Rules),
            ["readOnly"] = hint?.ReadOnly,
            ["visible"] = hint?.Visible,
            ["serverOnly"] = allRulesServerOnly,
            ["clientRules"] = rules
        };

        if(Names.Count > 0) {
            field["serverOnlyReasons"] = ToJsonArray(Names);
        }

        if(nested is not null) {
            if(depth >= options.MaxDepth) {
                field["serverOnly"] = true;
                AddServerOnlyReason(field, "nestedDepth");
            } else if(isCollection) {
                field["items"] = new JsonObject {
                    ["fields"] = WriteFields(nested.Members, path + "[]", depth + 1, options)
                };
            } else {
                field["fields"] = WriteFields(nested.Members, path, depth + 1, options);
            }
        }

        return field;
    }

    private static IValidationDescriptor? FindNestedDescriptor(
        IValidationMemberDescriptor member,
        out bool isCollection) {
        isCollection = false;

        foreach(var rule in member.Rules) {
            if(rule is not ValidationRuleDescriptor { NestedDescriptor: { } nested }) {
                continue;
            }

            if(rule.Kind is "ForEach" or "ForEachElement") {
                isCollection = true;
                return nested;
            }

            if(rule.Kind is "Nested" or "NestedValidator" or "ChildRules" or "Include") {
                return nested;
            }
        }

        return null;
    }

    private static string InferInput(
        IValidationMemberDescriptor member,
        JsonArray rules,
        IValidationDescriptor? nested,
        bool isCollection) {
        if(nested is not null) {
            return isCollection ? "list" : "group";
        }

        var memberType = member is ValidationMemberDescriptor { MemberType: { } declaredType }
            ? Nullable.GetUnderlyingType(declaredType) ?? declaredType
            : typeof(object);

        return InferInputFromType(memberType) ?? InferInputFromRules(rules);
    }

    private static string? InferInputFromType(Type memberType) {
        if(memberType == typeof(bool)) {
            return "checkbox";
        }

        if(memberType.IsEnum) {
            return "select";
        }

        if(IsNumeric(memberType)) {
            return "number";
        }

        if(memberType == typeof(DateOnly) || memberType == typeof(DateTime) || memberType == typeof(DateTimeOffset)) {
            return "date";
        }

        if(memberType == typeof(TimeOnly) || memberType == typeof(TimeSpan)) {
            return "time";
        }

        if(memberType == typeof(Uri)) {
            return "url";
        }

        return IsCollectionType(memberType) ? "list" : null;
    }

    private static string InferInputFromRules(JsonArray rules) {
        foreach(var rule in rules) {
            switch(rule?["rule"]?.GetValue<string>()) {
                case "Email":
                    return "email";
                case "Url":
                    return "url";
                case "Phone":
                    return "tel";
            }
        }

        return "text";
    }

    private static bool HasUnconditionalPresenceRule(IReadOnlyList<IValidationRuleDescriptor> rules) =>
        rules.Any(static rule =>
            !rule.HasCondition &&
            rule.Kind is "NotEmpty" or "NotNull" or "StringNotEmpty");

    private static string? FindDisplayName(IReadOnlyList<IValidationRuleDescriptor> rules) =>
        rules.Select(static rule => rule.DisplayName)
             .FirstOrDefault(static name => !string.IsNullOrWhiteSpace(name));

    private static (int Count, SortedSet<string> Names) CollectServerOnlyReasons(JsonArray rules) {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var count = 0;

        foreach(var node in rules) {
            if(node is not JsonObject rule || rule["serverOnly"]?.GetValue<bool>() is not true) {
                continue;
            }

            count++;

            if(rule["reason"]?.GetValue<string>() is { } reason) {
                names.Add(reason);
            }
        }

        return (count, names);
    }

    private static void AddServerOnlyReason(JsonObject field, string reason) {
        if(field["serverOnlyReasons"] is JsonArray existing) {
            if(!existing.Any(node => string.Equals(node?.GetValue<string>(), reason, StringComparison.Ordinal))) {
                existing.Add((JsonNode)JsonValue.Create(reason));
            }

            return;
        }

        field["serverOnlyReasons"] = ToJsonArray([reason]);
    }

    private static JsonArray ToJsonArray(IEnumerable<string> values) {
        var array = new JsonArray();

        foreach(var value in values) {
            array.Add((JsonNode)JsonValue.Create(value));
        }

        return array;
    }

    private static bool IsNumeric(Type type) =>
        type == typeof(byte) || type == typeof(sbyte) ||
        type == typeof(short) || type == typeof(ushort) ||
        type == typeof(int) || type == typeof(uint) ||
        type == typeof(long) || type == typeof(ulong) ||
        type == typeof(nint) || type == typeof(nuint) ||
        type == typeof(float) || type == typeof(double) || type == typeof(decimal);

    private static bool IsCollectionType(Type type) =>
        type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);
}
