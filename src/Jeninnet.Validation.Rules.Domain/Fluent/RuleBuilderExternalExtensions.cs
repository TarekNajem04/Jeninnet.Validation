//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Fluent authoring for the optional external-check rules.
/// </summary>
public static class RuleBuilderExternalExtensions {
    /// <summary>
    /// Adds an async uniqueness rule. The delegate returns <see langword="true"/> when the value
    /// already exists.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="existsAsync">The caller-supplied existence check.</param>
    /// <returns>The rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="existsAsync"/> is null.</exception>
    public static IRuleBuilder<T, TValue> UniqueAsync<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync) =>
        Add(builder, existsAsync, options: null, originalValueSelector: null, message: null);

    /// <summary>
    /// Adds an async uniqueness rule with a custom message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="existsAsync">The caller-supplied existence check.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> UniqueAsync<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync,
        string? message) =>
        Add(builder, existsAsync, options: null, originalValueSelector: null, message);

    /// <summary>
    /// Adds an async uniqueness rule with explicit null/empty/cache options.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="existsAsync">The caller-supplied existence check.</param>
    /// <param name="options">The check options.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> UniqueAsync<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync,
        ExternalCheckOptions options) =>
        Add(builder, existsAsync, options, originalValueSelector: null, message: null);

    /// <summary>
    /// Adds an async uniqueness rule with explicit options and a custom message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="existsAsync">The caller-supplied existence check.</param>
    /// <param name="options">The check options.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> UniqueAsync<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync,
        ExternalCheckOptions options,
        string? message) =>
        Add(builder, existsAsync, options, originalValueSelector: null, message);

    /// <summary>
    /// Adds an async uniqueness rule that skips the lookup when the value equals the original value.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="existsAsync">The caller-supplied existence check.</param>
    /// <param name="originalValueSelector">Selects the original value from the model.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> UniqueAsync<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync,
        Func<T, TValue?> originalValueSelector) =>
        Add(builder, existsAsync, options: null, originalValueSelector, message: null);

    /// <summary>
    /// Adds an async uniqueness rule that skips the lookup when the value equals the original value,
    /// with a custom message.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="existsAsync">The caller-supplied existence check.</param>
    /// <param name="originalValueSelector">Selects the original value from the model.</param>
    /// <param name="message">The custom error message; pass <see langword="null"/> for the default.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilder<T, TValue> UniqueAsync<T, TValue>(
        this IRuleBuilder<T, TValue> builder,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync,
        Func<T, TValue?> originalValueSelector,
        string? message) =>
        Add(builder, existsAsync, options: null, originalValueSelector, message);

    private static IRuleBuilder<T, TValue> Add<T, TValue>(
        IRuleBuilder<T, TValue> builder,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync,
        ExternalCheckOptions? options,
        Func<T, TValue?>? originalValueSelector,
        string? message) {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(existsAsync);

        builder.AddAsyncRule(new UniqueAsyncRule<T, TValue>(
            builder.Accessor,
            existsAsync,
            options,
            originalValueSelector,
            message));

        return builder;
    }
}
