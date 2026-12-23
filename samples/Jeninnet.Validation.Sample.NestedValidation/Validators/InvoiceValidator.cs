//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Demonstrates a required collection validated element by element.</summary>
internal sealed class InvoiceValidator : Validator<Invoice> {
    protected override void Configure(ValidatorRuleBuilder<Invoice> builder) {
        builder.RuleFor(static invoice => invoice.Number, nameof(Invoice.Number)).NotEmpty();
        builder.RuleFor(static invoice => invoice.Currency, nameof(Invoice.Currency)).NotEmpty().Length(3, 3);
        builder.RuleFor(static invoice => invoice.Lines, nameof(Invoice.Lines))
            .NotEmpty()
            .ForEach(new InvoiceLineValidator());
    }
}
