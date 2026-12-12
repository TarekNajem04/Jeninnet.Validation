//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that a string member must be a valid phone number.
/// </summary>
/// <param name="message">Optional custom validation message.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class PhoneAttribute(string? message = null) : ValidationAttribute(message) {
    /// <summary>
    /// Gets or sets the phone-number policy. The default is <see cref="PhonePolicy.Loose"/>.
    /// </summary>
    public PhonePolicy Policy { get; set; } = PhonePolicy.Loose;
}
