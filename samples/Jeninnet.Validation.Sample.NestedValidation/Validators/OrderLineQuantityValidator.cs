//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Checks the quantity of an order line.</summary>
internal sealed class OrderLineQuantityValidator : Validator<OrderLine> {
    protected override void Configure(ValidatorRuleBuilder<OrderLine> builder) =>
        builder.RuleFor(static line => line.Quantity, nameof(OrderLine.Quantity)).GreaterThan(0);
}
