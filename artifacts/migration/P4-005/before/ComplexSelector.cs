using FluentValidation;

public class Customer {
    public string? Name { get; set; }
}

public class CustomerValidator : AbstractValidator<Customer> {
    public CustomerValidator() {
        RuleFor(x => x.Name.Trim()).NotEmpty();
    }
}
