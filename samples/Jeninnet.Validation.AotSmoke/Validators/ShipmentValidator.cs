//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Validators;

/// <summary>
/// Fluent validator with a synchronous and an asynchronous rule.
/// </summary>
public sealed class ShipmentValidator : Validator<Shipment> {
    /// <inheritdoc />
    protected override void Configure(ValidatorRuleBuilder<Shipment> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Code, nameof(Shipment.Code))
               .NotEmpty("Code is required.")
               .Must(
                   static (code, _) => new ValueTask<bool>(code is { Length: >= 3 }),
                   "Code must have at least 3 characters.");
    }
}
