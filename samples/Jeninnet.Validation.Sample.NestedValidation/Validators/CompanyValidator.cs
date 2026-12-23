//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Validators;

/// <summary>Validates a company and each department inside it (four nesting levels).</summary>
internal sealed class CompanyValidator : Validator<Company> {
    protected override void Configure(ValidatorRuleBuilder<Company> builder) {
        builder.RuleFor(static company => company.Name, nameof(Company.Name)).NotEmpty();
        builder.RuleFor(static company => company.Departments, nameof(Company.Departments)).ForEach(new DepartmentValidator());
    }
}
