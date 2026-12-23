//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Validators;

/// <summary>
/// The demo's main validator: rule sets, nested validators, include blocks, severity and state
/// overrides, and a reusable rule template.
/// </summary>
internal sealed class OrderValidator : Validator<Order>
{
    private static readonly RuleTemplate<string?> s_orderNumberTemplate = new(
        "OrderNumberNotPlaceholder",
        static value => !string.Equals(value, "TBD", StringComparison.OrdinalIgnoreCase),
        "Order number must be a real value, not a placeholder.",
        errorCode: "ORD_PLACEHOLDER");

    protected override void Configure(ValidatorRuleBuilder<Order> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleSet("Default", rules =>
        {
            rules.RuleFor(static o => o.OrderNumber, nameof(Order.OrderNumber))
                .NotEmpty().WithCode("ORD_REQUIRED")
                    .WithSeverity(ValidationErrorSeverity.Error)
                .Length(5, 20).WithCode("ORD_LENGTH")
                    .WithSeverity(ValidationErrorSeverity.Error)
                .Rule(s_orderNumberTemplate);

            rules.Include(extra =>
            {
                extra.RuleFor(static o => o.OrderNumber, nameof(Order.OrderNumber))
                    .Matches("^ORD-").WithCode("ORD_PREFIX")
                    .WithState(new { ExpectedPrefix = "ORD-" });
            });

            rules.RuleFor(static o => o.Customer, nameof(Order.Customer))
                .ChildRules(customer =>
                {
                    customer.RuleFor(static c => c.Name, nameof(Customer.Name)).NotEmpty()
                        .WithCode("CUST_NAME").WithSeverity(ValidationErrorSeverity.Error);
                    customer.RuleFor(static c => c.Email, nameof(Customer.Email)).NotEmpty().EmailAddress()
                        .WithCode("CUST_EMAIL");

                    customer.RuleFor(static c => c.Address, nameof(Customer.Address))
                        .SetValidator(new AddressValidator());
                });

            rules.RuleFor(static o => o.Lines, nameof(Order.Lines))
                .NotEmpty().WithCode("LINES_REQUIRED")
                .ForEach(new OrderLineValidator());

            rules.RuleFor(static o => o.Discount, nameof(Order.Discount))
                .InclusiveBetween(0m, 100m).WithCode("DISCOUNT_RANGE")
                    .WithSeverity(ValidationErrorSeverity.Error)
                .GreaterThan(15m).WithCode("DISCOUNT_HIGH")
                    .WithSeverity(ValidationErrorSeverity.Info)
                    .WithState(new { Suggestion = "Discounts over 15% require manager approval." });
        });

        builder.RuleSet("Premium", rules =>
        {
            rules.RuleFor(static o => o.Lines, nameof(Order.Lines))
                .Must(lines => lines?.Count >= 3)
                .WithCode("PREMIUM_MIN_LINES")
                .WithMessage("Premium orders require at least 3 line items.");
        });
    }
}
