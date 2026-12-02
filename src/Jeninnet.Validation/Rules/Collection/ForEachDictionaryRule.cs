//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Applies a child validator to each value of a dictionary, using the dictionary key as the
/// element indexer in error paths (for example, <c>Items["key"].Name</c>).
/// </summary>
/// <typeparam name="T">The parent type.</typeparam>
/// <typeparam name="TKey">The dictionary key type.</typeparam>
/// <typeparam name="TValue">The dictionary value type.</typeparam>
/// <param name="accessor">The dictionary accessor.</param>
/// <param name="syncValidator">The synchronous validator for the values.</param>
/// <param name="asyncValidator">The asynchronous validator for the values.</param>
internal sealed class ForEachDictionaryRule<T, TKey, TValue>(
    IPropertyAccessor<T, IEnumerable<KeyValuePair<TKey, TValue>>?> accessor,
    ISyncValidator<TValue>? syncValidator,
    IAsyncValidator<TValue>? asyncValidator
) : ISyncValidationRule<T>, IAsyncValidationRule<T>, IValidationMemberRule, IRuleOptionsTarget {
    private readonly RuleOptionOverrides _options = new();
    private Func<TValue, bool>? _filter;
    private Func<TValue, CancellationToken, ValueTask<bool>>? _asyncFilter;

    /// <summary>
    /// Initializes a new instance for a mutable dictionary accessor.
    /// </summary>
    /// <param name="dictionaryAccessor">The mutable dictionary accessor.</param>
    /// <param name="syncValueValidator">The synchronous validator for the values.</param>
    /// <param name="asyncValueValidator">The asynchronous validator for the values.</param>
    internal ForEachDictionaryRule(
        IPropertyAccessor<T, IDictionary<TKey, TValue>?> dictionaryAccessor,
        ISyncValidator<TValue>? syncValueValidator,
        IAsyncValidator<TValue>? asyncValueValidator)
        : this(Adapt(dictionaryAccessor), syncValueValidator, asyncValueValidator) { }

    /// <summary>
    /// Initializes a new instance for a read-only dictionary accessor.
    /// </summary>
    /// <param name="dictionaryAccessor">The read-only dictionary accessor.</param>
    /// <param name="syncValueValidator">The synchronous validator for the values.</param>
    /// <param name="asyncValueValidator">The asynchronous validator for the values.</param>
    internal ForEachDictionaryRule(
        IPropertyAccessor<T, IReadOnlyDictionary<TKey, TValue>?> dictionaryAccessor,
        ISyncValidator<TValue>? syncValueValidator,
        IAsyncValidator<TValue>? asyncValueValidator)
        : this(Adapt(dictionaryAccessor), syncValueValidator, asyncValueValidator) { }

    string? IValidationMemberRule.MemberName => accessor.MemberName;

    void IRuleOptionsTarget.ApplyOptions(RuleOptionOverrides options) {
        ArgumentNullException.ThrowIfNull(options);
        _options.CopyFrom(options);
    }

    /// <summary>
    /// Adds a synchronous value filter. Only values satisfying the predicate reach the child
    /// validator; original keys are preserved in error paths.
    /// </summary>
    /// <param name="predicate">The value predicate.</param>
    /// <returns>The same rule for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is null.</exception>
    public ForEachDictionaryRule<T, TKey, TValue> Where(Func<TValue, bool> predicate) {
        ArgumentNullException.ThrowIfNull(predicate);
        _filter = predicate;
        return this;
    }

    /// <summary>
    /// Adds an asynchronous value filter. It runs on the asynchronous path only; when a
    /// synchronous filter is also configured, both must pass.
    /// </summary>
    /// <param name="predicate">The asynchronous value predicate.</param>
    /// <returns>The same rule for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is null.</exception>
    public ForEachDictionaryRule<T, TKey, TValue> WhereAsync(Func<TValue, CancellationToken, ValueTask<bool>> predicate) {
        ArgumentNullException.ThrowIfNull(predicate);
        _asyncFilter = predicate;
        return this;
    }

    /// <summary>
    /// Validates each dictionary value using the configured synchronous validator.
    /// A null dictionary is skipped, and null values are skipped.
    /// </summary>
    /// <param name="context">The validation context.</param>
    /// <param name="errors">The error collector.</param>
    public void Validate(in ValidationContext<T> context, ValidationErrorCollector errors) {
        ArgumentNullException.ThrowIfNull(errors);
        var dictionary = accessor.Getter(context.Instance);
        if(dictionary is null || syncValidator is null) {
            return;
        }

        var index = 0;
        foreach(var pair in dictionary) {
            var currentIndex = index++;
            if(pair.Value is null || (_filter is not null && !_filter(pair.Value))) {
                continue;
            }

            var valueContext = CreateValueContext(in context, pair.Value, pair.Key);
            ValidateValue(pair.Value, valueContext, errors, currentIndex, in context);
        }
    }

    /// <summary>
    /// Validates each dictionary value using the configured asynchronous validator.
    /// A null dictionary is skipped, and null values are skipped.
    /// </summary>
    /// <param name="context">The validation context.</param>
    /// <param name="errors">The error collector.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async ValueTask ValidateAsync(ValidationContext<T> context, ValidationErrorCollector errors, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(errors);
        var dictionary = accessor.Getter(context.Instance);
        if(dictionary is null || (syncValidator is null && asyncValidator is null)) {
            return;
        }

        var index = 0;
        foreach(var pair in dictionary) {
            var currentIndex = index++;
            cancellationToken.ThrowIfCancellationRequested();

            if(pair.Value is null || (_filter is not null && !_filter(pair.Value))) {
                continue;
            }

            if(_asyncFilter is not null && !await _asyncFilter(pair.Value, cancellationToken).ConfigureAwait(false)) {
                continue;
            }

            var valueContext = CreateValueContext(in context, pair.Value, pair.Key);
            await ValidateValueAsync(
                pair.Value,
                valueContext,
                errors,
                currentIndex,
                context,
                cancellationToken).ConfigureAwait(false);
        }
    }

    private void ValidateValue(
        TValue value,
        ValidationContext<TValue> valueContext,
        ValidationErrorCollector errors,
        int currentIndex,
        in ValidationContext<T> context) {
        if(syncValidator is IValidationContextValidator<TValue> contextValidator) {
            var contextResult = contextValidator.Validate(value, valueContext);
            AddContextErrors(errors, contextResult, valueContext, currentIndex, in context);
            return;
        }

        if(syncValidator is ISyncValidationRule<TValue> internalRule) {
            var valueErrors = new ValidationErrorCollector();
            internalRule.Validate(valueContext, valueErrors);
            ValidationErrorPath.AddRange(
                errors,
                ValidationResult.FromErrors(valueErrors),
                string.Empty,
                _options.HasAny ? _options : null,
                currentIndex,
                context.Instance,
                context);
            return;
        }

        AddErrors(valueContext, syncValidator!.Validate(value), errors, currentIndex, in context);
    }

    private async ValueTask ValidateValueAsync(
        TValue value,
        ValidationContext<TValue> valueContext,
        ValidationErrorCollector errors,
        int currentIndex,
        ValidationContext<T> context,
        CancellationToken cancellationToken) {
        if(asyncValidator is IValidationContextValidator<TValue> contextAsyncValidator) {
            var contextResult = await contextAsyncValidator.ValidateAsync(value, valueContext, cancellationToken).ConfigureAwait(false);
            AddContextErrors(errors, contextResult, valueContext, currentIndex, in context);
        } else if(asyncValidator is not null) {
            var result = await asyncValidator.ValidateAsync(value, cancellationToken).ConfigureAwait(false);
            AddErrors(valueContext, result, errors, currentIndex, in context);
        } else if(syncValidator is IValidationContextValidator<TValue> contextSyncValidator) {
            var contextResult = ValidationContextInvoker.InvokeSync(contextSyncValidator, value, valueContext);
            AddContextErrors(errors, contextResult, valueContext, currentIndex, in context);
        } else if(syncValidator is not null) {
            AddErrors(valueContext, syncValidator.Validate(value), errors, currentIndex, in context);
        }
    }

    private void AddContextErrors(
        ValidationErrorCollector errors,
        ValidationResult result,
        ValidationContext<TValue> valueContext,
        int currentIndex,
        in ValidationContext<T> context) =>
        ValidationErrorPath.AddRange(
            errors,
            result,
            valueContext.MemberPath,
            _options.HasAny ? _options : null,
            currentIndex,
            context.Instance,
            context);

    private void AddErrors(
        ValidationContext<TValue> valueContext,
        ValidationResult result,
        ValidationErrorCollector errors,
        int collectionIndex,
        in ValidationContext<T> parentContext) {
        if(result.IsValid) {
            return;
        }

        for(var i = 0; i < result.Errors.Count; i++) {
            var error = result.Errors[i];
            var memberName = string.IsNullOrEmpty(error.MemberName)
                ? valueContext.MemberPath
                : $"{valueContext.MemberPath}.{error.MemberName}";

            var parameters = error.MessageParameters is null
                ? []
                : new Dictionary<string, object>(error.MessageParameters);

            if(!parameters.ContainsKey(MessageParameterNames.CollectionIndex)) {
                parameters[MessageParameterNames.CollectionIndex] = collectionIndex;
            }

            var mapped = ValidationErrorPath.WithMemberPath(
                new ValidationError(
                    memberName,
                    error.MessageId,
                    messageKey: error.MessageKey,
                    messageParameters: parameters,
                    message: error.Message,
                    errorCode: error.ErrorCode,
                    severity: error.Severity,
                    customState: error.CustomState) {
                    MessageIsAuthored = error.MessageIsAuthored
                },
                memberName);

            errors.Add(_options.HasAny ? _options.Apply(mapped, parentContext.Instance, parentContext) : mapped);
        }
    }

    private ValidationContext<TValue> CreateValueContext(
        in ValidationContext<T> context,
        TValue value,
        TKey key) =>
        context.ForElement(value, accessor.MemberName, $"\"{FormatKey(key)}\"");

    private static string FormatKey(TKey key) {
        var text = key is IFormattable formattable
            ? formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty
            : key?.ToString() ?? string.Empty;

        return text.IndexOf('\\') < 0 && text.IndexOf('"') < 0
            ? text
            : text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
    }

    private static IPropertyAccessor<T, IEnumerable<KeyValuePair<TKey, TValue>>?> Adapt(
        IPropertyAccessor<T, IDictionary<TKey, TValue>?> dictionaryAccessor) {
        ArgumentNullException.ThrowIfNull(dictionaryAccessor);
        return ValidatorFactory.Accessor<T, IEnumerable<KeyValuePair<TKey, TValue>>?>(
            instance => dictionaryAccessor.Getter(instance),
            dictionaryAccessor.MemberName);
    }

    private static IPropertyAccessor<T, IEnumerable<KeyValuePair<TKey, TValue>>?> Adapt(
        IPropertyAccessor<T, IReadOnlyDictionary<TKey, TValue>?> dictionaryAccessor) {
        ArgumentNullException.ThrowIfNull(dictionaryAccessor);
        return ValidatorFactory.Accessor<T, IEnumerable<KeyValuePair<TKey, TValue>>?>(
            instance => dictionaryAccessor.Getter(instance),
            dictionaryAccessor.MemberName);
    }
}
