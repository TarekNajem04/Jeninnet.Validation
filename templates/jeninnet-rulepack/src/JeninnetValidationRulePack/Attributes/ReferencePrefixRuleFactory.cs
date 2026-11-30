//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace JeninnetValidationRulePack.Attributes;

/// <summary>
/// Creates the rule for <see cref="ReferencePrefixAttribute"/> without runtime discovery.
/// </summary>
public sealed class ReferencePrefixRuleFactory : IValidationAttributeRuleFactory {
    /// <inheritdoc />
    public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context) {
        ArgumentNullException.ThrowIfNull(context);

        var prefix = context.GetArgument<string>("prefix")
                     ?? throw new InvalidOperationException("The reference prefix is required.");

        return new UserDefinedRuleDefinition(
            messageKey: RulePackMessageKeys.REFERENCE_PREFIX,
            isValid: value => value is string text && text.StartsWith(prefix, StringComparison.Ordinal),
            errorMessage: ReferencePrefixRule.CreateMessage(prefix));
    }
}
