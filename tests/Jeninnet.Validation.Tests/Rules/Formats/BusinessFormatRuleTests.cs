//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Rules.Formats;

/// <summary>
/// Covers the business-format specifications, checksums, parsers, options, and culture invariance.
/// </summary>
[TestClass]
public sealed class BusinessFormatRuleTests {
    [TestMethod]
    public void Slug_AcceptsLowercaseWordsAndRejectsMalformedValues() {
        ValidationAssert.IsValid(Run(BusinessFormatKind.Slug, "my-slug-2"));
        ValidationAssert.HasError(Run(BusinessFormatKind.Slug, "My-Slug"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Slug, "-a"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Slug, "a--b"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Slug, "a b"), nameof(FormatModel.Value));
    }

    [TestMethod]
    public void Hostname_EnforcesRfc1123LabelsAndLength() {
        ValidationAssert.IsValid(Run(BusinessFormatKind.Hostname, "example.com"));
        ValidationAssert.IsValid(Run(BusinessFormatKind.Hostname, "a-b.example"));
        ValidationAssert.HasError(Run(BusinessFormatKind.Hostname, "-bad.example"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Hostname, "a..b"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Hostname, new string('a', 64) + ".com"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Hostname, "a_b.example"), nameof(FormatModel.Value));
    }

    [TestMethod]
    public void JsonAndXml_ParseAndRejectTrailingContent() {
        ValidationAssert.IsValid(Run(BusinessFormatKind.Json, """{"a":1}"""));
        ValidationAssert.HasError(Run(BusinessFormatKind.Json, """{"a":1} trailing"""), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Json, "{", new BusinessFormatOptions { MaxBytes = 1 }), nameof(FormatModel.Value));

