//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.Customization;

public sealed class UserProfileValidator : Validator<UserProfile> {
    protected override void Configure(ValidatorRuleBuilder<UserProfile> builder) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.RuleFor(x => x.Username, nameof(UserProfile.Username))
               .NotEmpty()
               .UsernameAvailable();

        builder.RuleFor(x => x.InternalCode, nameof(UserProfile.InternalCode))
               .NotEmpty()
               .StartsWith("INT-");

        builder.RuleFor(x => x.Age, nameof(UserProfile.Age))
               .InclusiveBetween(18, 100)
               .Must(age => age % 2 == 0, "Age must be an even number.");
    }
}
