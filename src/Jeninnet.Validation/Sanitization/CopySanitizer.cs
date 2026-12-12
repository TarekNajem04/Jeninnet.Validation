//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sanitization;

/// <summary>
/// Produces a sanitized copy of a model without mutating the original.
/// </summary>
/// <typeparam name="T">The model type.</typeparam>
public interface ICopySanitizer<T> {
    /// <summary>
    /// Returns a sanitized copy of <paramref name="instance"/>.
    /// </summary>
    /// <param name="instance">The model instance.</param>
    /// <returns>The sanitized copy, or the same instance when no value changed.</returns>
    T SanitizeCopy(T instance);
}

/// <summary>
/// Extension helpers for <see cref="ICopySanitizer{T}"/>.
/// </summary>
public static class CopySanitizerExtensions {
    /// <summary>
    /// Returns a sanitized copy of <paramref name="instance"/>.
    /// </summary>
    /// <typeparam name="T">The model type.</typeparam>
    /// <param name="sanitizer">The copy sanitizer.</param>
    /// <param name="instance">The model instance.</param>
    /// <returns>The sanitized copy, or the same instance when no value changed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sanitizer"/> is null.</exception>
    public static T Sanitize<T>(this ICopySanitizer<T> sanitizer, T instance) {
        ArgumentNullException.ThrowIfNull(sanitizer);

        return sanitizer.SanitizeCopy(instance);
    }
}
