//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Rules.String;

internal sealed class PolicyRegistration {
    public string? Email { get; init; }
    public string? Website { get; init; }
    public string? Phone { get; init; }
}

[TestClass]
public sealed class FormatPolicyRuleTests {
    [TestMethod]
    [DataRow(EmailMode.Simple, "user@example.com", true)]
    [DataRow(EmailMode.Simple, "user@localhost", false)]
    [DataRow(EmailMode.Html5, "user@example.com", true)]
    [DataRow(EmailMode.Html5, "user@localhost", true)]
    [DataRow(EmailMode.Html5, "user name@example.com", false)]
    [DataRow(EmailMode.Rfc5322, "user@example.com", true)]
    [DataRow(EmailMode.Rfc5322, "Ada <ada@example.com>", false)]
    [DataRow(EmailMode.Rfc5322, "notanemail", false)]
    public void EmailMode_AppliesTheSelectedGrammar(EmailMode mode, string value, bool valid) {
        var result = RuleRunner.Run(
            new EmailRule<PolicyRegistration, string?>(
                ValidatorFactory.Accessor<PolicyRegistration, string?>(
                    static model => model.Email, nameof(PolicyRegistration.Email)),
                null) { Mode = mode },
            new PolicyRegistration { Email = value });

        if(valid) {
            ValidationAssert.IsValid(result, $"'{value}' should pass {mode}.");
        } else {
            ValidationAssert.HasError(result, nameof(PolicyRegistration.Email), $"'{value}' should fail {mode}.");
        }
    }

    [TestMethod]
    public void EmailModes_SkipNullAndEmpty() {
        foreach(var mode in new[] { EmailMode.Simple, EmailMode.Html5, EmailMode.Rfc5322 }) {
            var rule = new EmailRule<PolicyRegistration, string?>(
                ValidatorFactory.Accessor<PolicyRegistration, string?>(
                    static model => model.Email, nameof(PolicyRegistration.Email)),
                null) { Mode = mode };

            ValidationAssert.IsValid(RuleRunner.Run(rule, new PolicyRegistration { Email = null }));
            ValidationAssert.IsValid(RuleRunner.Run(rule, new PolicyRegistration { Email = string.Empty }));
        }
    }

    [TestMethod]
    [DataRow(UrlPolicy.Absolute, "https://example.com", true)]
    [DataRow(UrlPolicy.Absolute, "mailto:user@example.com", true)]
    [DataRow(UrlPolicy.Absolute, "/relative", false)]
    [DataRow(UrlPolicy.HttpOrHttps, "https://example.com", true)]
    [DataRow(UrlPolicy.HttpOrHttps, "HTTP://example.com", true)]
    [DataRow(UrlPolicy.HttpOrHttps, "ftp://example.com", false)]
    [DataRow(UrlPolicy.HttpOrHttps, "http:///path", false)]
    [DataRow(UrlPolicy.RelativeOrAbsolute, "/relative", true)]
    [DataRow(UrlPolicy.RelativeOrAbsolute, "../relative", true)]
    [DataRow(UrlPolicy.RelativeOrAbsolute, "https://example.com", true)]
    [DataRow(UrlPolicy.RelativeOrAbsolute, "not a url", false)]
    public void UrlPolicy_AppliesTheSelectedShape(UrlPolicy policy, string value, bool valid) {
        var result = RuleRunner.Run(
            new UrlRule<PolicyRegistration, string?>(
                ValidatorFactory.Accessor<PolicyRegistration, string?>(
                    static model => model.Website, nameof(PolicyRegistration.Website)),
                null) { Policy = policy },
            new PolicyRegistration { Website = value });

        if(valid) {
            ValidationAssert.IsValid(result, $"'{value}' should pass {policy}.");
        } else {
            ValidationAssert.HasError(result, nameof(PolicyRegistration.Website), $"'{value}' should fail {policy}.");
        }
    }

    [TestMethod]
    [DataRow(PhonePolicy.Loose, "+1 555 123 4567", true)]
    [DataRow(PhonePolicy.Loose, "abc", false)]
    [DataRow(PhonePolicy.International, "+44 20 7946 0958", true)]
    [DataRow(PhonePolicy.International, "(555) 123-4567", true)]
    [DataRow(PhonePolicy.International, "123", false)]
    [DataRow(PhonePolicy.International, "+44 20 7946 0958 ext 12", false)]
    [DataRow(PhonePolicy.E164, "+14155552671", true)]
    [DataRow(PhonePolicy.E164, "14155552671", false)]
    [DataRow(PhonePolicy.E164, "+0123456789", false)]
    [DataRow(PhonePolicy.E164, "+1415555A671", false)]
    [DataRow(PhonePolicy.NorthAmerican, "(555) 123-4567", true)]
    [DataRow(PhonePolicy.NorthAmerican, "+1 555 123 4567", true)]
    [DataRow(PhonePolicy.NorthAmerican, "1-555-123-4567", true)]
    [DataRow(PhonePolicy.NorthAmerican, "+44 20 7946 0958", false)]
    [DataRow(PhonePolicy.NorthAmerican, "555-123-456", false)]
    [DataRow(PhonePolicy.NorthAmerican, "555-123-4567x", false)]
    public void PhonePolicy_AppliesTheSelectedShape(PhonePolicy policy, string value, bool valid) {
        var result = RuleRunner.Run(
            new PhoneRule<PolicyRegistration, string?>(
                ValidatorFactory.Accessor<PolicyRegistration, string?>(
                    static model => model.Phone, nameof(PolicyRegistration.Phone)),
                null) { Policy = policy },
            new PolicyRegistration { Phone = value });

        if(valid) {
            ValidationAssert.IsValid(result, $"'{value}' should pass {policy}.");
        } else {
            ValidationAssert.HasError(result, nameof(PolicyRegistration.Phone), $"'{value}' should fail {policy}.");
        }
    }

    [TestMethod]
    public void PhonePolicies_SkipNullAndWhitespace() {
        foreach(var policy in new[] { PhonePolicy.Loose, PhonePolicy.International, PhonePolicy.E164, PhonePolicy.NorthAmerican }) {
            var rule = new PhoneRule<PolicyRegistration, string?>(
                ValidatorFactory.Accessor<PolicyRegistration, string?>(
                    static model => model.Phone, nameof(PolicyRegistration.Phone)),
                null) { Policy = policy };

            ValidationAssert.IsValid(RuleRunner.Run(rule, new PolicyRegistration { Phone = null }));
            ValidationAssert.IsValid(RuleRunner.Run(rule, new PolicyRegistration { Phone = "   " }));
        }
    }
}
