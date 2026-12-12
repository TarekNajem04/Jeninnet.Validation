//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that a string member must be a valid URL.
/// </summary>
/// <param name="message">Optional custom validation message.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class UrlAttribute(string? message = null) : ValidationAttribute(message) {
    /// <summary>
    /// Gets or sets the URL policy. The default is <see cref="UrlPolicy.Absolute"/>.
    /// </summary>
    public UrlPolicy Policy { get; set; } = UrlPolicy.Absolute;
}
