//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Jeninnet.Validation.Sample.UserDefined;

/// <summary>
/// A value rule: the factory reads the prefix supplied by the attribute constructor.
/// </summary>
/// <param name="prefix">The required reference prefix.</param>
/// <param name="message">The optional authored failure message.</param>
[ValidationAttributeRuleFactory(typeof(ReferencePrefixRuleFactory))]
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class ReferencePrefixAttribute(string prefix, string? message = null) : ValidationAttribute(message) {
    public string Prefix { get; } = prefix;
}

/// <summary>
/// Creates the rule for <see cref="ReferencePrefixAttribute"/>. The generator constructs this
/// factory directly; no runtime attribute scanning or reflection is involved.
/// </summary>
public sealed class ReferencePrefixRuleFactory : IValidationAttributeRuleFactory {
    public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context) {
        ArgumentNullException.ThrowIfNull(context);

        var prefix = context.GetArgument<string>("prefix")
                     ?? throw new InvalidOperationException("The reference prefix is required.");

        return new UserDefinedRuleDefinition(
            messageKey: "Sample.ReferencePrefix",
            isValid: value => value is string text && text.StartsWith(prefix, StringComparison.Ordinal),
            errorMessage: $"Reference must start with '{prefix}'.");
    }
}

/// <summary>
/// A rule-set rule: the attribute declares its own <c>RuleSet</c> named argument.
/// </summary>
[ValidationAttributeRuleFactory(typeof(InternalDepartmentRuleFactory))]
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class InternalDepartmentAttribute : ValidationAttribute;

/// <summary>
/// Creates the rule for <see cref="InternalDepartmentAttribute"/>.
/// </summary>
public sealed class InternalDepartmentRuleFactory : IValidationAttributeRuleFactory {
    public UserDefinedRuleDefinition CreateRule(ValidationAttributeRuleContext context) {
        ArgumentNullException.ThrowIfNull(context);

        return new UserDefinedRuleDefinition(
            messageKey: "Sample.InternalDepartment",
            isValid: static value => value is "Engineering",
            errorMessage: "The department is not internal.",
            errorCode: "department_not_allowed",
            severity: ValidationErrorSeverity.Warning,
            customState: "internal");
    }
}

/// <summary>
/// A model that uses both user-defined rules. No partial validator code is written for them.
/// </summary>
[Validate]
public sealed class Ticket {
    [NotNull]
    [NotEmpty]
    [ReferencePrefix("JIN-")]
    public string? Reference { get; init; }

    [NotNull]
    [NotEmpty]
    [InternalDepartment(RuleSet = "Internal")]
    public string? Department { get; init; }
}
