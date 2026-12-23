//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.Mvc.Validators;

internal sealed class TagValidator : Validator<string> {
    protected override void Configure(ValidatorRuleBuilder<string> builder) =>
        builder.RuleFor(static x => x, "Tag").NotEmpty();
}
