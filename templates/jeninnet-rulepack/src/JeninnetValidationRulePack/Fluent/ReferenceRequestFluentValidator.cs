//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace JeninnetValidationRulePack.Fluent;

/// <summary>
/// Hand-written equivalent of the generated validator, used by the parity test.
/// </summary>
public sealed class ReferenceRequestFluentValidator : Validator<ReferenceRequest> {
    /// <inheritdoc />
    protected override void Configure(ValidatorRuleBuilder<Models.ReferenceRequest> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static model => model.Reference, nameof(Models.ReferenceRequest.Reference))
               .Custom(static (value, _, errors) => {
                   if(value is not null && value.StartsWith(ReferencePrefixRule.Prefix, StringComparison.Ordinal)) {
                       return;
                   }

                   errors.Add(new ValidationError(
                       nameof(Models.ReferenceRequest.Reference),
                       MessageId.None,
                       RulePackMessageKeys.REFERENCE_PREFIX,
                       messageParameters: null,
                       message: ReferencePrefixRule.CreateMessage(ReferencePrefixRule.Prefix),
                       errorCode: null,
                       severity: ValidationErrorSeverity.Error));
               }, messageKey: RulePackMessageKeys.REFERENCE_PREFIX);
    }
}
