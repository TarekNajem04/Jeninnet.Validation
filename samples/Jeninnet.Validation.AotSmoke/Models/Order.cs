//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Models;

/// <summary>
/// Attribute-driven model exercised by the NativeAOT smoke harness.
/// </summary>
[Validate]
public sealed class Order {
    /// <summary>Gets or sets the order reference (rule-set scoped).</summary>
    [NotNull]
    [NotEmpty]
    [RuleSet("strict")]
    public string? Reference { get; set; }

    /// <summary>Gets or sets the contact email.</summary>
    [NotEmpty]
    [NotNull]
    [Email]
    public string? Email { get; set; }

    /// <summary>Gets or sets the quantity.</summary>
    [InclusiveBetween(1, 100)]
    public int Quantity { get; set; }
}
