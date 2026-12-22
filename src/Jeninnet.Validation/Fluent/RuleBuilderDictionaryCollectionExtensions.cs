//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Provides fluent extension methods for validating dictionary values with a child validator.
/// Error paths preserve the dictionary key (for example, <c>Items["key"].Name</c>).
/// </summary>
public static class RuleBuilderDictionaryCollectionExtensions {
    /// <summary>
    /// Applies synchronous and asynchronous child validators to each value of a mutable dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="syncValidator">The synchronous validator for the values.</param>
    /// <param name="asyncValidator">The asynchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IDictionary<TKey, TElement>?> builder,
        ISyncValidator<TElement>? syncValidator,
        IAsyncValidator<TElement>? asyncValidator) {
        ArgumentNullException.ThrowIfNull(builder);

        var rule = new ForEachDictionaryRule<T, TKey, TElement>(builder.Accessor, syncValidator, asyncValidator);
        RegisterRule(builder, rule, rule, syncValidator is not null, asyncValidator is not null);
        return builder;
    }

    /// <summary>
    /// Applies a combined synchronous and asynchronous child validator to each value of a mutable dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IDictionary<TKey, TElement>?> builder,
        IValidator<TElement> validator) {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(validator, null);
    }

    /// <summary>
    /// Applies a synchronous child validator to each value of a mutable dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The synchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IDictionary<TKey, TElement>?> builder,
        ISyncValidator<TElement> validator) {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(validator, null);
    }

    /// <summary>
    /// Applies an asynchronous child validator to each value of a mutable dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The asynchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IDictionary<TKey, TElement>?> builder,
        IAsyncValidator<TElement> validator) {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(null, validator);
    }

    /// <summary>
    /// Applies synchronous and asynchronous child validators to each value of a read-only dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="syncValidator">The synchronous validator for the values.</param>
    /// <param name="asyncValidator">The asynchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> builder,
        ISyncValidator<TElement>? syncValidator,
        IAsyncValidator<TElement>? asyncValidator) {
        ArgumentNullException.ThrowIfNull(builder);

        var rule = new ForEachDictionaryRule<T, TKey, TElement>(builder.Accessor, syncValidator, asyncValidator);
        RegisterRule(builder, rule, rule, syncValidator is not null, asyncValidator is not null);
        return builder;
    }

    /// <summary>
    /// Applies a combined synchronous and asynchronous child validator to each value of a read-only dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> builder,
        IValidator<TElement> validator) {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(validator, null);
    }

    /// <summary>
    /// Applies a synchronous child validator to each value of a read-only dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The synchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> builder,
        ISyncValidator<TElement> validator) {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(validator, null);
    }

    /// <summary>
    /// Applies an asynchronous child validator to each value of a read-only dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The asynchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, IReadOnlyDictionary<TKey, TElement>?> builder,
        IAsyncValidator<TElement> validator) {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(null, validator);
    }

    /// <summary>
    /// Applies synchronous and asynchronous child validators to each value of a concrete dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="syncValidator">The synchronous validator for the values.</param>
    /// <param name="asyncValidator">The asynchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, Dictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, Dictionary<TKey, TElement>?> builder,
        ISyncValidator<TElement>? syncValidator,
        IAsyncValidator<TElement>? asyncValidator)
        where TKey : notnull {
        ArgumentNullException.ThrowIfNull(builder);

        var accessor = ValidatorFactory.Accessor<T, IDictionary<TKey, TElement>?>(
            instance => builder.Accessor.Getter(instance),
            builder.Accessor.MemberName);
        var rule = new ForEachDictionaryRule<T, TKey, TElement>(accessor, syncValidator, asyncValidator);
        RegisterRule(builder, rule, rule, syncValidator is not null, asyncValidator is not null);
        return builder;
    }

    /// <summary>
    /// Applies a combined synchronous and asynchronous child validator to each value of a concrete dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, Dictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, Dictionary<TKey, TElement>?> builder,
        IValidator<TElement> validator)
        where TKey : notnull {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(validator, null);
    }

    /// <summary>
    /// Applies a synchronous child validator to each value of a concrete dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The synchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, Dictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, Dictionary<TKey, TElement>?> builder,
        ISyncValidator<TElement> validator)
        where TKey : notnull {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(validator, null);
    }

    /// <summary>
    /// Applies an asynchronous child validator to each value of a concrete dictionary.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TKey">The dictionary key type.</typeparam>
    /// <typeparam name="TElement">The dictionary value type.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="validator">The asynchronous validator for the values.</param>
    /// <returns>The same rule builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IRuleBuilder<T, Dictionary<TKey, TElement>?> ForEach<T, TKey, TElement>(
        this IRuleBuilder<T, Dictionary<TKey, TElement>?> builder,
        IAsyncValidator<TElement> validator)
        where TKey : notnull {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.ForEach(null, validator);
    }

    private static void RegisterRule<T, TProperty>(
        IRuleBuilder<T, TProperty> builder,
        ISyncValidationRule<T> syncRule,
        IAsyncValidationRule<T> asyncRule,
        bool hasSyncValidator,
        bool hasAsyncValidator) {
        if(hasSyncValidator || !hasAsyncValidator) {
            builder.AddRule(syncRule);
        }

        if(hasAsyncValidator) {
            builder.AddAsyncRule(asyncRule);
        }
    }
}
