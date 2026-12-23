//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.DtoVsDomain.Validators;

public sealed class UpdateUserDtoValidator : Validator<UpdateUserDto>
{
    protected override void Configure(ValidatorRuleBuilder<UpdateUserDto> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static d => d.Email, "Email")
            .EmailAddress()
            .WithMessage("A valid email is required when updating the email address.");

        builder.RuleFor(static d => d.DisplayName, "DisplayName")
            .MaximumLength(100)
            .WithMessage("Display name must be at most 100 characters.");
    }
}
