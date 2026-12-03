//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Abstractions;

/// <summary>
/// Marks a user-defined validation attribute with the compile-time factory that creates its rule.
/// The source generator reads this marker from attribute metadata; no runtime attribute scanning is
/// performed.
/// </summary>
/// <param name="factoryType">A publicly accessible class implementing
/// <see cref="IValidationAttributeRuleFactory"/>.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class ValidationAttributeRuleFactoryAttribute(Type factoryType) : Attribute {
    /// <summary>
    /// Gets the declared rule-factory type.
    /// </summary>
    public Type FactoryType { get; } = factoryType ?? throw new ArgumentNullException(nameof(factoryType));
}
