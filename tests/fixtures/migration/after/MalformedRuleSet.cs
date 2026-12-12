//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
using FluentValidation;

public class Customer {
    public string? Name { get; set; }
}

public class CustomerValidator : AbstractValidator<Customer> {
    public CustomerValidator() {
        // TODO(Jeninnet): This rule pattern cannot be converted safely; rewrite it manually and remove this marker.
        RuleSet("Admin", () => RuleFor(x => x.Name).NotEmpty());
    }
}
