using FluentValidation;

public class Customer {
    public string? Name { get; set; }
    public string? Code { get; set; }
}

public class CustomerValidator : AbstractValidator<Customer> {
    public CustomerValidator() {
        RuleFor(x => x.Name).Custom((value, context) => { });
        RuleFor(x => x.Code).Transform(value => value?.Trim()).NotEmpty();
    }
}
