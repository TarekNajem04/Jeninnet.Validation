//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace JeninnetValidationRulePack.Attributes;

/// <summary>
/// Sample user-defined attribute backed by a compile-time rule factory.
/// </summary>
/// <param name="prefix">The required reference prefix.</param>
/// <param name="message">An optional authored message.</param>
[ValidationAttributeRuleFactory(typeof(ReferencePrefixRuleFactory))]
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class ReferencePrefixAttribute(string prefix, string? message = null) : ValidationAttribute(message) {
    /// <summary>
    /// Gets the required reference prefix.
    /// </summary>
    public string Prefix { get; } = prefix;
}
