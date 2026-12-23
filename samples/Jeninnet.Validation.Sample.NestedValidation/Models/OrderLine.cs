//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>One line of an <see cref="Order"/>.</summary>
/// <param name="ProductName">The product name.</param>
/// <param name="Quantity">The ordered quantity.</param>
/// <param name="UnitPrice">The price per unit.</param>
internal sealed record OrderLine(string ProductName, int Quantity, decimal UnitPrice);
