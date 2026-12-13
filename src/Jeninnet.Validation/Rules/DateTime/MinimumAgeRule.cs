//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Ensures that a date member represents a person who is at least a configured number of completed
/// calendar years old.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TValue">The date member type; nullable variants are supported.</typeparam>
/// <param name="accessor">The property accessor to extract the date value.</param>
/// <param name="years">The minimum age in completed years; must be non-negative.</param>
/// <param name="asOf">An optional fixed reference date; when null, the current UTC date is used.</param>
/// <param name="includeToday">Whether a birthday on the reference date counts as reaching the age.</param>
/// <param name="message">The custom error message, if any.</param>
/// <param name="messageKey">The key for the validation message.</param>
/// <remarks>
/// The reference date is a fixed <c>asOf</c> date when supplied, otherwise the current UTC date from
/// <see cref="TimeProvider"/> resolved through the validation context. A February 29 birthday is
/// observed on March 1 in non-leap years. A future birth date is invalid; a <see langword="null"/>
/// value passes.
/// </remarks>
public sealed class MinimumAgeRule<T, TValue>(
    IPropertyAccessor<T, TValue> accessor,
    int years,
    DateOnly? asOf,
    bool includeToday,
    string? message,
    string? messageKey = ValidationMessageKeys.MINIMUM_AGE)
    : AgeRuleBase<T, TValue>(accessor, years, asOf, includeToday, message, messageKey) {
    /// <inheritdoc />
    protected override bool IsSatisfied(int age) => age >= Years;
}
