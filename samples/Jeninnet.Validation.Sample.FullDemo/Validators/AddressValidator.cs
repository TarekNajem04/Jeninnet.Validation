//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Validators;

/// <summary>Validates a postal address.</summary>
internal sealed class AddressValidator : Validator<Address>
{
    protected override void Configure(ValidatorRuleBuilder<Address> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.RuleFor(static a => a.Street, nameof(Address.Street)).NotEmpty().Length(3, 100);
        builder.RuleFor(static a => a.City, nameof(Address.City)).NotEmpty().Length(2, 50);
        builder.RuleFor(static a => a.Country, nameof(Address.Country)).NotEmpty().Length(2, 60);
    }
}
