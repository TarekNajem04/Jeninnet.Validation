//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.MediatR.Validators;

public sealed class CreateOrderCommandValidator : Validator<CreateOrderCommand> {
    protected override void Configure(ValidatorRuleBuilder<CreateOrderCommand> builder) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.RuleFor(static x => x.Request, nameof(CreateOrderCommand.Request))
               .SetValidator(new CreateOrderValidator());
    }
}
