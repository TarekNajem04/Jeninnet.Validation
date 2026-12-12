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

public class CustomerValidator : Validator<Customer> {
    private readonly INamePolicy _policy;

    public CustomerValidator(INamePolicy policy) {
        _policy = policy;
    }

    protected override void Configure(ValidatorRuleBuilder<Customer> builder)
    {
        builder.RuleFor(x => x.Name, nameof(Customer.Name)).Must(name => _policy.IsAllowed(name)).WithCode("NAME");
    }
}
