//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Analyzers.Sample.Console.Domain.DataTransferObjects;

[Validate]
public sealed class OrderLine {
    [NotEmpty] public Guid Id { get; init; }
    [NotNull]
    [Nested]
    public Product? Product { get; init; }
    [GreaterThan(0)] public int Quantity { get; init; }
    [GreaterThanOrEqual(0), ScalePrecision(18, 2)] public decimal UnitPrice { get; init; }
    [InclusiveBetween(0, 100)] public decimal DiscountPercentage { get; init; }
}
