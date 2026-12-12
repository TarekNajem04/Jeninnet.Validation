//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Formats;

/// <summary>
/// The business-format families supported by <see cref="Rules.BusinessFormatRule{T}"/>.
/// </summary>
public enum BusinessFormatKind {
    /// <summary>Lowercase alphanumeric words separated by single hyphens.</summary>
    Slug = 0,

    /// <summary>RFC 1123 hostname.</summary>
    Hostname = 1,

    /// <summary>Parseable JSON within a size limit.</summary>
    Json = 2,

    /// <summary>Parseable XML without DTD processing within a size limit.</summary>
    Xml = 3,

    /// <summary>Semantic Versioning 2.0.0.</summary>
    SemVer = 4,

    /// <summary>ISO 3166-1 alpha-2 or alpha-3 country code.</summary>
    CountryCode = 5,

    /// <summary>ISO 639-1 or ISO 639-2 language code.</summary>
    LanguageCode = 6,

    /// <summary>ISO 4217 currency code.</summary>
    CurrencyCode = 7,

    /// <summary>EAN-13 check digit.</summary>
    Ean13 = 8,

    /// <summary>UPC-A check digit.</summary>
    UpcA = 9,

    /// <summary>Hexadecimal color.</summary>
    HexColor = 10
}
