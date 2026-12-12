//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Provides fluent rules for common business string formats.
/// </summary>
public static class RuleBuilderFormatExtensions {
    /// <summary>Adds a lowercase-slug rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> Slug<T>(
        this IRuleBuilder<T, string?> builder,
        string? message = null) =>
        Add(builder, BusinessFormatKind.Slug, options: null, message);

    /// <summary>Adds an RFC 1123 hostname rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> Hostname<T>(
        this IRuleBuilder<T, string?> builder,
        string? message = null) =>
        Add(builder, BusinessFormatKind.Hostname, options: null, message);

    /// <summary>Adds a parseable-JSON rule with a size limit.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="maxBytes">The maximum accepted string length in bytes.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> Json<T>(
        this IRuleBuilder<T, string?> builder,
        int maxBytes = 1024 * 1024,
        string? message = null) =>
        Add(builder, BusinessFormatKind.Json, new BusinessFormatOptions { MaxBytes = maxBytes }, message);

    /// <summary>Adds a parseable-XML rule with a size limit and DTDs prohibited.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="maxBytes">The maximum accepted string length in bytes.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> Xml<T>(
        this IRuleBuilder<T, string?> builder,
        int maxBytes = 1024 * 1024,
        string? message = null) =>
        Add(builder, BusinessFormatKind.Xml, new BusinessFormatOptions { MaxBytes = maxBytes }, message);

    /// <summary>Adds a SemVer 2.0.0 rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="allowVPrefix">Whether a leading v/V is accepted.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> SemVer<T>(
        this IRuleBuilder<T, string?> builder,
        bool allowVPrefix = true,
        string? message = null) =>
        Add(builder, BusinessFormatKind.SemVer, new BusinessFormatOptions { AllowVPrefix = allowVPrefix }, message);

    /// <summary>Adds an ISO 3166-1 country-code rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="allowAlpha3">Whether alpha-3 codes are accepted.</param>
    /// <param name="regionInfoCheck">Whether RegionInfo is used as an additional check.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> CountryCode<T>(
        this IRuleBuilder<T, string?> builder,
        bool allowAlpha3 = true,
        bool regionInfoCheck = false,
        string? message = null) =>
        Add(
            builder,
            BusinessFormatKind.CountryCode,
            new BusinessFormatOptions { AllowAlpha3 = allowAlpha3, RegionInfoCheck = regionInfoCheck },
            message);

    /// <summary>Adds an ISO 639 language-code rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="allowThreeLetter">Whether three-letter codes are accepted.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> LanguageCode<T>(
        this IRuleBuilder<T, string?> builder,
        bool allowThreeLetter = true,
        string? message = null) =>
        Add(
            builder,
            BusinessFormatKind.LanguageCode,
            new BusinessFormatOptions { AllowThreeLetter = allowThreeLetter },
            message);

    /// <summary>Adds an ISO 4217 currency-code rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> CurrencyCode<T>(
        this IRuleBuilder<T, string?> builder,
        string? message = null) =>
        Add(builder, BusinessFormatKind.CurrencyCode, options: null, message);

    /// <summary>Adds an EAN-13 check-digit rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> Ean13<T>(
        this IRuleBuilder<T, string?> builder,
        string? message = null) =>
        Add(builder, BusinessFormatKind.Ean13, options: null, message);

    /// <summary>Adds a UPC-A check-digit rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> UpcA<T>(
        this IRuleBuilder<T, string?> builder,
        string? message = null) =>
        Add(builder, BusinessFormatKind.UpcA, options: null, message);

    /// <summary>Adds a hexadecimal-color rule.</summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="allowAlpha">Whether #RRGGBBAA is accepted.</param>
    /// <param name="allowShort">Whether #RGB is accepted.</param>
    /// <param name="message">Optional custom error message.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, string?> HexColor<T>(
        this IRuleBuilder<T, string?> builder,
        bool allowAlpha = true,
        bool allowShort = true,
        string? message = null) =>
        Add(
            builder,
            BusinessFormatKind.HexColor,
            new BusinessFormatOptions { AllowAlpha = allowAlpha, AllowShort = allowShort },
            message);

    private static IRuleBuilder<T, string?> Add<T>(
        IRuleBuilder<T, string?> builder,
        BusinessFormatKind kind,
        BusinessFormatOptions? options,
        string? message) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddRule(new BusinessFormatRule<T>(builder.Accessor, kind, options, message));
        return builder;
    }
}
