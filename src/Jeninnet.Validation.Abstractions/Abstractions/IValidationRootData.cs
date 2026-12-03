//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Abstractions;

/// <summary>
/// Provides the per-walk data bag shared by validation rules and lifecycle hooks.
/// </summary>
public interface IValidationRootData {
    /// <summary>
    /// Gets the number of values currently stored in the bag.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// Gets or sets a value by key.
    /// </summary>
    /// <param name="key">The value key.</param>
    /// <returns>The stored value, or <see langword="null"/> when the key is absent.</returns>
    object? this[string key] { get; set; }

    /// <summary>
    /// Tries to read a value by key without allocating.
    /// </summary>
    /// <param name="key">The value key.</param>
    /// <param name="value">The stored value when found; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the key exists.</returns>
    bool TryGetValue(string key, out object? value);

    /// <summary>
    /// Returns the value for <paramref name="key"/>, creating it with
    /// <paramref name="factory"/> when absent.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="key">The value key.</param>
    /// <param name="factory">The factory invoked when the key is absent.</param>
    /// <returns>The existing or newly created value.</returns>
    TValue GetOrAdd<TValue>(string key, Func<TValue> factory);

    /// <summary>
    /// Removes all values. The backing dictionary remains allocated for reuse.
    /// </summary>
    void Clear();
}
