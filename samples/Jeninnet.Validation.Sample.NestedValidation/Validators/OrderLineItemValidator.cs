//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Checks the product name of an order line.</summary>
internal sealed class OrderLineItemValidator : Validator<OrderLine> {
    protected override void Configure(ValidatorRuleBuilder<OrderLine> builder) =>
        builder.RuleFor(static line => line.ProductName, nameof(OrderLine.ProductName)).NotEmpty();
}
