//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Attributes;
/// <summary>
/// Specifies that the member must be an ISO 3166-1 alpha-2 or alpha-3 country code.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class CountryCodeAttribute : ValidationAttribute {
    /// <summary>
    /// Gets or sets a value indicating whether ISO 3166-1 alpha-3 codes are accepted. Defaults to true.
    /// </summary>
    public bool AllowAlpha3 { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether RegionInfo is used as an additional check.
    /// </summary>
    public bool RegionInfoCheck { get; set; }

    /// <summary>
    /// Gets or sets the optional custom validation message.
    /// </summary>
    public new string? Message { get; set; }
}
