//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that a file-like member's byte length must be within an inclusive range.
/// </summary>
/// <remarks>
/// Supported members are <c>byte[]</c>, <see cref="Stream"/>, <see cref="FileInfo"/>, and
/// <c>IFormFile</c>. Null passes; a missing length fails closed. Content is never read.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class FileSizeAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets the inclusive minimum byte length. Defaults to <c>0</c>.
    /// </summary>
    public long Min { get; set; }

    /// <summary>
    /// Gets or sets the inclusive maximum byte length. Defaults to <see cref="long.MaxValue"/>.
    /// </summary>
    public long Max { get; set; } = long.MaxValue;

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
