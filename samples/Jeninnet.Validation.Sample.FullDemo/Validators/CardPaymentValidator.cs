//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Validators;

/// <summary>Validates a card payment.</summary>
internal sealed class CardPaymentValidator : Validator<CardPayment>
{
    protected override void Configure(ValidatorRuleBuilder<CardPayment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static payment => payment.Last4, nameof(CardPayment.Last4))
            .NotEmpty()
            .Length(4, 4)
            .WithCode("CARD_LAST4");
    }
}
