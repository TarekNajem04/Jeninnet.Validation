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
    internal const string CONDITION_MEMBER = "ClientConditionMember";
    internal const string CONDITION_OPERATOR = "ClientConditionOperator";
    internal const string CONDITION_VALUE_JSON = "ClientConditionValueJson";
    internal const string CONDITION_VALUE_TYPE = "ClientConditionValueType";
    internal const string CONDITION_NEGATED = "ClientConditionNegated";
    internal const string CONDITION_CUSTOM_STATE = "ClientConditionCustomState";
    internal const string CONDITION_PAYLOAD_MEMBER = "member";
    internal const string CONDITION_PAYLOAD_OPERATOR = "operator";
    internal const string CONDITION_PAYLOAD_VALUE = "value";
    internal const string CONDITION_PAYLOAD_VALUE_TYPE = "valueType";
    internal const string CONDITION_PAYLOAD_NEGATED = "negated";
    internal const string CONDITION_PAYLOAD_CUSTOM_STATE = "customState";
    internal const string DEPENDS_ON_INDEX = "ClientDependsOn";

    /// <summary>
    /// Prefix used by generated validators to carry a declarative condition through the existing
    /// <c>customState</c> channel. The runtime descriptor builder translates it into the keys above.
    /// </summary>
    internal const string CONDITION_MARKER_PREFIX = "\u001fJeninnet.ClientCondition.v1:";

    internal static bool IsInternal(string name) =>
        name is DEPENDS_ON_INDEX ||
        name.StartsWith("ClientCondition", StringComparison.Ordinal);
}
