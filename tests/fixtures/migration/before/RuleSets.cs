using FluentValidation;

public class Customer {
    public string? Name { get; set; }
}

public class CustomerValidator : AbstractValidator<Customer> {
    public CustomerValidator() {
        RuleSet("Admin", () => {
            RuleFor(x => x.Name).NotEmpty();
        });
    }
}
