//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace JeninnetValidationRulePack.Models;

/// <summary>
/// Sample model whose validator is emitted at compile time.
/// </summary>
[Validate("JeninnetValidationRulePack.Validators")]
public sealed class ReferenceRequest {
    /// <summary>
    /// Gets or initializes the reference value.
    /// </summary>
    [ReferencePrefix(ReferencePrefixRule.Prefix)]
    public string? Reference { get; init; }
}
