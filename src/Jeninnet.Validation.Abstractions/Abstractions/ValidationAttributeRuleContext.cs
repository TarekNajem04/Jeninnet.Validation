//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Abstractions;

/// <summary>
/// Supplies the validated member and the declared attribute arguments to a user-defined rule factory.
/// </summary>
public sealed class ValidationAttributeRuleContext {
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationAttributeRuleContext"/> class.
    /// </summary>
    /// <param name="propertyName">The validated property name.</param>
    /// <param name="propertyType">The unwrapped property type.</param>
    /// <param name="arguments">The ordered compile-time attribute arguments.</param>
    public ValidationAttributeRuleContext(
        string propertyName,
        Type propertyType,
        IReadOnlyList<ValidationAttributeArgument> arguments) {
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(propertyType);
        ArgumentNullException.ThrowIfNull(arguments);
        PropertyName = propertyName;
        PropertyType = propertyType;
        Arguments = arguments;
    }

    /// <summary>
    /// Gets the validated property name.
    /// </summary>
    public string PropertyName { get; }

    /// <summary>
    /// Gets the unwrapped property type.
    /// </summary>
    public Type PropertyType { get; }

    /// <summary>
    /// Gets the ordered compile-time attribute arguments.
    /// </summary>
    public IReadOnlyList<ValidationAttributeArgument> Arguments { get; }

    /// <summary>
    /// Gets a typed argument by constructor parameter name or named-property name.
    /// </summary>
    /// <typeparam name="T">The expected constant type.</typeparam>
    /// <param name="name">The argument name.</param>
    /// <returns>The typed argument value.</returns>
    public T? GetArgument<T>(string name) {
        ArgumentException.ThrowIfNullOrEmpty(name);

        var argument = Arguments.FirstOrDefault(candidate =>
            string.Equals(candidate.Name, name, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"The attribute does not declare an argument named '{name}'.");

        return Cast<T>(argument.Value, name);
    }

    /// <summary>
    /// Gets a typed constructor argument by index.
    /// </summary>
    /// <typeparam name="T">The expected constant type.</typeparam>
    /// <param name="index">The constructor argument index.</param>
    /// <returns>The typed argument value.</returns>
    public T? GetArgument<T>(int index) {
        var argument = Arguments.FirstOrDefault(candidate => candidate.Index == index)
            ?? throw new InvalidOperationException($"The attribute does not declare a constructor argument at index {index}.");

        return Cast<T>(argument.Value, argument.Name);
    }

    private static T? Cast<T>(object? value, string name) {
        if(value is T typed) {
            return typed;
        }

        if(value is null && default(T) is null) {
            return default;
        }

        throw new InvalidOperationException(
            $"Attribute argument '{name}' has value '{value ?? "null"}' and cannot be read as {typeof(T)}.");
    }
}
