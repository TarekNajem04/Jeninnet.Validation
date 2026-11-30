//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#pragma warning disable IDE1006 // Naming Styles
namespace Jeninnet.Validation.Constants;

/// <summary>
/// Fully qualified names of the user-defined attribute contract types.
/// </summary>
internal static class ContractNames {
    public const string RULE_FACTORY_INTERFACE = $"{NamespaceNames.Abstractions}.IValidationAttributeRuleFactory";
    public const string RULE_CONTEXT = $"{NamespaceNames.Abstractions}.ValidationAttributeRuleContext";
    public const string RULE_ARGUMENT = $"{NamespaceNames.Abstractions}.ValidationAttributeArgument";
    public const string RULE_DEFINITION = $"{NamespaceNames.Abstractions}.UserDefinedRuleDefinition";
}
