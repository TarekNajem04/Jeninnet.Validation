//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Checks the unit price of an order line.</summary>
internal sealed class OrderLinePriceValidator : Validator<OrderLine> {
    protected override void Configure(ValidatorRuleBuilder<OrderLine> builder) =>
        builder.RuleFor(static line => line.UnitPrice, nameof(OrderLine.UnitPrice)).GreaterThan(0m);
}
