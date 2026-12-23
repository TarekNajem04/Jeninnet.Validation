//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Validators;

/// <summary>Validates one order line.</summary>
internal sealed class OrderLineValidator : Validator<OrderLine>
{
    protected override void Configure(ValidatorRuleBuilder<OrderLine> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.RuleFor(static l => l.ProductName, nameof(OrderLine.ProductName))
            .NotEmpty().Length(2, 200);
        builder.RuleFor(static l => l.Quantity, nameof(OrderLine.Quantity))
            .GreaterThan(0).WithCode("QTY_POSITIVE");
        builder.RuleFor(static l => l.UnitPrice, nameof(OrderLine.UnitPrice))
            .GreaterThan(0m).WithCode("PRICE_POSITIVE");
    }
}
