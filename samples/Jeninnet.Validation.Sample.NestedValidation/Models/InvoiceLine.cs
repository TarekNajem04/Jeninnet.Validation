//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>One line of an <see cref="Invoice"/>.</summary>
/// <param name="ProductName">The product name.</param>
/// <param name="Quantity">The invoiced quantity.</param>
/// <param name="UnitPrice">The price per unit.</param>
internal sealed record InvoiceLine(string ProductName, int Quantity, decimal UnitPrice);
