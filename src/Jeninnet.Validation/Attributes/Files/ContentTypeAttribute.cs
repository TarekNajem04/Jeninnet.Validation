//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;

/// <summary>
/// Specifies that a file-like member's declared content type must be one of the allowed media
/// types. <c>type/*</c> wildcards are supported.
/// </summary>
/// <remarks>
/// The rule checks the declared type only; it never proves the payload. It is intended for
/// <c>IFormFile</c> members because BCL inputs do not carry a declared content type. Use
/// <see cref="FileSignatureAttribute"/> for payload inspection.
/// </remarks>
/// <param name="contentTypes">The allowed media types.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class ContentTypeAttribute(params string[] contentTypes) : ValidationAttribute {
    /// <summary>
    /// Gets the allowed media types as configured.
    /// </summary>
    public IReadOnlyList<string> ContentTypes { get; } = contentTypes;

    /// <summary>
    /// Gets or sets a value indicating whether a missing declared type passes. Defaults to
    /// <see langword="false"/>.
    /// </summary>
    public bool AllowMissing { get; set; }

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
