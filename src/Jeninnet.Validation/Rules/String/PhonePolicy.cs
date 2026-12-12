//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Selects the phone-number shape used by <c>Phone</c> and <c>[Phone]</c>.
/// </summary>
public enum PhonePolicy {
    /// <summary>
    /// The historical loose shape: an optional <c>+</c> followed by 7–20 digits, spaces, or
    /// hyphens. This is the default.
    /// </summary>
    Loose = 0,

    /// <summary>
    /// An optional leading <c>+</c>, 7–15 digits, and spaces, hyphens, parentheses, or dots as
    /// separators.
    /// </summary>
    International = 1,

    /// <summary>
    /// Strict E.164: a leading <c>+</c> and 8–15 digits, starting with a non-zero digit.
    /// </summary>
    E164 = 2,

    /// <summary>
    /// A North American number: 10 digits, or 11 digits with a leading <c>1</c>, with optional
    /// spaces, hyphens, parentheses, dots, or a leading <c>+1</c>.
    /// </summary>
    NorthAmerican = 3
}
