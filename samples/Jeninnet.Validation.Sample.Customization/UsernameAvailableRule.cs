//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.Customization;

/// <summary>
/// A custom asynchronous validation rule that simulates an external check (e.g., database).
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <param name="accessor">The property accessor.</param>
/// <param name="message">The optional error message.</param>
public sealed class UsernameAvailableRule<T>(
    IPropertyAccessor<T, string?> accessor,
    string? message = null
) : IAsyncValidationRule<T> {
    /// <summary>
    /// Validates the specified value asynchronously.
    /// </summary>
    /// <param name="context">The validation context.</param>
    /// <param name="errors">The collector for validation errors.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async ValueTask ValidateAsync(ValidationContext<T> context, ValidationErrorCollector errors, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(errors);
        var value = accessor.GetValue(context.Instance);
        if(string.IsNullOrWhiteSpace(value)) {
            return;
        }

        // Simulate network/database delay
        await Task.Delay(100, cancellationToken).ConfigureAwait(false);

        if(value.Equals("admin", StringComparison.OrdinalIgnoreCase)) {
            errors.Add(new ValidationError(
                context.GetFullPath(accessor.MemberName),
                message ?? "Username 'admin' is already taken."
            ));
        }
    }
}
