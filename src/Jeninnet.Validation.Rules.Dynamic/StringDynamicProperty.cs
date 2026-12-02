//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules.Dynamic;

internal sealed class StringDynamicProperty<T>(IPropertyAccessor<T, string?> accessor) : IDynamicPropertyRuleFactory<T> {
    public ISyncValidationRule<T> CreateRule(string kind, JsonElement ruleElement, string? message, string? code) {
        var effectiveMessage = message;
        var messageKey = code;

        return kind switch {
            "NotNull" => new NotNullRule<T, string?>(accessor, effectiveMessage, messageKey ?? ValidationMessageKeys.NOT_NULL),
            "NotEmpty" => new StringNotEmptyRule<T>(accessor, effectiveMessage, messageKey ?? ValidationMessageKeys.NOT_EMPTY),
            "MaximumLength" or "MaxLength" => new LengthRule<T, string?>(accessor, 0, GetRequiredInt(ruleElement, "max"), effectiveMessage, messageKey ?? ValidationMessageKeys.LENGTH),
            "MinimumLength" or "MinLength" => new LengthRule<T, string?>(accessor, GetRequiredInt(ruleElement, "min"), int.MaxValue, effectiveMessage, messageKey ?? ValidationMessageKeys.LENGTH),
            "Length" => new LengthRule<T, string?>(accessor, GetRequiredInt(ruleElement, "min"), GetRequiredInt(ruleElement, "max"), effectiveMessage, messageKey ?? ValidationMessageKeys.LENGTH),
            "ExactLength" => new ExactLengthRule<T, string?>(accessor, GetRequiredInt(ruleElement, "length"), effectiveMessage, messageKey ?? ValidationMessageKeys.EXACT_LENGTH),
            "Email" => new EmailRule<T>(accessor, effectiveMessage, messageKey ?? ValidationMessageKeys.EMAIL),
            "Regex" or "Matches" => CreateRegexRule(ruleElement, effectiveMessage, messageKey),
            "Url" => new UrlRule<T>(accessor, effectiveMessage, messageKey ?? ValidationMessageKeys.URL),
            "CreditCard" => new CreditCardRule<T>(accessor, effectiveMessage, messageKey ?? ValidationMessageKeys.CREDIT_CARD),
            _ => throw new InvalidOperationException($"Unsupported rule kind '{kind}' for string property '{accessor.MemberName}'.")
        };
    }

    private RegexMatchRule<T> CreateRegexRule(JsonElement ruleElement, string? message, string? messageKey) {
        var pattern = GetRequiredString(ruleElement, "pattern");
        return new RegexMatchRule<T>(accessor, new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)), message, messageKey ?? ValidationMessageKeys.REGEX);
    }

    private static int GetRequiredInt(JsonElement element, string name) {
        if(!element.TryGetProperty(name, out var value) || !value.TryGetInt32(out var result)) {
            throw new InvalidOperationException($"Rule requires integer property '{name}'.");
        }

        return result;
    }

    private static string GetRequiredString(JsonElement element, string name) {
        if(!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(value.GetString())) {
            throw new InvalidOperationException($"Rule requires string property '{name}'.");
        }

        return value.GetString()!;
    }
}
