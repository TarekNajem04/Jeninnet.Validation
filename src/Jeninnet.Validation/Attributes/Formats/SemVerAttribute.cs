//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;
/// <summary>
/// Specifies that the member must be a SemVer 2.0.0 version.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class SemVerAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets a value indicating whether a leading v/V is accepted. Defaults to true.
    /// </summary>
    public bool AllowVPrefix { get; set; } = true;

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
