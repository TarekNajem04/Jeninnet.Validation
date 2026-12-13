//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Formats;

/// <summary>
/// Culture-invariant parsers and checks shared by the business-format rules. All methods are
/// allocation-light, bounded, and independent of the current culture.
/// </summary>
internal static class FormatRuleSupport {
    public const int DefaultJsonBytes = 1024 * 1024;
    public const int DefaultXmlBytes = 1024 * 1024;

    public static bool IsSlug(string value) {
        if(value.Length is 0 || value[0] is '-' || value[^1] is '-') {
            return false;
        }

        var previousHyphen = false;

        foreach(var character in value) {
            if(character is '-') {
                if(previousHyphen) {
                    return false;
                }

                previousHyphen = true;
                continue;
            }

            if(character is not ((>= 'a' and <= 'z') or (>= '0' and <= '9'))) {
                return false;
            }

            previousHyphen = false;
        }

        return true;
    }

    public static bool IsHostname(string value) {
        if(value.Length is 0 or > 253) {
            return false;
        }

        var labelLength = 0;
        var previousDot = true;

        foreach(var character in value) {
            if(character is '.') {
                if(previousDot) {
                    return false;
                }

                previousDot = true;
                labelLength = 0;
                continue;
            }

            if(labelLength >= 63 || !IsHostnameCharacter(character)) {
                return false;
            }

            if(labelLength is 0 && character is '-') {
                return false;
            }

            labelLength++;
            previousDot = false;
        }

        return labelLength > 0 && value[^1] is not '-';
    }

    private static bool IsHostnameCharacter(char character) =>
        character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-';

    public static bool IsSemVer(string value, bool allowVPrefix) {
        var text = value.AsSpan();

        if(allowVPrefix && text.Length > 1 && (text[0] is 'v' or 'V')) {
            text = text[1..];
        }

        var buildIndex = text.IndexOf('+');
        var withoutBuild = buildIndex >= 0 ? text[..buildIndex] : text;
        var prereleaseIndex = withoutBuild.IndexOf('-');
        var core = prereleaseIndex >= 0 ? withoutBuild[..prereleaseIndex] : withoutBuild;

        if(!IsSemVerCore(core)) {
            return false;
        }

        if(prereleaseIndex >= 0 && !IsSemVerPrerelease(withoutBuild[(prereleaseIndex + 1)..])) {
            return false;
        }

        return buildIndex < 0 || IsSemVerBuild(text[(buildIndex + 1)..]);
    }

    public static bool IsEan13(string value) {
        if(value.Length is not 13 || !IsAsciiDigits(value)) {
            return false;
        }

        var sum = 0;
        for(var index = 0; index < 12; index++) {
            var digit = value[index] - '0';
            sum += index % 2 is 0 ? digit : digit * 3;
        }

        var check = (10 - (sum % 10)) % 10;
        return check == value[12] - '0';
    }

    public static bool IsUpcA(string value) {
        if(value.Length is not 12 || !IsAsciiDigits(value)) {
            return false;
        }

        var sum = 0;
        for(var index = 0; index < 11; index++) {
            var digit = value[index] - '0';
            sum += index % 2 is 0 ? digit * 3 : digit;
        }

        var check = (10 - (sum % 10)) % 10;
        return check == value[11] - '0';
    }

    public static bool IsHexColor(string value, bool allowAlpha, bool allowShort) {
        if(value.Length < 4 || value[0] is not '#') {
            return false;
        }

        var length = value.Length - 1;

        if(length is not (3 or 6 or 8) || (length is 8 && !allowAlpha) || (length is 3 && !allowShort)) {
            return false;
        }

        for(var index = 1; index < value.Length; index++) {
            if(!Uri.IsHexDigit(value[index])) {
                return false;
            }
        }

        return true;
    }

    public static bool IsJson(string value, int maxBytes) {
        if(maxBytes <= 0 || Encoding.UTF8.GetByteCount(value) > maxBytes) {
            return false;
        }

        try {
            using var document = JsonDocument.Parse(
                value,
                new JsonDocumentOptions {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow
                });
            return document.RootElement.ValueKind is not JsonValueKind.Undefined;
        }
        catch(JsonException) {
            return false;
        }
    }

