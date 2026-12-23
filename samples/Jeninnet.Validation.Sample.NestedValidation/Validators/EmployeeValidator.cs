//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Validates an employee and reuses the address validator.</summary>
internal sealed class EmployeeValidator : Validator<Employee> {
    protected override void Configure(ValidatorRuleBuilder<Employee> builder) {
        builder.RuleFor(static employee => employee.Name, nameof(Employee.Name)).NotEmpty();
        builder.RuleFor(static employee => employee.Address, nameof(Employee.Address)).SetValidator(new AddressValidator());
    }
}
