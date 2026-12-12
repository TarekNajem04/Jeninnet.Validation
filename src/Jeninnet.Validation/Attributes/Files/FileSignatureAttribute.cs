//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that a file-like member's payload must match one of the allowed magic-byte
/// signatures.
/// </summary>
/// <remarks>
/// Supported members are <c>byte[]</c>, <see cref="Stream"/>, <see cref="FileInfo"/>, and
/// <c>IFormFile</c>. The rule reads a bounded header and rejects renamed files. A null value
/// passes; a truncated or unreadable header fails.
/// </remarks>
/// <param name="formats">The allowed file formats.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class FileSignatureAttribute(params Files.FileFormat[] formats) : ValidationAttribute {
    /// <summary>
    /// Gets the allowed formats as configured.
    /// </summary>
    public IReadOnlyList<Files.FileFormat> Formats { get; } = formats;

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
