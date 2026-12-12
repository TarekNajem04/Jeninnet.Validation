//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Rules;

/// <summary>
/// Validates a string against one of the documented business formats. The <see cref="Kind"/>
/// determines the stable descriptor name, so all families share one AOT-safe execution path.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
public sealed class BusinessFormatRule<T> : SyncValidateRule<T, string?>, IRuleMetadataKindProvider {
    private readonly BusinessFormatKind _kind;
    private readonly BusinessFormatOptions _options;

    /// <inheritdoc />
    public string Kind { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessFormatRule{T}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor.</param>
    /// <param name="kind">The business-format family.</param>
    /// <param name="options">The family options; defaults are used when null.</param>
    /// <param name="message">The custom error message, if any.</param>
    /// <param name="messageKey">The message key; defaults to the family key.</param>
    /// <exception cref="ArgumentNullException"><paramref name="accessor"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The kind or a size option is invalid.</exception>
    public BusinessFormatRule(
        IPropertyAccessor<T, string?> accessor,
        BusinessFormatKind kind,
        BusinessFormatOptions? options,
        string? message,
        string? messageKey = null)
        : base(accessor, message, messageKey ?? BusinessFormatMessages.For(kind)) {
        if((int)kind is < 0 or > (int)BusinessFormatKind.HexColor) {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown business format kind.");
        }

        _kind = kind;
        _options = options ?? new BusinessFormatOptions();
        Kind = kind.ToString();

        if(kind is BusinessFormatKind.Json or BusinessFormatKind.Xml && _options.MaxBytes <= 0) {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                _options.MaxBytes,
                "The JSON/XML size limit must be positive.");
        }
    }

    /// <inheritdoc />
    protected override void ValidateValue(
        string? value,
        in ValidationContext<T> context,
        ValidationErrorCollector errors) {
        if(value is null) {
            return;
        }

        var valid = _kind switch {
            BusinessFormatKind.Slug => FormatRuleSupport.IsSlug(value),
            BusinessFormatKind.Hostname => FormatRuleSupport.IsHostname(value),
            BusinessFormatKind.Json => FormatRuleSupport.IsJson(value, _options.MaxBytes),
            BusinessFormatKind.Xml => FormatRuleSupport.IsXml(value, _options.MaxBytes),
            BusinessFormatKind.SemVer => FormatRuleSupport.IsSemVer(value, _options.AllowVPrefix),
            BusinessFormatKind.CountryCode => FormatRuleSupport.IsCountryCode(
                value,
                _options.AllowAlpha3,
                _options.RegionInfoCheck),
            BusinessFormatKind.LanguageCode => FormatRuleSupport.IsLanguageCode(
                value,
                _options.AllowThreeLetter),
            BusinessFormatKind.CurrencyCode => FormatRuleSupport.IsCurrencyCode(value),
            BusinessFormatKind.Ean13 => FormatRuleSupport.IsEan13(value),
            BusinessFormatKind.UpcA => FormatRuleSupport.IsUpcA(value),
            _ => FormatRuleSupport.IsHexColor(value, _options.AllowAlpha, _options.AllowShort)
        };

        if(!valid) {
            AddError(errors, context);
        }
    }

    /// <inheritdoc />
    protected override IDictionary<string, object>? GetMessageParameters(ValidationContext<T> context) =>
        new MessageParameterDictionary(ruleParameterCount: 6) {
            { "Kind", Kind },
            { "MaxBytes", _options.MaxBytes },
            { "AllowAlpha3", _options.AllowAlpha3 },
            { "AllowThreeLetter", _options.AllowThreeLetter },
            { "AllowVPrefix", _options.AllowVPrefix },
            { "AllowAlpha", _options.AllowAlpha },
            { "AllowShort", _options.AllowShort }
        };

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object?> GetMetadataParameters() {
        var parameters = new Dictionary<string, object?> {
            { "Kind", Kind }
        };

        switch(_kind) {
            case BusinessFormatKind.Json:
            case BusinessFormatKind.Xml:
                parameters["MaxBytes"] = _options.MaxBytes;
                break;
            case BusinessFormatKind.CountryCode:
                parameters["AllowAlpha3"] = _options.AllowAlpha3;
                parameters["RegionInfoCheck"] = _options.RegionInfoCheck;
                break;
            case BusinessFormatKind.LanguageCode:
                parameters["AllowThreeLetter"] = _options.AllowThreeLetter;
                break;
            case BusinessFormatKind.SemVer:
                parameters["AllowVPrefix"] = _options.AllowVPrefix;
                break;
            case BusinessFormatKind.HexColor:
                parameters["AllowAlpha"] = _options.AllowAlpha;
                parameters["AllowShort"] = _options.AllowShort;
                break;
        }

        return parameters;
    }
}
