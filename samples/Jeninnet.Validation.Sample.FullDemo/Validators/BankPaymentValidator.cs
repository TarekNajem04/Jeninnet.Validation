//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Validators;

/// <summary>Validates a bank payment.</summary>
internal sealed class BankPaymentValidator : Validator<BankPayment>
{
    protected override void Configure(ValidatorRuleBuilder<BankPayment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static payment => payment.Iban, nameof(BankPayment.Iban))
            .NotEmpty()
            .Length(15, 34)
            .WithCode("BANK_IBAN");
    }
}
