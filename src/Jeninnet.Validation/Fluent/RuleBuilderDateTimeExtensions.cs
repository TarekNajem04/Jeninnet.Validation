//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Provides fluent extension methods for configuring date and time validation rules.
/// </summary>
public static class RuleBuilderDateTimeExtensions {
    // =======================================================================
    //  Before
    // =======================================================================

    /// <summary>
    /// Adds a before-date validation rule.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date/time type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="threshold">The maximum exclusive date/time value.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> Before<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        TValue threshold,
        string? message = null
    ) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddRule(new BeforeRule<T, TValue>(builder.Accessor, threshold, message));
        return builder;
    }

    // =======================================================================
    //  After
    // =======================================================================

    /// <summary>
    /// Adds an after-date validation rule.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date/time type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="threshold">The minimum exclusive date/time value.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> After<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        TValue threshold,
        string? message = null
    ) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddRule(new AfterRule<T, TValue>(builder.Accessor, threshold, message));
        return builder;
    }

    // =======================================================================
    //  Age rules
    // =======================================================================

    /// <summary>
    /// Adds a minimum-age rule evaluated against the current UTC date.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years) =>
        AddAgeRule(builder, years, asOf: null, includeToday: true, message: null, minimum: true);

    /// <summary>
    /// Adds a minimum-age rule evaluated against the current UTC date with the specified message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        string? message) =>
        AddAgeRule(builder, years, asOf: null, includeToday: true, message, minimum: true);

    /// <summary>
    /// Adds a minimum-age rule evaluated against the current UTC date with an explicit birthday
    /// policy and the specified message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        bool includeToday,
        string? message) =>
        AddAgeRule(builder, years, asOf: null, includeToday, message, minimum: true);

    /// <summary>
    /// Adds a deterministic minimum-age rule evaluated against a fixed reference date with the
    /// specified message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf,
        string? message) =>
        AddAgeRule(builder, years, asOf, includeToday: true, message, minimum: true);

    /// <summary>
    /// Adds a deterministic minimum-age rule evaluated against a fixed reference date with an
    /// explicit birthday policy.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf,
        bool includeToday,
        string? message) =>
        AddAgeRule(builder, years, asOf, includeToday, message, minimum: true);

    /// <summary>
    /// Adds a minimum-age rule evaluated against the current UTC date with an explicit birthday policy.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        bool includeToday) =>
        AddAgeRule(builder, years, asOf: null, includeToday, message: null, minimum: true);

    /// <summary>
    /// Adds a deterministic minimum-age rule evaluated against a fixed reference date.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf) =>
        AddAgeRule(builder, years, asOf, includeToday: true, message: null, minimum: true);

    /// <summary>
    /// Adds a deterministic minimum-age rule with a fixed reference date and birthday policy.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The minimum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MinimumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf,
        bool includeToday) =>
        AddAgeRule(builder, years, asOf, includeToday, message: null, minimum: true);

    /// <summary>
    /// Adds a maximum-age rule evaluated against the current UTC date.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years) =>
        AddAgeRule(builder, years, asOf: null, includeToday: true, message: null, minimum: false);

    /// <summary>
    /// Adds a maximum-age rule evaluated against the current UTC date with the specified message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        string? message) =>
        AddAgeRule(builder, years, asOf: null, includeToday: true, message, minimum: false);

    /// <summary>
    /// Adds a maximum-age rule evaluated against the current UTC date with an explicit birthday
    /// policy and the specified message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        bool includeToday,
        string? message) =>
        AddAgeRule(builder, years, asOf: null, includeToday, message, minimum: false);

    /// <summary>
    /// Adds a deterministic maximum-age rule evaluated against a fixed reference date with the
    /// specified message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf,
        string? message) =>
        AddAgeRule(builder, years, asOf, includeToday: true, message, minimum: false);

    /// <summary>
    /// Adds a deterministic maximum-age rule evaluated against a fixed reference date with an
    /// explicit birthday policy.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf,
        bool includeToday,
        string? message) =>
        AddAgeRule(builder, years, asOf, includeToday, message, minimum: false);

    /// <summary>
    /// Adds a maximum-age rule evaluated against the current UTC date with an explicit birthday policy.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        bool includeToday) =>
        AddAgeRule(builder, years, asOf: null, includeToday, message: null, minimum: false);

    /// <summary>
    /// Adds a deterministic maximum-age rule evaluated against a fixed reference date.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf) =>
        AddAgeRule(builder, years, asOf, includeToday: true, message: null, minimum: false);

    /// <summary>
    /// Adds a deterministic maximum-age rule with a fixed reference date and birthday policy.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The date member type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="years">The maximum age in completed years.</param>
    /// <param name="asOf">The fixed reference date.</param>
    /// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is not a supported date shape.</exception>
    public static IRuleBuilder<T, TValue> MaximumAge<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly asOf,
        bool includeToday) =>
        AddAgeRule(builder, years, asOf, includeToday, message: null, minimum: false);

    private static IRuleBuilder<T, TValue> AddAgeRule<T, TValue>(
        IRuleBuilder<T, TValue> builder,
        int years,
        DateOnly? asOf,
        bool includeToday,
        string? message,
        bool minimum) {
        ArgumentNullException.ThrowIfNull(builder);

        if(minimum) {
            builder.AddRule(new MinimumAgeRule<T, TValue>(
                builder.Accessor, years, asOf, includeToday, message));
        } else {
            builder.AddRule(new MaximumAgeRule<T, TValue>(
                builder.Accessor, years, asOf, includeToday, message));
        }

        return builder;
    }
}
