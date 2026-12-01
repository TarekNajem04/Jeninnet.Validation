//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

using Jeninnet.Validation.Attributes;
using Jeninnet.Validation.Attributes.Common;

namespace Jeninnet.Validation.Sample.AotModels;

/// <summary>
/// Model declared in a referenced assembly to prove that its generated validator reaches the
/// host's central catalog without explicit registration.
/// </summary>
[Validate]
public sealed class ExternalOrder {
    /// <summary>Gets or sets the external reference.</summary>
    [NotNull]
    [NotEmpty]
    public string? ExternalReference { get; set; }
}
