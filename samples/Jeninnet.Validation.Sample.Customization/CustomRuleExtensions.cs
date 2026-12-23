//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.Customization;

public static class CustomRuleExtensions {
    /// <summary>
    /// Adds a StartsWith rule to the rule builder.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="prefix">The prefix to check.</param>
    /// <param name="message">The optional error message.</param>
    public static IRuleBuilder<T, string?> StartsWith<T>(this IRuleBuilder<T, string?> builder, string prefix, string? message = null) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddRule(new StartsWithRule<T>(builder.Accessor, prefix, message));
        return builder;
    }

    /// <summary>
    /// Adds a UsernameAvailable rule to the rule builder.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="builder">The rule builder.</param>
    /// <param name="message">The optional error message.</param>
    public static IRuleBuilder<T, string?> UsernameAvailable<T>(this IRuleBuilder<T, string?> builder, string? message = null) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddAsyncRule(new UsernameAvailableRule<T>(builder.Accessor, message));
        return builder;
    }
}
