//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Demonstrates <c>SetValidator</c> with a reusable address validator.</summary>
internal sealed class CustomerValidator : Validator<Customer> {
    protected override void Configure(ValidatorRuleBuilder<Customer> builder) {
        builder.RuleFor(static customer => customer.Name, nameof(Customer.Name)).NotEmpty();
        builder.RuleFor(static customer => customer.Address, nameof(Customer.Address)).SetValidator(new AddressValidator());
    }
}
