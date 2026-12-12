//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
using FluentValidation;

public class Customer {
    public string? Name { get; set; }
    public string? Code { get; set; }
}

public class CustomerValidator : AbstractValidator<Customer> {
    public CustomerValidator() {
        // TODO(Jeninnet): 'Custom' has no direct Jeninnet equivalent; rewrite it with the (value, context, errors) collector and remove this marker.
        RuleFor(x => x.Name).Custom((value, context) => { });
        // TODO(Jeninnet): 'Transform' has no Jeninnet equivalent; rewrite the projection explicitly and remove this marker.
        RuleFor(x => x.Code).Transform(value => value?.Trim()).NotEmpty();
    }
}
