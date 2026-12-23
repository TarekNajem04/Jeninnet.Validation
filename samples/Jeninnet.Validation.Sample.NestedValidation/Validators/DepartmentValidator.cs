//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Validates a department and each employee inside it.</summary>
internal sealed class DepartmentValidator : Validator<Department> {
    protected override void Configure(ValidatorRuleBuilder<Department> builder) {
        builder.RuleFor(static department => department.Name, nameof(Department.Name)).NotEmpty();
        builder.RuleFor(static department => department.Employees, nameof(Department.Employees)).ForEach(new EmployeeValidator());
    }
}