        ValidationAssert.IsValid(Run(BusinessFormatKind.Xml, "<root />"));
        ValidationAssert.HasError(Run(BusinessFormatKind.Xml, "<root /> trailing"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Xml, """<!DOCTYPE root [<!ENTITY x "y">]><root />"""), nameof(FormatModel.Value));
    }

    [TestMethod]
    public void SemVer_EnforcesSemVer2AndTheVPrefixOption() {
        ValidationAssert.IsValid(Run(BusinessFormatKind.SemVer, "1.2.3"));
        ValidationAssert.IsValid(Run(BusinessFormatKind.SemVer, "v1.2.3-alpha.1+build.5"));
        ValidationAssert.HasError(Run(BusinessFormatKind.SemVer, "1.2"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.SemVer, "01.2.3"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.SemVer, "1.2.3-01"), nameof(FormatModel.Value));
        ValidationAssert.HasError(
            Run(BusinessFormatKind.SemVer, "v1.2.3", new BusinessFormatOptions { AllowVPrefix = false }),
            nameof(FormatModel.Value));
    }

    [TestMethod]
    public void CountryLanguageAndCurrency_UseTheEmbeddedTables() {
        ValidationAssert.IsValid(Run(BusinessFormatKind.CountryCode, "US"));
        ValidationAssert.IsValid(Run(BusinessFormatKind.CountryCode, "usa"));
        ValidationAssert.HasError(Run(BusinessFormatKind.CountryCode, "ZZ"), nameof(FormatModel.Value));
        ValidationAssert.HasError(
            Run(BusinessFormatKind.CountryCode, "USA", new BusinessFormatOptions { AllowAlpha3 = false }),
            nameof(FormatModel.Value));

        ValidationAssert.IsValid(Run(BusinessFormatKind.LanguageCode, "en"));
        ValidationAssert.IsValid(Run(BusinessFormatKind.LanguageCode, "eng"));
        ValidationAssert.HasError(Run(BusinessFormatKind.LanguageCode, "zz"), nameof(FormatModel.Value));
        ValidationAssert.HasError(
            Run(BusinessFormatKind.LanguageCode, "eng", new BusinessFormatOptions { AllowThreeLetter = false }),
            nameof(FormatModel.Value));

        ValidationAssert.IsValid(Run(BusinessFormatKind.CurrencyCode, "USD"));
        ValidationAssert.IsValid(Run(BusinessFormatKind.CurrencyCode, "eur"));
        ValidationAssert.HasError(Run(BusinessFormatKind.CurrencyCode, "ZZZ"), nameof(FormatModel.Value));
    }

    [TestMethod]
    public void Ean13AndUpcA_CheckTheDigits() {
        ValidationAssert.IsValid(Run(BusinessFormatKind.Ean13, "4006381333931"));
        ValidationAssert.HasError(Run(BusinessFormatKind.Ean13, "4006381333932"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.Ean13, "400638133393"), nameof(FormatModel.Value));

        ValidationAssert.IsValid(Run(BusinessFormatKind.UpcA, "036000291452"));
        ValidationAssert.HasError(Run(BusinessFormatKind.UpcA, "036000291453"), nameof(FormatModel.Value));
        ValidationAssert.HasError(Run(BusinessFormatKind.UpcA, "03600029145A"), nameof(FormatModel.Value));
    }

    [TestMethod]
    public void HexColor_RespectsTheAlphaAndShortOptions() {
        ValidationAssert.IsValid(Run(BusinessFormatKind.HexColor, "#fff"));
        ValidationAssert.IsValid(Run(BusinessFormatKind.HexColor, "#FFFFFF"));
        ValidationAssert.IsValid(Run(BusinessFormatKind.HexColor, "#ffffff80"));
        ValidationAssert.HasError(Run(BusinessFormatKind.HexColor, "#ffff"), nameof(FormatModel.Value));
        ValidationAssert.HasError(
            Run(BusinessFormatKind.HexColor, "#ffffff80", new BusinessFormatOptions { AllowAlpha = false }),
            nameof(FormatModel.Value));
        ValidationAssert.HasError(
            Run(BusinessFormatKind.HexColor, "#fff", new BusinessFormatOptions { AllowShort = false }),
            nameof(FormatModel.Value));
    }

    [TestMethod]
    public void NullPassesEveryFormat() {
        foreach(var kind in Enum.GetValues<BusinessFormatKind>()) {
            ValidationAssert.IsValid(Run(kind, null));
        }
    }

    [TestMethod]
    public void FormatRules_AreCultureInvariant() {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try {
            foreach(var cultureName in new[] { "en-US", "ar-SY", "tr-TR" }) {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

                ValidationAssert.IsValid(Run(BusinessFormatKind.Slug, "my-slug-2"));
                ValidationAssert.IsValid(Run(BusinessFormatKind.SemVer, "1.2.3"));
                ValidationAssert.IsValid(Run(BusinessFormatKind.CountryCode, "US"));
                ValidationAssert.IsValid(Run(BusinessFormatKind.CurrencyCode, "USD"));
                ValidationAssert.HasError(Run(BusinessFormatKind.Ean13, "4006381333932"), nameof(FormatModel.Value));
            }
        }
        finally {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [TestMethod]
    public void Metadata_ExposesTheFormatKindAndOptions() {
        var rule = Rule(BusinessFormatKind.CountryCode, new BusinessFormatOptions {
            AllowAlpha3 = false,
            RegionInfoCheck = true
        });

        var parameters = ((IRuleMetadataProvider)rule).GetMetadataParameters();

        MSTestAssertions.That(() => rule.Kind.Should().Be("CountryCode"));
        MSTestAssertions.That(() => parameters["Kind"].Should().Be("CountryCode"));
        MSTestAssertions.That(() => parameters["AllowAlpha3"].Should().Be(false));
        MSTestAssertions.That(() => parameters["RegionInfoCheck"].Should().Be(true));
    }

    [TestMethod]
    public void InvalidJsonSizeLimit_Throws() {
        Action act = () => _ = Rule(BusinessFormatKind.Json, new BusinessFormatOptions { MaxBytes = 0 });

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentOutOfRangeException>());
    }

    private static ValidationResult Run(
        BusinessFormatKind kind,
        string? value,
        BusinessFormatOptions? options = null) =>
        RuleRunner.Run(Rule(kind, options), new FormatModel { Value = value });

    private static BusinessFormatRule<FormatModel> Rule(
        BusinessFormatKind kind,
        BusinessFormatOptions? options = null) =>
        new(
            ValidatorFactory.Accessor<FormatModel, string?>(
                static model => model.Value, nameof(FormatModel.Value)),
            kind,
            options,
            message: null);

    internal sealed class FormatModel {
        public string? Value { get; set; }
    }
}
