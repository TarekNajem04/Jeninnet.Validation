//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Abstractions;

/// <summary>
/// Creates a rule definition for a user-defined validation attribute. Implementations are invoked
/// directly from generated validator constructors, so no reflection is involved.
/// </summary>
public interface IValidationAttributeRuleFactory {
    /// <summary>
    /// Creates the rule definition for one attribute application.
    /// </summary>
    /// <param name="context">The compile-time property and attribute-argument context.</param>
    /// <returns>The rule definition consumed by the generated validator.</returns>
    UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context);
}
