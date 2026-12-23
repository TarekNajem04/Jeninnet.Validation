//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Models;

/// <summary>A customer with an optional nested address.</summary>
/// <param name="Name">The customer name.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="Address">The optional postal address.</param>
internal sealed record Customer(string Name, string Email, Address? Address);
