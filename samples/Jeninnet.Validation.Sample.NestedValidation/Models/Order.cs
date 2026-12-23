//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>An order with a nested customer and a collection of lines.</summary>
/// <param name="Number">The order number.</param>
/// <param name="Customer">The nested customer.</param>
/// <param name="Lines">The order lines.</param>
internal sealed record Order(string Number, Customer Customer, List<OrderLine> Lines);
