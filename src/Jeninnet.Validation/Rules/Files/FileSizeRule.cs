//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that a file-like value's byte length is within an inclusive range.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The file value type.</typeparam>
/// <remarks>
/// A null value passes. A missing or unknown length fails closed. The rule never reads the file
/// content; it uses metadata supplied by the adapter.
/// </remarks>
public sealed class FileSizeRule<T, TValue> : SyncValidateRule<T, TValue> {
    private readonly Func<TValue?, long?> _lengthProvider;
    private readonly long _min;
    private readonly long _max;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSizeRule{T, TValue}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor.</param>
    /// <param name="lengthProvider">Resolves the file length, or <see langword="null"/> when unavailable.</param>
    /// <param name="min">The inclusive minimum byte length.</param>
    /// <param name="max">The inclusive maximum byte length.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The key for the validation message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/> or <paramref name="lengthProvider"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The range is negative or reversed.</exception>
    public FileSizeRule(
        IPropertyAccessor<T, TValue> accessor,
        Func<TValue?, long?> lengthProvider,
        long min,
        long max,
        string? message,
        string? messageKey = ValidationMessageKeys.FILE_SIZE)
        : base(accessor, message, messageKey) {
        ArgumentNullException.ThrowIfNull(lengthProvider);

        if(min < 0 || max < min) {
            throw new ArgumentOutOfRangeException(
                nameof(min),
                min,
                "The file-size range must be non-negative and ordered.");
        }

        _lengthProvider = lengthProvider;
        _min = min;
        _max = max;
    }

    /// <inheritdoc />
    protected override void ValidateValue(
        TValue value,
        in ValidationContext<T> context,
        ValidationErrorCollector errors) {
        if(value is null) {
            return;
        }

        long? length;

        try {
            length = _lengthProvider(value);
        }
        catch(Exception exception) when(FileRuleSupport.IsExpectedIoFailure(exception)) {
            AddError(errors, context);
            return;
        }

        if(length is null || length < _min || length > _max) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IDictionary<string, object>? GetMessageParameters(ValidationContext<T> context) {
        var size = -1L;

        try {
            size = _lengthProvider(Accessor.GetValue(context.Instance)) ?? -1L;
        }
        catch(Exception exception) when(FileRuleSupport.IsExpectedIoFailure(exception)) {
            // The rule already reported the read failure; keep message formatting safe.
        }

        return new MessageParameterDictionary(ruleParameterCount: 3) {
            { "0", _min },
            { "1", _max },
            { "Min", _min },
            { "Max", _max },
            { "Size", size }
        };
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        new Dictionary<string, object?> {
            { "Min", _min },
            { "Max", _max }
        };
}
