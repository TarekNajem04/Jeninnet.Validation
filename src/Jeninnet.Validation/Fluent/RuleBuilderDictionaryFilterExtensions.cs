//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Fluent value filters for dictionary <c>ForEach</c> rules.
/// </summary>
public static class RuleBuilderDictionaryFilterExtensions {
    /// <summary>
    /// Filters the <see cref="IDictionary{TKey, TElement}"/> values validated by the immediately
    /// preceding <c>ForEach</c> rule. Original keys are preserved in error paths, and the filter
    /// runs on both validation paths.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="predicate">The value predicate.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="predicate"/> is null.</exception>
    /// <exception cref="InvalidOperationException">No dictionary <c>ForEach</c> rule immediately precedes this call.</exception>
    /// <exception cref="NotSupportedException">The builder is not the built-in fluent rule builder.</exception>
    public static IRuleBuilder<T, IDictionary<TKey, TElement>?> Where<T, TKey, TElement>(
        this IRuleBuilder<T, IDictionary<TKey, TElement>?> builder,
        Func<TElement, bool> predicate) {
        ArgumentNullException.ThrowIfNull(predicate);

        DictionaryFilter<T, IDictionary<TKey, TElement>?>.Apply<TKey, TElement>(builder, predicate, asyncFilter: null);
        return builder;
    }

    /// <summary>
    /// Filters the <see cref="IReadOnlyDictionary{TKey, TElement}"/> values validated by the immediately
    /// preceding <c>ForEach</c> rule. Original keys are preserved in error paths, and the filter
    /// runs on both validation paths.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="predicate">The value predicate.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="predicate"/> is null.</exception>
    /// <exception cref="InvalidOperationException">No dictionary <c>ForEach</c> rule immediately precedes this call.</exception>
    /// <exception cref="NotSupportedException">The builder is not the built-in fluent rule builder.</exception>
    public static IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> Where<T, TKey, TElement>(
        this IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> builder,
        Func<TElement, bool> predicate) {
        ArgumentNullException.ThrowIfNull(predicate);

        DictionaryFilter<T, IReadOnlyDictionary<TKey, TElement>?>.Apply<TKey, TElement>(builder, predicate, asyncFilter: null);
        return builder;
    }

    /// <summary>
    /// Filters the <see cref="Dictionary{TKey, TElement}"/> values validated by the immediately
    /// preceding <c>ForEach</c> rule. Original keys are preserved in error paths, and the filter
    /// runs on both validation paths.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="predicate">The value predicate.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="predicate"/> is null.</exception>
    /// <exception cref="InvalidOperationException">No dictionary <c>ForEach</c> rule immediately precedes this call.</exception>
    /// <exception cref="NotSupportedException">The builder is not the built-in fluent rule builder.</exception>
    public static IRuleBuilder<T, Dictionary<TKey, TElement>?> Where<T, TKey, TElement>(
        this IRuleBuilder<T, Dictionary<TKey, TElement>?> builder,
        Func<TElement, bool> predicate)
        where TKey : notnull {
        ArgumentNullException.ThrowIfNull(predicate);

        DictionaryFilter<T, Dictionary<TKey, TElement>?>.Apply<TKey, TElement>(builder, predicate, asyncFilter: null);
        return builder;
    }

    /// <summary>
    /// Filters the <see cref="IDictionary{TKey, TElement}"/> values validated by the immediately
    /// preceding <c>ForEach</c> rule using an asynchronous predicate. It runs on the
    /// asynchronous path only; when a synchronous filter is also configured, both must pass.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="predicate">The asynchronous value predicate.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="predicate"/> is null.</exception>
    /// <exception cref="InvalidOperationException">No dictionary <c>ForEach</c> rule immediately precedes this call.</exception>
    /// <exception cref="NotSupportedException">The builder is not the built-in fluent rule builder.</exception>
    public static IRuleBuilder<T, IDictionary<TKey, TElement>?> WhereAsync<T, TKey, TElement>(
        this IRuleBuilder<T, IDictionary<TKey, TElement>?> builder,
        Func<TElement, CancellationToken, ValueTask<bool>> predicate) {
        ArgumentNullException.ThrowIfNull(predicate);

        DictionaryFilter<T, IDictionary<TKey, TElement>?>.Apply<TKey, TElement>(builder, filter: null, predicate);
        return builder;
    }

    /// <summary>
    /// Filters the <see cref="IReadOnlyDictionary{TKey, TElement}"/> values validated by the immediately
    /// preceding <c>ForEach</c> rule using an asynchronous predicate. It runs on the
    /// asynchronous path only; when a synchronous filter is also configured, both must pass.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="predicate">The asynchronous value predicate.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="predicate"/> is null.</exception>
    /// <exception cref="InvalidOperationException">No dictionary <c>ForEach</c> rule immediately precedes this call.</exception>
    /// <exception cref="NotSupportedException">The builder is not the built-in fluent rule builder.</exception>
    public static IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> WhereAsync<T, TKey, TElement>(
        this IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> builder,
        Func<TElement, CancellationToken, ValueTask<bool>> predicate) {
        ArgumentNullException.ThrowIfNull(predicate);

        DictionaryFilter<T, IReadOnlyDictionary<TKey, TElement>?>.Apply<TKey, TElement>(builder, filter: null, predicate);
        return builder;
    }

    /// <summary>
    /// Filters the <see cref="Dictionary{TKey, TElement}"/> values validated by the immediately
    /// preceding <c>ForEach</c> rule using an asynchronous predicate. It runs on the
    /// asynchronous path only; when a synchronous filter is also configured, both must pass.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="predicate">The asynchronous value predicate.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="predicate"/> is null.</exception>
    /// <exception cref="InvalidOperationException">No dictionary <c>ForEach</c> rule immediately precedes this call.</exception>
    /// <exception cref="NotSupportedException">The builder is not the built-in fluent rule builder.</exception>
    public static IRuleBuilder<T, Dictionary<TKey, TElement>?> WhereAsync<T, TKey, TElement>(
        this IRuleBuilder<T, Dictionary<TKey, TElement>?> builder,
        Func<TElement, CancellationToken, ValueTask<bool>> predicate)
        where TKey : notnull {
        ArgumentNullException.ThrowIfNull(predicate);

        DictionaryFilter<T, Dictionary<TKey, TElement>?>.Apply<TKey, TElement>(builder, filter: null, predicate);
        return builder;
    }

    private static class DictionaryFilter<T, TCollection> {
        internal static void Apply<TKey, TElement>(
            IRuleBuilder<T, TCollection> builder,
            Func<TElement, bool>? filter,
            Func<TElement, CancellationToken, ValueTask<bool>>? asyncFilter) {
            ArgumentNullException.ThrowIfNull(builder);

            if(builder is not RuleBuilder<T, TCollection> concrete) {
                throw new NotSupportedException(
                    "Collection filters require the built-in fluent RuleBuilder<T, TProperty> implementation.");
            }

            concrete.ApplyForEachDictionaryFilter<TKey, TElement>(filter, asyncFilter);
        }
    }
}
