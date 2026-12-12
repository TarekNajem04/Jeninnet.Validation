//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Formats;

internal static class BusinessFormatMessages {
    public static string For(BusinessFormatKind kind) =>
        kind switch {
            BusinessFormatKind.Slug => ValidationMessageKeys.SLUG,
            BusinessFormatKind.Hostname => ValidationMessageKeys.HOSTNAME,
            BusinessFormatKind.Json => ValidationMessageKeys.JSON,
            BusinessFormatKind.Xml => ValidationMessageKeys.XML,
            BusinessFormatKind.SemVer => ValidationMessageKeys.SEM_VER,
            BusinessFormatKind.CountryCode => ValidationMessageKeys.COUNTRY_CODE,
            BusinessFormatKind.LanguageCode => ValidationMessageKeys.LANGUAGE_CODE,
            BusinessFormatKind.CurrencyCode => ValidationMessageKeys.CURRENCY_CODE,
            BusinessFormatKind.Ean13 => ValidationMessageKeys.EAN13,
            BusinessFormatKind.UpcA => ValidationMessageKeys.UPC_A,
            _ => ValidationMessageKeys.HEX_COLOR
        };
}
