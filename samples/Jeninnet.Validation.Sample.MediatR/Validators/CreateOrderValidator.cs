//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.MediatR.Validators;

public sealed class CreateOrderValidator : Validator<CreateOrderRequest> {
    protected override void Configure(ValidatorRuleBuilder<CreateOrderRequest> builder) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.RuleFor(static x => x.CustomerName, nameof(CreateOrderRequest.CustomerName))
               .NotEmpty().Length(1, 200);

        builder.RuleFor(static x => x.Email, nameof(CreateOrderRequest.Email))
               .NotEmpty().EmailAddress();

        builder.RuleFor(static x => x.Lines, nameof(CreateOrderRequest.Lines))
               .NotEmpty()
               .ForEach(new OrderLineNameValidator())
               .ForEach(new OrderLineQuantityValidator())
               .ForEach(new OrderLinePriceValidator());
    }
}
