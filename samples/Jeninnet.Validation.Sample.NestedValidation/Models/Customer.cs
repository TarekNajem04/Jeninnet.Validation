//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>A customer with a nested <see cref="Address"/>.</summary>
/// <param name="Name">The customer name.</param>
/// <param name="Address">The nested address.</param>
internal sealed record Customer(string Name, Address Address);
