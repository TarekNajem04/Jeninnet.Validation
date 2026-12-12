//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;
/// <summary>
/// Specifies that the member must be parseable XML within a size limit; DTDs are prohibited.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class XmlFormatAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets the maximum accepted string length in bytes. Defaults to 1 MiB.
    /// </summary>
    public int MaxBytes { get; set; } = 1024 * 1024;

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
