//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;
/// <summary>
/// Specifies that the member must be a #RGB, #RRGGBB, or #RRGGBBAA hexadecimal color.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class HexColorAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets a value indicating whether the 8-digit #RRGGBBAA form is accepted. Defaults to true.
    /// </summary>
    public bool AllowAlpha { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the 3-digit #RGB form is accepted. Defaults to true.
    /// </summary>
    public bool AllowShort { get; set; } = true;

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
