//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.Console.AdvancedFeatures;

internal sealed class RegistrationValidator : Validator<Registration> {
    protected override void Configure(ValidatorRuleBuilder<Registration> builder) {
        builder.RuleFor(static x => x.Username, "Username")
               .NotEmpty()
               .WithMessage("A username is required.")
               .WithCode("USERNAME_REQUIRED")
               .WithSeverity(ValidationErrorSeverity.Error);

        builder.RuleFor(static x => x.Email, "Email")
               .NotEmpty()
               .WithMessage("Email address is required.")
               .WithCode("EMAIL_REQUIRED")
               .OverridePropertyName("EmailAddress");

        builder.RuleFor(static x => x.Age, "Age")
               .InclusiveBetween(18, 99)
               .WithMessage("You must be at least 18 years old.")
               .WithCode("AGE_MINIMUM")
               .WithState(new { MinAge = 18, MaxAge = 99 });

        builder.RuleFor(static x => x.MiddleName, "MiddleName")
               .Null()
               .WithMessage("Middle name must be null.");

        builder.RuleFor(static x => x.Tags, "Tags")
               .Empty()
               .WithMessage("Tags collection must be empty.");

        builder.RuleFor(static x => x.Status, "Status")
               .IsEnumName(typeof(OrderStatus))
               .WithMessage("Status must be a valid order status.");

        builder.RuleFor(static x => x.HomeAddress, "HomeAddress")
               .ChildRules(address => {
                   address.RuleFor(static a => a.Street, "Street").NotEmpty();
                   address.RuleFor(static a => a.City, "City").NotEmpty();
               });

        builder.Include(b => b.RuleFor(static x => x.Username, "Username").NotNull());
    }
}
