//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Models;

/// <summary>
/// Model validated by a fluent validator (sync + async rules).
/// </summary>
public sealed class Shipment {
    /// <summary>Gets or sets the shipment code.</summary>
    public string? Code { get; set; }
}
