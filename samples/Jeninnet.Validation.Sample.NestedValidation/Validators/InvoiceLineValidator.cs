//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Validates one invoice line.</summary>
internal sealed class InvoiceLineValidator : Validator<InvoiceLine> {
    protected override void Configure(ValidatorRuleBuilder<InvoiceLine> builder) {
        builder.RuleFor(static line => line.ProductName, nameof(InvoiceLine.ProductName)).NotEmpty();
        builder.RuleFor(static line => line.Quantity, nameof(InvoiceLine.Quantity)).InclusiveBetween(1, 9999);
        builder.RuleFor(static line => line.UnitPrice, nameof(InvoiceLine.UnitPrice)).GreaterThan(0m);
    }
}
