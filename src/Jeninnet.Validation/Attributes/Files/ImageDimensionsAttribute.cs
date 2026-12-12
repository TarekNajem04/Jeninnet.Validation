//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that an image member's header dimensions must be within inclusive bounds. PNG, GIF,
/// JPEG, and WebP are supported.
/// </summary>
/// <remarks>
/// Supported members are <c>byte[]</c>, <see cref="Stream"/>, <see cref="FileInfo"/>, and
/// <c>IFormFile</c>. The rule reads a bounded header; a non-image or truncated header fails.
/// A null value passes.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class ImageDimensionsAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets the inclusive minimum width. Defaults to <c>1</c>.
    /// </summary>
    public int MinWidth { get; set; } = 1;

    /// <summary>
    /// Gets or sets the inclusive maximum width. Defaults to <see cref="int.MaxValue"/>.
    /// </summary>
    public int MaxWidth { get; set; } = int.MaxValue;

    /// <summary>
    /// Gets or sets the inclusive minimum height. Defaults to <c>1</c>.
    /// </summary>
    public int MinHeight { get; set; } = 1;

    /// <summary>
    /// Gets or sets the inclusive maximum height. Defaults to <see cref="int.MaxValue"/>.
    /// </summary>
    public int MaxHeight { get; set; } = int.MaxValue;

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
