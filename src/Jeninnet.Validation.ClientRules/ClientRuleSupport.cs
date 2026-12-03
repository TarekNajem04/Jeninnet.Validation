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
        (IsPropertyComparison(rule.Kind) && !HasComparisonMember(rule));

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
