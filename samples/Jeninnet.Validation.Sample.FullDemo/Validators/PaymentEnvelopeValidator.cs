//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Validators;

/// <summary>Dispatches a wrapped payment to its concrete validator.</summary>
internal sealed class PaymentEnvelopeValidator : Validator<PaymentEnvelope>
{
    protected override void Configure(ValidatorRuleBuilder<PaymentEnvelope> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static envelope => envelope.Payment, nameof(PaymentEnvelope.Payment))
            .SetInheritanceValidator(static map => map
                .Add<CardPayment>(new CardPaymentValidator())
                .Add<BankPayment>(new BankPaymentValidator()));
    }
}
