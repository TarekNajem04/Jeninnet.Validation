//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Abstractions;

/// <summary>
/// Describes the rule created by a user-defined validation attribute.
/// </summary>
/// <param name="messageKey">The consumer-owned message key reported on validation errors.</param>
/// <param name="isValid">The predicate that returns <see langword="true"/> when the value is valid.</param>
/// <param name="errorMessage">The optional authored fallback message.</param>
/// <param name="errorCode">The optional machine-readable error code.</param>
/// <param name="severity">The failure severity.</param>
/// <param name="customState">The optional static custom state reported on validation errors.</param>
public sealed class UserDefinedRuleDefinition(
    string messageKey,
    Func<object?, bool> isValid,
    string? errorMessage = null,
    string? errorCode = null,
    ValidationErrorSeverity severity = ValidationErrorSeverity.Error,
    object? customState = null) {
    /// <summary>
    /// Gets the consumer-owned message key reported on validation errors.
    /// </summary>
    public string MessageKey { get; } = messageKey ?? throw new ArgumentNullException(nameof(messageKey));

    /// <summary>
    /// Gets the predicate that returns <see langword="true"/> when the value is valid.
    /// </summary>
    public Func<object?, bool> IsValid { get; } = isValid ?? throw new ArgumentNullException(nameof(isValid));

    /// <summary>
    /// Gets the optional authored fallback message.
    /// </summary>
    public string? ErrorMessage { get; } = errorMessage;

    /// <summary>
    /// Gets the optional machine-readable error code.
    /// </summary>
    public string? ErrorCode { get; } = errorCode;

    /// <summary>
    /// Gets the failure severity.
    /// </summary>
    public ValidationErrorSeverity Severity { get; } = severity;

    /// <summary>
    /// Gets the optional static custom state reported on validation errors.
    /// </summary>
    public object? CustomState { get; } = customState;
}
