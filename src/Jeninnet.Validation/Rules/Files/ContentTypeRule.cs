//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that a file-like value's declared content type is allowed. The check is about the
/// declaration only; use <see cref="FileSignatureRule{T, TValue}"/> for payload inspection.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The file value type.</typeparam>
public sealed class ContentTypeRule<T, TValue> : SyncValidateRule<T, TValue> {
    private readonly Func<TValue?, string?> _contentTypeProvider;
    private readonly string[] _allowed;
    private readonly bool _allowMissing;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentTypeRule{T, TValue}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor.</param>
    /// <param name="contentTypeProvider">Resolves the declared content type, or <see langword="null"/>.</param>
    /// <param name="contentTypes">The allowed media types; <c>type/*</c> wildcards are supported.</param>
    /// <param name="allowMissing">Whether a missing declared type passes.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The key for the validation message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/>, <paramref name="contentTypeProvider"/>, or <paramref name="contentTypes"/> is null.</exception>
    /// <exception cref="ArgumentException">No valid media type was supplied.</exception>
    public ContentTypeRule(
        IPropertyAccessor<T, TValue> accessor,
        Func<TValue?, string?> contentTypeProvider,
        IEnumerable<string> contentTypes,
        bool allowMissing,
        string? message,
        string? messageKey = ValidationMessageKeys.CONTENT_TYPE)
        : base(accessor, message, messageKey) {
        ArgumentNullException.ThrowIfNull(contentTypeProvider);
        ArgumentNullException.ThrowIfNull(contentTypes);

        _contentTypeProvider = contentTypeProvider;
        _allowMissing = allowMissing;
        _allowed = Normalize(contentTypes);
    }

    /// <inheritdoc />
    protected override void ValidateValue(
        TValue value,
        in ValidationContext<T> context,
        ValidationErrorCollector errors) {
        if(value is null) {
            return;
        }

        var declared = _contentTypeProvider(value);

        if(string.IsNullOrWhiteSpace(declared)) {
            if(!_allowMissing) {
                AddError(errors, context);
            }

            return;
        }

        var mediaType = declared.AsSpan().Trim();
        var separator = mediaType.IndexOf(';');

        if(separator >= 0) {
            mediaType = mediaType[..separator].Trim();
        }

        foreach(var allowed in _allowed) {
            if(allowed is "*/*") {
                return;
            }

            if(allowed.EndsWith("/*", StringComparison.Ordinal)) {
                if(mediaType.StartsWith(allowed.AsSpan(0, allowed.Length - 1), StringComparison.OrdinalIgnoreCase)) {
                    return;
                }
            } else if(mediaType.Equals(allowed.AsSpan(), StringComparison.OrdinalIgnoreCase)) {
                return;
            }
        }

        AddError(errors, context);
    }

    /// <inheritdoc />
    protected override IDictionary<string, object>? GetMessageParameters(ValidationContext<T> context) {
        var joined = string.Join(", ", _allowed);

        return new MessageParameterDictionary(ruleParameterCount: 2) {
            { "0", joined },
            { "ContentTypes", joined }
        };
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() =>
        new Dictionary<string, object?> {
            { "ContentTypes", string.Join(", ", _allowed) },
            { "AllowMissing", _allowMissing }
        };

    private static string[] Normalize(IEnumerable<string> contentTypes) {
        var normalized = new List<string>();

        foreach(var contentType in contentTypes) {
            if(string.IsNullOrWhiteSpace(contentType)) {
                continue;
            }

            var value = contentType.Trim();

            if(value is "*/*") {
                normalized.Add(value);
                continue;
            }

            if(value.EndsWith("/*", StringComparison.Ordinal)) {
                normalized.Add(value[..^1] + "*");
                continue;
            }

            if(value.Contains('*')) {
                throw new ArgumentException(
                    $"Content type '{contentType}' must be exact or use a 'type/*' wildcard.",
                    nameof(contentTypes));
            }

            normalized.Add(value);
        }

        if(normalized.Count is 0) {
            throw new ArgumentException("At least one content type must be provided.", nameof(contentTypes));
        }

        return [.. normalized];
    }
}
