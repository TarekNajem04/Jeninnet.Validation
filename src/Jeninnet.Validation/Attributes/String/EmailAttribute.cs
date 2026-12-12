//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that the string member must be a valid email address.
/// </summary>
/// <param name="message">Optional custom validation message.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class EmailAttribute(string? message = null) : ValidationAttribute(message) {
    /// <summary>
    /// Gets or sets the email grammar. The default is <see cref="EmailMode.Simple"/>.
    /// </summary>
    public EmailMode Mode { get; set; } = EmailMode.Simple;
}
