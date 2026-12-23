//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.MediatR.Validators;

internal sealed class OrderLinePriceValidator : Validator<OrderLineDto> {
    protected override void Configure(ValidatorRuleBuilder<OrderLineDto> builder) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.RuleFor(static l => l.UnitPrice, nameof(OrderLineDto.UnitPrice))
               .GreaterThan(0m);
    }
}
