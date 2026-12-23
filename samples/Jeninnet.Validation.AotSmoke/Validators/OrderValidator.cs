//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

// The generated OrderValidator is emitted into <model namespace>.Validators, so this
// partial must use the same namespace to merge with it even though the file lives here.
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Jeninnet.Validation.AotSmoke.Models.Validators;

/// <summary>
/// Adds a custom rule to the generated <see cref="Order"/> validator.
/// </summary>
public sealed partial class OrderValidator {
    partial void AddCustomValidators() =>
        _syncRules.Add(
            new MustRule<Order, string?>(
                Core.ValidatorFactory.Accessor<Order, string?>(
                    static x => x.Reference,
                    nameof(Order.Reference)),
                static reference => reference?.Contains('9', StringComparison.Ordinal) != false,
                "Reference must contain a digit."));
}
