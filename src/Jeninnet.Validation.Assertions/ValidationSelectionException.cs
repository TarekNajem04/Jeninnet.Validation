//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Assertions;

/// <summary>
/// Thrown when a rule-set or selector restriction matched no rule, so the validation would
/// otherwise return a silently empty result. The message names the rule sets or the selector
/// that matched nothing.
/// </summary>
public sealed class ValidationSelectionException : Exception {
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationSelectionException"/> class.
    /// </summary>
    public ValidationSelectionException()
        : base("Validation selection matched no rule.") { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationSelectionException"/> class with a message.
    /// </summary>
    /// <param name="message">The selection failure message.</param>
    public ValidationSelectionException(string message)
        : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationSelectionException"/> class with a message
    /// and an inner exception.
    /// </summary>
    /// <param name="message">The selection failure message.</param>
    /// <param name="innerException">The exception that caused this selection failure.</param>
    public ValidationSelectionException(string message, Exception innerException)
        : base(message, innerException) { }
}
