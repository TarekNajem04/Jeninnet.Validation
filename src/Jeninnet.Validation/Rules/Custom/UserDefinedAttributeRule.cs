//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Executes the rule definition returned by a user-defined validation attribute factory.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type.</typeparam>
public sealed class UserDefinedAttributeRule<T, TProperty> : SyncValidateRule<T, TProperty> {
    private readonly Func<TProperty, bool> _isValid;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserDefinedAttributeRule{T, TProperty}"/> class.
    /// </summary>
    /// <param name="accessor">The property accessor.</param>
    /// <param name="definition">The definition created by the user-defined rule factory.</param>
    /// <param name="messageOverride">The message declared on the user-defined attribute, if any.</param>
    public UserDefinedAttributeRule(
        IPropertyAccessor<T, TProperty> accessor,
        UserDefinedRuleDefinition definition,
        string? messageOverride = null)
        : base(
            accessor,
            messageOverride ?? RequireDefinition(definition).ErrorMessage,
            RequireDefinition(definition).MessageKey) {
        var validated = RequireDefinition(definition);
        _isValid = value => validated.IsValid(value);
        ErrorCodeOverride = validated.ErrorCode;
        SeverityOverride = validated.Severity;
        CustomState = validated.CustomState;
    }

    /// <inheritdoc />
    protected override void ValidateValue(
        TProperty value,
        in ValidationContext<T> context,
        ValidationErrorCollector errors) {
        if(!_isValid(value)) {
            AddError(errors, context);
        }
    }

    private static UserDefinedRuleDefinition RequireDefinition(UserDefinedRuleDefinition? definition) =>
        definition ?? throw new ArgumentNullException(nameof(definition));
}
