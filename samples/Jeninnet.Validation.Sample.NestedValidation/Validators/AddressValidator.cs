//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Validates an address, including the nested country through <c>ChildRules</c>.</summary>
internal sealed class AddressValidator : Validator<Address> {
    protected override void Configure(ValidatorRuleBuilder<Address> builder) {
        builder.RuleFor(static address => address.Street, nameof(Address.Street)).NotEmpty();
        builder.RuleFor(static address => address.City, nameof(Address.City)).NotEmpty();
        builder.RuleFor(static address => address.Country, nameof(Address.Country)).ChildRules(country =>
            country.RuleFor(static value => value.Code, nameof(Country.Code)).NotEmpty().Length(2, 2));
    }
}
