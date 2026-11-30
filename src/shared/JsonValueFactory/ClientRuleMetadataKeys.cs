//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Serialization;

/// <summary>
/// Names of descriptor parameters used only to carry client-rule condition and dependency facts.
/// These keys are consumed by the client-rules writer and hidden from schema/advisory output.
/// </summary>
internal static class ClientRuleMetadataKeys {
    internal const string ConditionMember = "ClientConditionMember";
    internal const string ConditionOperator = "ClientConditionOperator";
    internal const string ConditionValueJson = "ClientConditionValueJson";
    internal const string ConditionValueType = "ClientConditionValueType";
    internal const string ConditionNegated = "ClientConditionNegated";
    internal const string ConditionCustomState = "ClientConditionCustomState";
    internal const string ConditionPayloadMember = "member";
    internal const string ConditionPayloadOperator = "operator";
    internal const string ConditionPayloadValue = "value";
    internal const string ConditionPayloadValueType = "valueType";
    internal const string ConditionPayloadNegated = "negated";
    internal const string ConditionPayloadCustomState = "customState";
    internal const string DependsOnIndex = "ClientDependsOn";

    /// <summary>
    /// Prefix used by generated validators to carry a declarative condition through the existing
    /// <c>customState</c> channel. The runtime descriptor builder translates it into the keys above.
    /// </summary>
    internal const string ConditionMarkerPrefix = "\u001fJeninnet.ClientCondition.v1:";

    internal static bool IsInternal(string name) =>
        name is DependsOnIndex ||
        name.StartsWith("ClientCondition", StringComparison.Ordinal);
}
