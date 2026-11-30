using FluentValidation;

public class Customer {
    public string? Name { get; set; }
}

public class CustomerValidator : Validator<Customer> {
    protected override void Configure(ValidatorRuleBuilder<Customer> builder)
    {
        builder.RuleSet("Admin", rules => {
            rules.RuleFor(x => x.Name, nameof(Customer.Name)).NotEmpty();
        });
    }
}
