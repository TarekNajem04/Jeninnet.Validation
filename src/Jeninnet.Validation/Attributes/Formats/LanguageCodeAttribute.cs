//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;
/// <summary>
/// Specifies that the member must be an ISO 639-1 or ISO 639-2 language code.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class LanguageCodeAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets a value indicating whether ISO 639-2 three-letter codes are accepted. Defaults to true.
    /// </summary>
    public bool AllowThreeLetter { get; set; } = true;

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
