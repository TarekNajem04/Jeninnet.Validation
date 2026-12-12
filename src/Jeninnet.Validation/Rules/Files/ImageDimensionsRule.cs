//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that an image's decoded header dimensions are within inclusive bounds. PNG, GIF, JPEG,
/// and WebP headers are supported; other formats fail validation.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The file value type.</typeparam>
public sealed class ImageDimensionsRule<T, TValue> : AsyncValidateRule<T, TValue> {
    private readonly Func<TValue?, int, CancellationToken, ValueTask<ReadOnlyMemory<byte>>> _headerReader;
    private readonly int _minWidth;
    private readonly int _maxWidth;
    private readonly int _minHeight;
    private readonly int _maxHeight;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageDimensionsRule{T, TValue}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor.</param>
    /// <param name="headerReader">Reads a bounded header from the value.</param>
    /// <param name="minWidth">The inclusive minimum width.</param>
    /// <param name="maxWidth">The inclusive maximum width.</param>
    /// <param name="minHeight">The inclusive minimum height.</param>
    /// <param name="maxHeight">The inclusive maximum height.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The key for the validation message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/> or <paramref name="headerReader"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A bound is not positive or is reversed.</exception>
    public ImageDimensionsRule(
        IPropertyAccessor<T, TValue> accessor,
        Func<TValue?, int, CancellationToken, ValueTask<ReadOnlyMemory<byte>>> headerReader,
        int minWidth,
        int maxWidth,
        int minHeight,
        int maxHeight,
        string? message,
        string? messageKey = ValidationMessageKeys.IMAGE_DIMENSIONS)
        : base(accessor, message, messageKey) {
        ArgumentNullException.ThrowIfNull(headerReader);

        if(minWidth <= 0 || maxWidth < minWidth) {
            throw new ArgumentOutOfRangeException(
                nameof(minWidth),
                minWidth,
                "The image width range must be positive and ordered.");
        }

        if(minHeight <= 0 || maxHeight < minHeight) {
            throw new ArgumentOutOfRangeException(
                nameof(minHeight),
                minHeight,
                "The image height range must be positive and ordered.");
        }

        _headerReader = headerReader;
        _minWidth = minWidth;
        _maxWidth = maxWidth;
        _minHeight = minHeight;
        _maxHeight = maxHeight;
    }

    /// <inheritdoc />
    protected override async ValueTask ValidateValueAsync(
        TValue value,
        ValidationContext<T> context,
        ValidationErrorCollector errors,
        CancellationToken cancellationToken) {
        if(value is null) {
            return;
        }

        ReadOnlyMemory<byte> header;

        try {
            header = await _headerReader(
                value,
                Files.FileHeaderReaders.DefaultMaxBytes,
                cancellationToken).ConfigureAwait(false);
        }
        catch(OperationCanceledException) {
            throw;
        }
        catch(Exception exception) when(FileRuleSupport.IsExpectedIoFailure(exception)) {
            AddError(errors, context);
            return;
        }

        if(!Files.FileContentInspector.TryGetImageDimensions(header.Span, out var width, out var height) ||
           width < _minWidth ||
           width > _maxWidth ||
           height < _minHeight ||
           height > _maxHeight) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IDictionary<string, object>? GetMessageParameters(ValidationContext<T> context) =>
        new MessageParameterDictionary(ruleParameterCount: 6) {
            { "0", _minWidth },
            { "1", _maxWidth },
            { "2", _minHeight },
            { "3", _maxHeight },
            { "MinWidth", _minWidth },
            { "MaxWidth", _maxWidth },
            { "MinHeight", _minHeight },
            { "MaxHeight", _maxHeight }
        };

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        new Dictionary<string, object?> {
            { "MinWidth", _minWidth },
            { "MaxWidth", _maxWidth },
            { "MinHeight", _minHeight },
            { "MaxHeight", _maxHeight }
        };
}
