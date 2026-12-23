//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.Customization;

/// <summary>
/// A custom synchronous validation rule that verifies if a string starts with a specific prefix.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <param name="accessor">The property accessor.</param>
/// <param name="prefix">The prefix to check.</param>
/// <param name="message">The optional error message.</param>
public sealed class StartsWithRule<T>(
    IPropertyAccessor<T, string?> accessor,
    string prefix,
    string? message = null
) : SyncValidateRule<T, string?>(accessor, message) {
    /// <summary>
    /// Validates the specified value.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="context">The validation context.</param>
    /// <param name="errors">The collector for validation errors.</param>
    protected override void ValidateValue(string? value, in ValidationContext<T> context, ValidationErrorCollector errors) {
        ArgumentNullException.ThrowIfNull(errors);
        if(value?.StartsWith(prefix, StringComparison.Ordinal) == false) {
            errors.Add(context.GetFullPath(Accessor.MemberName), $"Value must start with '{prefix}'.");
        }
    }
}
