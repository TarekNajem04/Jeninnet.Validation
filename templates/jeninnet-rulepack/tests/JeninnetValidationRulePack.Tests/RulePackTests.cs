//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace JeninnetValidationRulePack.Tests;

/// <summary>
/// Verifies the generated rule pack contract without relying on runtime discovery.
/// </summary>
[TestClass]
public sealed class RulePackTests {
    [TestMethod]
    public void GeneratedValidatorReportsNamespacedMessageKey() {
        var result = new ReferenceRequestValidator().Validate(new ReferenceRequest { Reference = "ABC-123" });

        Assert.IsFalse(result.IsValid);
        Assert.AreEqual(1, result.Errors.Count);
        Assert.AreEqual(nameof(ReferenceRequest.Reference), result.Errors[0].MemberName);
        Assert.AreEqual(RulePackMessageKeys.REFERENCE_PREFIX, result.Errors[0].MessageKey);
    }

    [TestMethod]
    public void GeneratedValidatorAcceptsMatchingReference() {
        var result = new ReferenceRequestValidator().Validate(new ReferenceRequest { Reference = "JIN-42" });

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void FluentValidatorMatchesGeneratedValidator() {
        var model = new ReferenceRequest { Reference = "ABC-123" };
        var generated = new ReferenceRequestValidator().Validate(model);
        var fluent = new ReferenceRequestFluentValidator().Validate(model);

        Assert.AreEqual(fluent.IsValid, generated.IsValid);
        Assert.AreEqual(fluent.Errors.Count, generated.Errors.Count);
        Assert.AreEqual(fluent.Errors[0].MemberName, generated.Errors[0].MemberName);
        Assert.AreEqual(fluent.Errors[0].MessageKey, generated.Errors[0].MessageKey);
        Assert.AreEqual(fluent.Errors[0].Message, generated.Errors[0].Message);
        Assert.AreEqual(fluent.Errors[0].Severity, generated.Errors[0].Severity);
    }

    [TestMethod]
    public void EveryCultureResourceContainsEveryPackKey() {
        var assembly = typeof(RulePackMessageKeys).Assembly;

        foreach(var culture in new[] { "en", "ar" }) {
            var resourceName = $"JeninnetValidationRulePack.Resources.{culture}.json";
            using var stream = assembly.GetManifestResourceStream(resourceName);
            Assert.IsNotNull(stream, $"Missing embedded resource '{resourceName}'.");

            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();
            StringAssert.Contains(json, RulePackMessageKeys.REFERENCE_PREFIX);
        }
    }
}
