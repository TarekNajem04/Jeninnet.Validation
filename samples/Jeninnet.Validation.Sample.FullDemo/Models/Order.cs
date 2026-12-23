//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Models;

/// <summary>The aggregate order model used throughout the demo.</summary>
/// <param name="OrderNumber">The order number.</param>
/// <param name="Customer">The customer.</param>
/// <param name="Lines">The order lines.</param>
/// <param name="Discount">The discount percentage.</param>
internal sealed record Order(
    string OrderNumber,
    Customer Customer,
    List<OrderLine> Lines,
    decimal Discount);
