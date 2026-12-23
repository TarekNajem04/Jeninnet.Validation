//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Analyzers.Sample.Console.Domain.DataTransferObjects;

[Validate]
public sealed class Order {
    [NotEmpty] public Guid Id { get; init; }
    [NotEmpty] public string OrderNumber { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public DateTime? DeliveryDate { get; init; }

    [NotNull, Nested]
    public Customer? Customer { get; init; }

    [ForEach][NotEmpty] public List<OrderLine> Lines { get; init; } = [];

    /// <summary>Example: only validate TotalAmount in "Billing" rule set.</summary>
    [RuleSet("Billing")]
    [GreaterThanOrEqual(0)] public decimal TotalAmount { get; init; }
}
