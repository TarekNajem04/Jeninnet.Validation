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

public interface INamePolicy {
    bool IsAllowed(string? name);
}

public class CustomerValidator : AbstractValidator<Customer> {
    private readonly INamePolicy _policy;

    public CustomerValidator(INamePolicy policy) {
        _policy = policy;
        RuleFor(x => x.Name).Must(name => _policy.IsAllowed(name)).WithErrorCode("NAME");
    }
}
