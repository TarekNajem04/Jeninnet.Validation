//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that a string member is a valid phone number.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <remarks>
/// Initializes a new rule with the historical <see cref="PhonePolicy.Loose"/> policy.
/// </remarks>
/// <param name="accessor">The property accessor.</param>
/// <param name="message">The optional error message.</param>
/// <param name="messageKey">The key for the validation message.</param>
public sealed class PhoneRule<T>(IPropertyAccessor<T, string?> accessor, string? message, string? messageKey = ValidationMessageKeys.PHONE) : PhoneRule<T, string?>(accessor, message, messageKey) {
}

/// <summary>
/// Ensures that a string member is a valid phone number.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type.</typeparam>
/// <remarks>
/// Initializes a new rule with the historical <see cref="PhonePolicy.Loose"/> policy.
/// </remarks>
/// <param name="accessor">The property accessor.</param>
/// <param name="message">The optional error message.</param>
/// <param name="messageKey">The key for the validation message.</param>
public class PhoneRule<T, TProperty>(IPropertyAccessor<T, TProperty> accessor, string? message, string? messageKey = ValidationMessageKeys.PHONE) : SyncValidateRule<T, TProperty>(accessor, message, messageKey) {

    /// <summary>
    /// Gets the phone-number policy. The default is <see cref="PhonePolicy.Loose"/>.
    /// </summary>
    public PhonePolicy Policy { get; init; } = PhonePolicy.Loose;

    /// <inheritdoc />
    protected override void ValidateValue(TProperty value, in ValidationContext<T> context, ValidationErrorCollector errors) {
        ArgumentNullException.ThrowIfNull(errors);
        if(value is not string s || string.IsNullOrWhiteSpace(s)) {
            return; // Use NotEmpty for mandatory checks
        }

        var valid = Policy switch {
            PhonePolicy.Loose => StringRegexes.Phone.IsMatch(s),
            PhonePolicy.International => IsInternational(s),
            PhonePolicy.E164 => IsE164(s),
            PhonePolicy.NorthAmerican => IsNorthAmerican(s),
            _ => false
        };

        if(!valid) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        Policy is PhonePolicy.Loose
            ? base.GetMetadataParameters()
            : new Dictionary<string, object?> { { "Policy", Policy } };

    private static bool IsInternational(string value) {
        var digits = 0;

        for(var i = 0; i < value.Length; i++) {
            var character = value[i];

            if(character is >= '0' and <= '9') {
                digits++;
                continue;
            }

            if(character is ' ' or '-' or '(' or ')' or '.') {
                continue;
            }

            if(character is '+' && i is 0) {
                continue;
            }

            return false;
        }

        return digits is >= 7 and <= 15;
    }

    private static bool IsE164(string value) {
        if(value.Length is < 8 or > 16 || value[0] is not '+') {
            return false;
        }

        if(value[1] is < '1' or > '9') {
            return false;
        }

        for(var i = 2; i < value.Length; i++) {
            if(value[i] is < '0' or > '9') {
                return false;
            }
        }

        return true;
    }

    private static bool IsNorthAmerican(string value) {
        var digits = 0;
        var firstDigit = '\0';
        var hasPlus = false;

        if(!TryReadNorthAmericanDigits(value, ref digits, ref firstDigit, ref hasPlus)) {
            return false;
        }

        if(hasPlus && firstDigit is not '1') {
            return false;
        }

        return digits is 10 || (digits is 11 && firstDigit is '1');
    }

    private static bool TryReadNorthAmericanDigits(
        string value,
        ref int digits,
        ref char firstDigit,
        ref bool hasPlus) {
        for(var i = 0; i < value.Length; i++) {
            var character = value[i];

            if(character is >= '0' and <= '9') {
                if(digits is 0) {
                    firstDigit = character;
                }

                digits++;
                continue;
            }

            if(character is ' ' or '-' or '(' or ')' or '.') {
                continue;
            }

            if(character is '+' && i is 0) {
                hasPlus = true;
                continue;
            }

            return false;
        }

        return true;
    }
}
