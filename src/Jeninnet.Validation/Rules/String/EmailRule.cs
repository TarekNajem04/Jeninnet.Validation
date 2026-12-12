//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Rules;

/// <summary>
/// A specialized, type-specific rule for ensuring that a string member is a valid email address.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <remarks>
/// Initializes a new rule with the historical <see cref="EmailMode.Simple"/> grammar.
/// </remarks>
/// <param name="accessor">The property accessor.</param>
/// <param name="message">The optional error message.</param>
/// <param name="messageKey">The key for the validation message.</param>
public sealed class EmailRule<T>(IPropertyAccessor<T, string?> accessor, string? message, string? messageKey = ValidationMessageKeys.EMAIL) : EmailRule<T, string?>(accessor, message, messageKey) { }

/// <summary>
/// A specialized, type-specific rule for ensuring that a string member is a valid email address.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type (string or nullable string).</typeparam>
/// <remarks>
/// Initializes a new rule with the historical <see cref="EmailMode.Simple"/> grammar.
/// </remarks>
/// <param name="accessor">The property accessor.</param>
/// <param name="message">The optional error message.</param>
/// <param name="messageKey">The key for the validation message.</param>
public class EmailRule<T, TProperty>(IPropertyAccessor<T, TProperty> accessor, string? message, string? messageKey = ValidationMessageKeys.EMAIL) : SyncValidateRule<T, TProperty>(accessor, message, messageKey) {

    /// <summary>
    /// Gets the email grammar. The default is <see cref="EmailMode.Simple"/>.
    /// </summary>
    public EmailMode Mode { get; init; } = EmailMode.Simple;

    /// <summary>
    /// Validates the specified value.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="context">The validation context.</param>
    /// <param name="errors">The collector for validation errors.</param>
    protected override void ValidateValue(TProperty value, in ValidationContext<T> context, ValidationErrorCollector errors) {
        ArgumentNullException.ThrowIfNull(errors);
        if(value is not string s || string.IsNullOrEmpty(s)) {
            return;
        }

        var valid = Mode switch {
            EmailMode.Simple => StringRegexes.Email.IsMatch(s),
            EmailMode.Html5 => StringRegexes.Html5Email.IsMatch(s),
            EmailMode.Rfc5322 => IsRfc5322Address(s),
            _ => false
        };

        if(!valid) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        Mode is EmailMode.Simple
            ? base.GetMetadataParameters()
            : new Dictionary<string, object?> { { "Mode", Mode } };

    private static bool IsRfc5322Address(string value) =>
        // MailAddress accepts display names ("Ada <ada@example.com>"); the rule is for the address
        // itself, so require the parsed address to round-trip to the input.
        MailAddress.TryCreate(value, out var address) &&
               string.Equals(address.Address, value, StringComparison.Ordinal);
}
