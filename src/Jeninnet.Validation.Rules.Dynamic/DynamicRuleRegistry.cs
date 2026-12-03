//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules.Dynamic;

/// <summary>
/// Registers explicit property accessors and builds validators from JSON rule definitions.
/// No runtime reflection is used.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
public sealed class DynamicRuleRegistry<T> {
    private readonly Dictionary<string, IDynamicPropertyRuleFactory<T>> _properties = [with(StringComparer.Ordinal)];

    /// <summary>
    /// Registers a string property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, string?> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new StringDynamicProperty<T>(new PropertyAccessor<T, string?>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers an Int32 property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, int> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, int>(new PropertyAccessor<T, int>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers a nullable Int32 property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, int?> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, int?>(new PropertyAccessor<T, int?>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers a decimal property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, decimal> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, decimal>(new PropertyAccessor<T, decimal>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers a nullable decimal property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, decimal?> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, decimal?>(new PropertyAccessor<T, decimal?>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers a double property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, double> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, double>(new PropertyAccessor<T, double>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers a nullable double property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, double?> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, double?>(new PropertyAccessor<T, double?>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers an Int64 property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, long> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, long>(new PropertyAccessor<T, long>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Registers a nullable Int64 property accessor.
    /// </summary>
    /// <param name="getter">The property getter.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>The same registry for chaining.</returns>
    public DynamicRuleRegistry<T> Property(Func<T, long?> getter, string memberName) {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);
        _properties[memberName] = new ComparableDynamicProperty<T, long?>(new PropertyAccessor<T, long?>(getter, memberName));
        return this;
    }

    /// <summary>
    /// Builds an <see cref="IValidator{T}"/> from a JSON rule document.
    /// </summary>
    /// <param name="json">A JSON document with a <c>rules</c> array.</param>
    /// <returns>A validator that executes the configured rules.</returns>
    /// <exception cref="ArgumentException"><paramref name="json"/> is null or whitespace.</exception>
    /// <exception cref="JsonException">The JSON is invalid.</exception>
    /// <exception cref="InvalidOperationException">The document or a rule definition is invalid.</exception>
    public IValidator<T> BuildValidator(string json) {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if(root.ValueKind != JsonValueKind.Object) {
            throw new InvalidOperationException("Dynamic rule document root must be a JSON object.");
        }

        if(!root.TryGetProperty("rules", out var rulesElement) || rulesElement.ValueKind != JsonValueKind.Array) {
            throw new InvalidOperationException("Dynamic rule document must contain a 'rules' array.");
        }

        var syncRules = new List<ISyncValidationRule<T>>();
        var index = 0;
        foreach(var ruleElement in rulesElement.EnumerateArray()) {
            if(ruleElement.ValueKind != JsonValueKind.Object) {
                throw new InvalidOperationException($"Rule at index {index} must be a JSON object.");
            }

            syncRules.Add(BuildRule(ruleElement, index));
            index++;
        }

        return new CompositeValidator<T>(syncRules, validatorName: $"DynamicValidator<{typeof(T).Name}>");
    }

    private ISyncValidationRule<T> BuildRule(JsonElement ruleElement, int index) {
        var property = GetRequiredString(ruleElement, "property", index);
        var kind = GetRequiredString(ruleElement, "kind", index);

        if(!_properties.TryGetValue(property, out var factory)) {
            throw new InvalidOperationException(
                $"Rule at index {index} references unregistered property '{property}'. Register an explicit accessor before building.");
        }

        var message = GetOptionalString(ruleElement, "message");
        var code = GetOptionalString(ruleElement, "code");

        try {
            return factory.CreateRule(kind, ruleElement, message, code);
        }
        catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or FormatException or JsonException) {
            throw new InvalidOperationException(
                $"Rule at index {index} for property '{property}' (kind '{kind}') is invalid: {ex.Message}", ex);
        }
    }

    private static string GetRequiredString(JsonElement element, string name, int index) {
        if(!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String) {
            throw new InvalidOperationException($"Rule at index {index} must contain a string '{name}'.");
        }

        var result = value.GetString();
        if(string.IsNullOrWhiteSpace(result)) {
            throw new InvalidOperationException($"Rule at index {index} must contain a non-empty '{name}'.");
        }

        return result;
    }

    private static string? GetOptionalString(JsonElement element, string name) {
        if(!element.TryGetProperty(name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }
}

internal interface IDynamicPropertyRuleFactory<T> {
    ISyncValidationRule<T> CreateRule(string kind, JsonElement ruleElement, string? message, string? code);
}
