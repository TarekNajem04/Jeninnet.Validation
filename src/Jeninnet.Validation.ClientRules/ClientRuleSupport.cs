//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.ClientRules;

/// <summary>
/// Declares which descriptor rules the browser-side runtime can evaluate. Everything else is
/// explicitly marked <c>serverOnly</c> in the exported payload.
/// </summary>
internal static partial class ClientRuleSupport {
    internal static bool IsServerOnly(IValidationRuleDescriptor rule, bool hasDeclarativeCondition = false) =>
        !_supportedRules.Contains(rule.Kind) ||
        (rule.HasCondition && !hasDeclarativeCondition) ||
        (IsPropertyComparison(rule.Kind) && !HasComparisonMember(rule)) ||
        IsNonDefaultFormatPolicy(rule) ||
        IsTimeDependent(rule);

    /// <summary>
    /// Age rules are client-capable only with a fixed reference date. Dynamic "today" rules and the
    /// other relative-date rules stay server-authoritative.
    /// </summary>
    /// <param name="rule">The rule descriptor.</param>
    internal static bool IsTimeDependent(IValidationRuleDescriptor rule) =>
        rule.Kind switch {
            "FutureDate" or "PastDate" => true,
            "MinimumAge" or "MaximumAge" => !HasFixedAsOf(rule),
            _ => false
        };

    private static bool HasFixedAsOf(IValidationRuleDescriptor rule) =>
        rule.Parameters.TryGetValue("AsOf", out var value) &&
        value is string text &&
        DateOnly.TryParseExact(
            text,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out _);

    private static bool IsNonDefaultFormatPolicy(IValidationRuleDescriptor rule) =>
        rule.Kind switch {
            "Email" => HasNonDefaultPolicy(rule, "Mode", "Simple"),
            "Phone" => HasNonDefaultPolicy(rule, "Policy", "Loose"),
            "Url" => HasNonDefaultPolicy(rule, "Policy", "Absolute"),
            _ => false
        };

    private static bool HasNonDefaultPolicy(IValidationRuleDescriptor rule, string key, string defaultValue) =>
        rule.Parameters.TryGetValue(key, out var value) &&
        value?.ToString() is { } policy &&
        !string.Equals(policy, defaultValue, StringComparison.Ordinal);

    private static bool IsPropertyComparison(string kind) =>
        kind is "PropertyEqual" or "PropertyNotEqual" or "PropertyGreaterThan" or
            "PropertyGreaterThanOrEqual" or "PropertyLessThan" or "PropertyLessThanOrEqual";

    private static bool HasComparisonMember(IValidationRuleDescriptor rule) =>
        rule.Parameters.TryGetValue("Other", out var value) &&
        value is string member &&
        member.Length > 0 &&
        !member.Contains('.') &&
        !member.Contains('[');
}
