//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Rules.Nested;

/// <summary>
/// Customer model with a nested <see cref="Address"/> used to verify nested-validation
/// error paths.
/// </summary>
internal sealed class Customer {
    public string? Name { get; init; }
    public Address? Address { get; init; }
}
