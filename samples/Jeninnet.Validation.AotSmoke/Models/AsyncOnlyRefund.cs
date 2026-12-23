//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Models;

/// <summary>
/// Model validated by an async-only fluent validator (strict-async guard).
/// </summary>
public sealed class AsyncOnlyRefund {
    /// <summary>Gets or sets the refund reason.</summary>
    public string? Reason { get; set; }
}
