//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Models;

/// <summary>
/// Model with a <c>[Flags]</c> enum validated by the generated validator.
/// </summary>
[Validate]
public sealed class FlagsOrder {
    /// <summary>Gets or sets the access flags.</summary>
    [Enum]
    public OrderAccess Access { get; set; }
}
