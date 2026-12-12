//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation;

/// <summary>
/// Thrown when an inheritance validator has no entry for an instance's runtime type and the caller
/// opted into fail-fast dispatch with
/// <c>InheritanceValidatorMap&lt;TBase&gt;.ThrowOnUnregisteredType()</c>.
/// </summary>
/// <remarks>
/// This is a configuration error, not a validation failure. It is never converted into a
/// <see cref="ValidationResult"/> error; register the runtime type or disable fail-fast dispatch.
/// </remarks>
public sealed class UnregisteredRuntimeTypeException : InvalidOperationException {
    /// <summary>
    /// Gets the runtime type that could not be resolved.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> only when the exception was created through a standard constructor
    /// that does not accept type information.
    /// </remarks>
    public Type? RuntimeType { get; }

    /// <summary>
    /// Gets the declared base type or interface of the inheritance validation map.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> only when the exception was created through a standard constructor
    /// that does not accept type information.
    /// </remarks>
    public Type? DeclaredType { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnregisteredRuntimeTypeException"/> class.
    /// </summary>
    public UnregisteredRuntimeTypeException()
        : base("No validator is registered for the runtime type.") {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnregisteredRuntimeTypeException"/> class with
    /// the specified message.
    /// </summary>
    /// <param name="message">The exception message.</param>
    public UnregisteredRuntimeTypeException(string? message)
        : base(message) {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnregisteredRuntimeTypeException"/> class with
    /// the specified message and inner exception.
    /// </summary>
    /// <param name="message">The exception message.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public UnregisteredRuntimeTypeException(string? message, Exception? innerException)
        : base(message, innerException) {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnregisteredRuntimeTypeException"/> class for
    /// the supplied runtime and declared types.
    /// </summary>
    /// <param name="runtimeType">The runtime type that could not be resolved.</param>
    /// <param name="declaredType">The declared base type or interface of the inheritance map.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="runtimeType"/> or <paramref name="declaredType"/> is null.
    /// </exception>
    public UnregisteredRuntimeTypeException(Type runtimeType, Type declaredType)
        : base(ComposeMessage(runtimeType, declaredType)) {
        ArgumentNullException.ThrowIfNull(runtimeType);
        ArgumentNullException.ThrowIfNull(declaredType);

        RuntimeType = runtimeType;
        DeclaredType = declaredType;
    }

    private static string ComposeMessage(Type runtimeType, Type declaredType) {
        ArgumentNullException.ThrowIfNull(runtimeType);
        ArgumentNullException.ThrowIfNull(declaredType);

        return $"No validator is registered for runtime type '{runtimeType.FullName}' and no base type " +
               $"matched the inheritance map declared for '{declaredType.FullName}'. Register the runtime " +
               "type, or remove ThrowOnUnregisteredType() to skip unregistered types.";
    }
}
