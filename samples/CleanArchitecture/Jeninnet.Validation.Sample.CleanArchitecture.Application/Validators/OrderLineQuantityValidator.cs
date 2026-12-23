//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.CleanArchitecture.Application.Validators;

internal sealed class OrderLineQuantityValidator : Validator<OrderLineDto> {
    protected override void Configure(ValidatorRuleBuilder<OrderLineDto> builder) =>
        builder.RuleFor(static l => l.Quantity, "Quantity").InclusiveBetween(1, 999);
}