    public static bool IsXml(string value, int maxBytes) {
        if(maxBytes <= 0 || Encoding.UTF8.GetByteCount(value) > maxBytes) {
            return false;
        }

        try {
            using var reader = XmlReader.Create(
                new StringReader(value),
                new XmlReaderSettings {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    IgnoreComments = false,
                    IgnoreWhitespace = false
                });

            _ = XDocument.Load(reader);
            return !reader.Read();
        }
        catch(XmlException) {
            return false;
        }
    }

    public static bool IsCountryCode(string value, bool allowAlpha3, bool regionInfoCheck) {
        var upper = value.ToUpperInvariant();
        var valid = FormatData.CountryCodesAlpha2.Contains(upper) ||
                    (allowAlpha3 && FormatData.CountryCodesAlpha3.Contains(upper));

        if(!valid || !regionInfoCheck) {
            return valid;
        }

        try {
            var alpha2 = upper.Length is 2 ? upper : null;

            if(alpha2 is null && FormatData.CountryAlpha3ToAlpha2.TryGetValue(upper, out var mapped)) {
                alpha2 = mapped;
            }

            return alpha2 is not null && RegionInfoExists(alpha2);
        }
        catch(ArgumentException) {
            return false;
        }
    }

    public static bool IsLanguageCode(string value, bool allowThreeLetter) {
        var lower = value.ToLowerInvariant();

        return FormatData.LanguageCodes2.Contains(lower) ||
               (allowThreeLetter && FormatData.LanguageCodes3.Contains(lower));
    }

    public static bool IsCurrencyCode(string value) =>
        FormatData.CurrencyCodes.Contains(value.ToUpperInvariant());

    private static bool IsSemVerCore(ReadOnlySpan<char> core) {
        var firstDot = core.IndexOf('.');

        if(firstDot <= 0) {
            return false;
        }

        var remainder = core[(firstDot + 1)..];
        var secondOffset = remainder.IndexOf('.');

        if(secondOffset < 0) {
            return false;
        }

        var secondDot = firstDot + 1 + secondOffset;

        if(secondDot <= firstDot + 1 || secondDot >= core.Length - 1) {
            return false;
        }

        if(core[(secondDot + 1)..].IndexOf('.') >= 0) {
            return false;
        }

        return IsNumericIdentifier(core[..firstDot]) &&
               IsNumericIdentifier(core[(firstDot + 1)..secondDot]) &&
               IsNumericIdentifier(core[(secondDot + 1)..]);
    }

    private static bool IsSemVerPrerelease(ReadOnlySpan<char> value) =>
        IsDotSeparated(value, rejectLeadingZero: true);

    private static bool IsSemVerBuild(ReadOnlySpan<char> value) =>
        IsDotSeparated(value, rejectLeadingZero: false);

    private static bool IsDotSeparated(ReadOnlySpan<char> value, bool rejectLeadingZero) {
        if(value.Length is 0) {
            return false;
        }

        while(true) {
            var dot = value.IndexOf('.');
            var part = dot >= 0 ? value[..dot] : value;

            if(!IsIdentifierPart(part, rejectLeadingZero)) {
                return false;
            }

            if(dot < 0) {
                return true;
            }

            value = value[(dot + 1)..];
        }
    }

    private static bool IsIdentifierPart(ReadOnlySpan<char> part, bool rejectLeadingZero) {
        if(part.Length is 0) {
            return false;
        }

        var numeric = true;

        foreach(var character in part) {
            if(!IsIdentifierCharacter(character)) {
                return false;
            }

            if(character is < '0' or > '9') {
                numeric = false;
            }
        }

        return !rejectLeadingZero || !numeric || part.Length is 1 || part[0] is not '0';
    }

    private static bool IsIdentifierCharacter(char character) =>
        character is (>= '0' and <= '9') or (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '-';

    private static bool IsNumericIdentifier(ReadOnlySpan<char> value) {
        if(value.Length is 0) {
            return false;
        }

        if(value.Length > 1 && value[0] is '0') {
            return false;
        }

        foreach(var character in value) {
            if(character is < '0' or > '9') {
                return false;
            }
        }

        return true;
    }

    private static bool IsAsciiDigits(ReadOnlySpan<char> value) {
        foreach(var character in value) {
            if(character is < '0' or > '9') {
                return false;
            }
        }

        return true;
    }

    private static bool RegionInfoExists(string alpha2) {
        try {
            _ = new RegionInfo(alpha2);
            return true;
        }
        catch(ArgumentException) {
            return false;
        }
    }
}
