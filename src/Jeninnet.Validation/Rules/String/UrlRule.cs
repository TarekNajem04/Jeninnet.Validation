//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// A specialized, type-specific rule for ensuring that a string member is a valid URL.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <remarks>
/// Initializes a new rule with the historical <see cref="UrlPolicy.Absolute"/> policy.
/// </remarks>
/// <param name="accessor">The property accessor.</param>
/// <param name="message">The optional error message.</param>
/// <param name="messageKey">The key for the validation message.</param>
public sealed class UrlRule<T>(IPropertyAccessor<T, string?> accessor, string? message, string? messageKey = ValidationMessageKeys.URL) : UrlRule<T, string?>(accessor, message, messageKey) {
}

/// <summary>
/// A specialized, type-specific rule for ensuring that a string member is a valid URL.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type (string or nullable string).</typeparam>
/// <remarks>
/// Initializes a new rule with the historical <see cref="UrlPolicy.Absolute"/> policy.
/// </remarks>
/// <param name="accessor">The property accessor.</param>
/// <param name="message">The optional error message.</param>
/// <param name="messageKey">The key for the validation message.</param>
public class UrlRule<T, TProperty>(IPropertyAccessor<T, TProperty> accessor, string? message, string? messageKey = ValidationMessageKeys.URL) : SyncValidateRule<T, TProperty>(accessor, message, messageKey) {

    /// <summary>
    /// Gets the URL policy. The default is <see cref="UrlPolicy.Absolute"/>.
    /// </summary>
    public UrlPolicy Policy { get; init; } = UrlPolicy.Absolute;

    /// <inheritdoc />
    protected override void ValidateValue(TProperty value, in ValidationContext<T> context, ValidationErrorCollector errors) {
        ArgumentNullException.ThrowIfNull(errors);
        if(value is not string s || string.IsNullOrEmpty(s)) {
            return;
        }

        var valid = Policy switch {
            UrlPolicy.Absolute => IsAbsolute(s),
            UrlPolicy.HttpOrHttps => IsHttpOrHttps(s),
            UrlPolicy.RelativeOrAbsolute => IsRelativeOrAbsolute(s),
            _ => false
        };

        if(!valid) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        Policy is UrlPolicy.Absolute
            ? base.GetMetadataParameters()
            : new Dictionary<string, object?> { { "Policy", Policy } };

    private static bool IsHttpOrHttps(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
         string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) &&
        !string.IsNullOrEmpty(uri.Host);

    private static bool IsAbsolute(string value) =>
        // A leading path separator is treated as a file path on Unix but as a relative reference
        // on Windows. Require an explicit scheme so both platforms agree.
        value.Contains(':', StringComparison.Ordinal) &&
               Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               !string.IsNullOrEmpty(uri.Scheme);

    private static bool IsRelativeOrAbsolute(string value) {
        // A raw whitespace character is not valid in an absolute URI or a relative reference.
        // Percent-encoded whitespace remains valid.
        if(string.IsNullOrWhiteSpace(value)) {
            return false;
        }

        for(var i = 0; i < value.Length; i++) {
            if(char.IsWhiteSpace(value[i])) {
                return false;
            }
        }

        return Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out _);
    }
}
