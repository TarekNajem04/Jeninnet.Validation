//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules.Dynamic;

internal sealed class ComparableDynamicProperty<T, TProp>(
    IPropertyAccessor<T, TProp> accessor,
    Func<JsonElement, string, TProp> parseValue) : IDynamicPropertyRuleFactory<T> {
    private const string VALUE_KEY = "value";
    private const string THRESHOLD_KEY = "threshold";

    public ComparableDynamicProperty(IPropertyAccessor<T, TProp> accessor)
        : this(accessor, CreateParser()) {
    }

    public ISyncValidationRule<T> CreateRule(string kind, JsonElement ruleElement, string? message, string? code) =>
        kind switch {
            "NotNull" => new NotNullRule<T, TProp>(accessor, message, code ?? ValidationMessageKeys.NOT_NULL),
            "Equal" => new EqualRule<T, TProp>(accessor, ReadValue(ruleElement, VALUE_KEY, "comparisonValue"), message, code ?? ValidationMessageKeys.EQUAL),
            "NotEqual" => new NotEqualRule<T, TProp>(accessor, ReadValue(ruleElement, VALUE_KEY, "comparisonValue"), message, code ?? ValidationMessageKeys.NOT_EQUAL),
            "GreaterThan" => new GreaterThanRule<T, TProp>(accessor, ReadValue(ruleElement, VALUE_KEY, THRESHOLD_KEY), message, code ?? ValidationMessageKeys.GREATER_THAN),
            "GreaterThanOrEqual" => new GreaterThanOrEqualRule<T, TProp>(accessor, ReadValue(ruleElement, VALUE_KEY, THRESHOLD_KEY), message, code ?? ValidationMessageKeys.GREATER_THAN_OR_EQUAL),
            "LessThan" => new LessThanRule<T, TProp>(accessor, ReadValue(ruleElement, VALUE_KEY, THRESHOLD_KEY), message),
            "LessThanOrEqual" => new LessThanOrEqualRule<T, TProp>(accessor, ReadValue(ruleElement, VALUE_KEY, THRESHOLD_KEY), message, code ?? ValidationMessageKeys.LESS_THAN_OR_EQUAL),
            "InclusiveBetween" => new InclusiveBetweenRule<T, TProp>(accessor, ReadValue(ruleElement, "from", "min"), ReadValue(ruleElement, "to", "max"), message, code ?? ValidationMessageKeys.INCLUSIVE_BETWEEN),
            "ExclusiveBetween" => new ExclusiveBetweenRule<T, TProp>(accessor, ReadValue(ruleElement, "from", "min"), ReadValue(ruleElement, "to", "max"), message, code ?? ValidationMessageKeys.EXCLUSIVE_BETWEEN),
            _ => throw new InvalidOperationException($"Unsupported rule kind '{kind}' for property '{accessor.MemberName}'.")
        };

    private TProp ReadValue(JsonElement element, string primary, string alias) {
        if(element.TryGetProperty(primary, out var value)) {
            return parseValue(value, primary);
        }

        if(element.TryGetProperty(alias, out value)) {
            return parseValue(value, alias);
        }

        throw new InvalidOperationException($"Rule requires numeric/value property '{primary}' (or '{alias}').");
    }

    private static Func<JsonElement, string, TProp> CreateParser() {
        var target = Nullable.GetUnderlyingType(typeof(TProp)) ?? typeof(TProp);

        if(target == typeof(int)) {
            return (e, n) => (TProp)(object)ReadInt32(e, n);
        }

        if(target == typeof(long)) {
            return (e, n) => (TProp)(object)ReadInt64(e, n);
        }

        if(target == typeof(decimal)) {
            return (e, n) => (TProp)(object)ReadDecimal(e, n);
        }

        if(target == typeof(double)) {
            return (e, n) => (TProp)(object)ReadDouble(e, n);
        }

        if(target == typeof(float)) {
            return (e, n) => (TProp)(object)ReadSingle(e, n);
        }

        if(target == typeof(short)) {
            return (e, n) => (TProp)(object)ReadInt16(e, n);
        }

        throw new InvalidOperationException($"Unsupported dynamic property type '{typeof(TProp)}'.");
    }

    private static int ReadInt32(JsonElement e, string name) =>
        e.TryGetInt32(out var v) ? v : throw new InvalidOperationException($"Property '{name}' must be an Int32.");
    private static long ReadInt64(JsonElement e, string name) =>
        e.TryGetInt64(out var v) ? v : throw new InvalidOperationException($"Property '{name}' must be an Int64.");
    private static decimal ReadDecimal(JsonElement e, string name) =>
        e.TryGetDecimal(out var v) ? v : throw new InvalidOperationException($"Property '{name}' must be a decimal.");
    private static double ReadDouble(JsonElement e, string name) =>
        e.TryGetDouble(out var v) ? v : throw new InvalidOperationException($"Property '{name}' must be a double.");
    private static float ReadSingle(JsonElement e, string name) =>
        e.TryGetSingle(out var v) ? v : throw new InvalidOperationException($"Property '{name}' must be a float.");
    private static short ReadInt16(JsonElement e, string name) =>
        e.TryGetInt16(out var v) ? v : throw new InvalidOperationException($"Property '{name}' must be an Int16.");
}
