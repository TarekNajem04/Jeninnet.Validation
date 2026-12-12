//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that a file-like value's payload matches one of the allowed magic-byte signatures.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The file value type.</typeparam>
/// <remarks>
/// The rule reads at most <see cref="Files.FileHeaderReaders.DefaultMaxBytes"/> from the current
/// position. A seekable stream is restored; a read failure or truncated header fails validation.
/// The check detects the payload format and does not trust the file name or declared content type.
/// </remarks>
public sealed class FileSignatureRule<T, TValue> : AsyncValidateRule<T, TValue> {
    private readonly Func<TValue?, int, CancellationToken, ValueTask<ReadOnlyMemory<byte>>> _headerReader;
    private readonly FileFormat[] _allowed;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSignatureRule{T, TValue}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor.</param>
    /// <param name="headerReader">Reads a bounded header from the value.</param>
    /// <param name="formats">The allowed formats.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The key for the validation message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/>, <paramref name="headerReader"/>, or <paramref name="formats"/> is null.</exception>
    /// <exception cref="ArgumentException">No format was supplied.</exception>
    public FileSignatureRule(
        IPropertyAccessor<T, TValue> accessor,
        Func<TValue?, int, CancellationToken, ValueTask<ReadOnlyMemory<byte>>> headerReader,
        IEnumerable<FileFormat> formats,
        string? message,
        string? messageKey = ValidationMessageKeys.FILE_SIGNATURE)
        : base(accessor, message, messageKey) {
        ArgumentNullException.ThrowIfNull(headerReader);
        ArgumentNullException.ThrowIfNull(formats);

        _headerReader = headerReader;
        _allowed = [.. formats.Distinct()];

        if(_allowed.Length is 0) {
            throw new ArgumentException("At least one file format must be provided.", nameof(formats));
        }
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

        if(!Files.FileContentInspector.TryDetect(header.Span, out var format) ||
           Array.IndexOf(_allowed, format) < 0) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IDictionary<string, object>? GetMessageParameters(ValidationContext<T> context) {
        var joined = string.Join(", ", _allowed);

        return new MessageParameterDictionary(ruleParameterCount: 2) {
            { "0", joined },
            { "Formats", joined }
        };
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        new Dictionary<string, object?> {
            { "Formats", string.Join(", ", _allowed) }
        };
}
