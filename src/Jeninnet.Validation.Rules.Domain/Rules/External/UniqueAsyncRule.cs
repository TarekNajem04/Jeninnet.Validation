//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that a value does not already exist according to a caller-supplied asynchronous check.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The value type.</typeparam>
/// <remarks>
/// <para>
/// The delegate returns <see langword="true"/> when the value already exists. The rule never catches
/// cancellation or infrastructure exceptions; they propagate so an outage cannot become "valid".
/// </para>
/// <para>
/// Results are cached for one validation walk in <see cref="ValidationContext{T}.RootData"/>, keyed
/// by the delegate identity. The cache is not global; a concurrent write can still race. A unique
/// index or database constraint remains the authority.
/// </para>
/// </remarks>
public sealed class UniqueAsyncRule<T, TValue> : AsyncValidateRule<T, TValue> {
    private static readonly ConditionalWeakTable<Delegate, CacheIdentity> _cacheIdentities = [];
    private static int _nextCacheId;

    private readonly Func<TValue, CancellationToken, ValueTask<bool>> _existsAsync;
    private readonly ExternalCheckOptions _options;
    private readonly Func<T, TValue?>? _originalValueSelector;
    private readonly string _cacheKey;

    /// <summary>
    /// Initializes a new instance of the <see cref="UniqueAsyncRule{T, TValue}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor.</param>
    /// <param name="existsAsync">Returns <see langword="true"/> when the value already exists.</param>
    /// <param name="options">The null/empty/cache options; defaults are used when null.</param>
    /// <param name="originalValueSelector">The original value for update scenarios; null disables the skip.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The key for the validation message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/> or <paramref name="existsAsync"/> is null.</exception>
    public UniqueAsyncRule(
        IPropertyAccessor<T, TValue> accessor,
        Func<TValue, CancellationToken, ValueTask<bool>> existsAsync,
        ExternalCheckOptions? options,
        Func<T, TValue?>? originalValueSelector,
        string? message,
        string? messageKey = ValidationMessageKeys.UNIQUE_ASYNC)
        : base(accessor, message, messageKey) {
        ArgumentNullException.ThrowIfNull(existsAsync);

        _existsAsync = existsAsync;
        _options = options ?? new ExternalCheckOptions();
        _originalValueSelector = originalValueSelector;
        _cacheKey = $"unique-async:{_cacheIdentities.GetValue(existsAsync, static _ => new CacheIdentity()).Id}";
    }

    /// <inheritdoc />
    protected override async ValueTask ValidateValueAsync(
        TValue value,
        ValidationContext<T> context,
        ValidationErrorCollector errors,
        CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();

        if(ShouldSkip(value, context)) {
            return;
        }

        var exists = await ExistsAsync(value, context, cancellationToken).ConfigureAwait(false);

        if(exists) {
            AddError(errors, context);
        }
    }

    private bool ShouldSkip(TValue value, ValidationContext<T> context) {
        if(value is null) {
            return _options.IgnoreNull;
        }

        if(value is string text && _options.IgnoreEmptyString && text.Length is 0) {
            return true;
        }

        return _originalValueSelector is not null &&
               EqualityComparer<TValue>.Default.Equals(value, _originalValueSelector(context.Instance));
    }

    private async ValueTask<bool> ExistsAsync(
        TValue value,
        ValidationContext<T> context,
        CancellationToken cancellationToken) {
        if(!_options.CacheResults || value is null || context.RootData is not { } rootData) {
            return await _existsAsync(value, cancellationToken).ConfigureAwait(false);
        }

        var cache = rootData.GetOrAdd<Dictionary<object, bool>>(
            _cacheKey,
            static () => [with(EqualityComparer<object>.Default)]);

        if(cache.TryGetValue(value, out var cached)) {
            return cached;
        }

        var exists = await _existsAsync(value, cancellationToken).ConfigureAwait(false);
        cache[value] = exists;
        return exists;
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        new Dictionary<string, object?> {
            { "IgnoreNull", _options.IgnoreNull },
            { "IgnoreEmptyString", _options.IgnoreEmptyString },
            { "CacheResults", _options.CacheResults },
            { "SkipWhenUnchanged", _originalValueSelector is not null }
        };

    private sealed class CacheIdentity {
        public int Id { get; } = Interlocked.Increment(ref _nextCacheId);
    }
}
