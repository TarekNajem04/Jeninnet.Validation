//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Abstractions;

/// <summary>
/// One compile-time constant argument of a user-defined validation attribute.
/// </summary>
public sealed class ValidationAttributeArgument {
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationAttributeArgument"/> class.
    /// </summary>
    /// <param name="name">The constructor parameter name or named-property name.</param>
    /// <param name="index">The constructor argument index, or <c>-1</c> for a named argument.</param>
    /// <param name="value">The constant value emitted by the source generator.</param>
    public ValidationAttributeArgument(string name, int index, object? value) {
        ArgumentException.ThrowIfNullOrEmpty(name);
        Name = name;
        Index = index;
        Value = value;
    }

    /// <summary>
    /// Gets the constructor parameter name or named-property name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the constructor argument index, or <c>-1</c> for a named argument.
    /// </summary>
    public int Index { get; }

    /// <summary>
    /// Gets the constant value emitted by the source generator.
    /// </summary>
    public object? Value { get; }
}
