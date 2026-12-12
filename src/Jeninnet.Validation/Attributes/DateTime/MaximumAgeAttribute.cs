//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that a date member must represent a person who is at most the configured age.
/// </summary>
/// <remarks>
/// <para>
/// The rule supports <see cref="DateOnly"/>, <see cref="DateTime"/>, and
/// <see cref="DateTimeOffset"/>, including nullable variants. The reference date is the current UTC
/// date from <see cref="TimeProvider"/> resolved through the validation context's service provider,
/// falling back to <see cref="TimeProvider.System"/>.
/// </para>
/// <para>
/// Age is measured in completed calendar years. A February 29 birthday is observed on March 1 in
/// non-leap years. A birth date after the reference date is invalid. A <see langword="null"/> value
/// passes; use <c>[NotNull]</c> when presence is also required.
/// </para>
/// </remarks>
/// <param name="years">The maximum age in years; must be non-negative.</param>
/// <param name="message">Optional custom validation message.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class MaximumAgeAttribute(int years, string? message = null) : ValidationAttribute(message) {
    /// <summary>
    /// Gets the maximum age in completed years.
    /// </summary>
    public int Years { get; } = years;

    /// <summary>
    /// Gets or sets a value indicating whether a birthday that falls on the reference date counts as
    /// reaching the age. The default is <see langword="true"/>; when <see langword="false"/>, the
    /// age is evaluated against the previous day, so the upper bound is reached one day later.
    /// </summary>
    public bool IncludeToday { get; set; } = true;
}
