//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Metadata;

using System.Text.Json;

using Jeninnet.Validation.Serialization;

/// <summary>
/// Translates the private marker emitted by generated validators into internal client-condition
/// descriptor parameters. The marker is an implementation detail and is never part of the public
/// API or the exported payload.
/// </summary>
internal static class ClientConditionMarker {
    internal static bool TryParse(
        object? customState,
        out IReadOnlyDictionary<string, object?> parameters,
        out object? originalCustomState) {
        parameters = ValidationRuleDescriptor.EmptyParameters;
        originalCustomState = null;

        if(customState is not string marker ||
           !marker.StartsWith(ClientRuleMetadataKeys.ConditionMarkerPrefix, StringComparison.Ordinal)) {
            return false;
        }

        var json = marker[ClientRuleMetadataKeys.ConditionMarkerPrefix.Length..];

        try {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if(root.ValueKind is not JsonValueKind.Object ||
               !TryGetRequiredString(root, ClientRuleMetadataKeys.ConditionPayloadMember, out var member) ||
               !TryGetRequiredString(root, ClientRuleMetadataKeys.ConditionPayloadOperator, out var @operator) ||
               !root.TryGetProperty(ClientRuleMetadataKeys.ConditionPayloadValue, out var valueElement) ||
               !TryGetRequiredString(root, ClientRuleMetadataKeys.ConditionPayloadValueType, out var valueType)) {
                return false;
            }

            if(@operator is not ("Equal" or "NotEqual" or "GreaterThan" or "GreaterThanOrEqual" or
                                 "LessThan" or "LessThanOrEqual") ||
               valueType is not ("string" or "number" or "boolean" or "null") ||
               !IsExpectedValueKind(valueElement.ValueKind, valueType)) {
                return false;
            }

            var valueJson = valueElement.GetRawText();

            var negated = root.TryGetProperty(ClientRuleMetadataKeys.ConditionPayloadNegated, out var negateElement) &&
                          negateElement.ValueKind is JsonValueKind.True;

            if(root.TryGetProperty(ClientRuleMetadataKeys.ConditionPayloadCustomState, out var stateElement) &&
               stateElement.ValueKind is JsonValueKind.String) {
                originalCustomState = stateElement.GetString();
            }

            parameters = new Dictionary<string, object?>(StringComparer.Ordinal) {
                [ClientRuleMetadataKeys.ConditionMember] = member,
                [ClientRuleMetadataKeys.ConditionOperator] = @operator,
                [ClientRuleMetadataKeys.ConditionValueJson] = valueJson,
                [ClientRuleMetadataKeys.ConditionValueType] = valueType,
                [ClientRuleMetadataKeys.ConditionNegated] = negated
            };

            return true;
        }
        catch(JsonException) {
            return false;
        }
    }

    private static bool TryGetRequiredString(JsonElement root, string name, out string value) {
        value = string.Empty;

        if(!root.TryGetProperty(name, out var element) || element.ValueKind is not JsonValueKind.String) {
            return false;
        }

        value = element.GetString() ?? string.Empty;
        return value.Length > 0;
    }

    private static bool IsExpectedValueKind(JsonValueKind kind, string valueType) =>
        valueType switch {
            "string" => kind is JsonValueKind.String,
            "number" => kind is JsonValueKind.Number,
            "boolean" => kind is JsonValueKind.True or JsonValueKind.False,
            "null" => kind is JsonValueKind.Null,
            _ => false
        };
}
