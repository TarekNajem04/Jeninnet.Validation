//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Validators;

/// <summary>
/// Fluent validator whose only rule is asynchronous.
/// </summary>
public sealed class AsyncOnlyRefundValidator : Validator<AsyncOnlyRefund> {
    /// <inheritdoc />
    protected override void Configure(ValidatorRuleBuilder<AsyncOnlyRefund> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Reason, nameof(AsyncOnlyRefund.Reason))
               .Must(
                   static (reason, _) => new ValueTask<bool>(
                       reason?.Contains("ok", StringComparison.Ordinal) is true),
                   "Reason must contain 'ok'.");
    }
}
