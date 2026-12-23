//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Demonstrates three levels of <c>ChildRules</c> and multiple <c>ForEach</c> validators.</summary>
internal sealed class OrderValidator : Validator<Order> {
    protected override void Configure(ValidatorRuleBuilder<Order> builder) {
        builder.RuleFor(static order => order.Number, nameof(Order.Number)).NotEmpty();
        builder.RuleFor(static order => order.Customer, nameof(Order.Customer)).ChildRules(customer => {
            customer.RuleFor(static value => value.Name, nameof(Customer.Name)).NotEmpty();
            customer.RuleFor(static value => value.Address, nameof(Customer.Address)).ChildRules(address => {
                address.RuleFor(static value => value.Street, nameof(Address.Street)).NotEmpty();
                address.RuleFor(static value => value.City, nameof(Address.City)).NotEmpty();
            });
        });
        builder.RuleFor(static order => order.Lines, nameof(Order.Lines))
            .ForEach(new OrderLineItemValidator())
            .ForEach(new OrderLineQuantityValidator())
            .ForEach(new OrderLinePriceValidator());
    }
}
