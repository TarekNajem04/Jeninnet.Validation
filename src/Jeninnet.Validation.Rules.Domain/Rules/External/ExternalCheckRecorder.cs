//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// A small recording test double for <see cref="UniqueAsyncRule{T, TValue}"/>. It contains no
/// database code and is intended for unit tests and examples.
/// </summary>
/// <typeparam name="TValue">The checked value type.</typeparam>
public sealed class ExternalCheckRecorder<TValue> {
    private readonly List<TValue> _calls = [];

    /// <summary>
    /// Gets or sets a value indicating whether the next checks report the value as existing.
    /// </summary>
    public bool Exists { get; set; }

    /// <summary>
    /// Gets the values passed to <see cref="CheckAsync"/> in call order.
    /// </summary>
    public IReadOnlyList<TValue> Calls => _calls;

    /// <summary>
    /// Gets the number of recorded calls.
    /// </summary>
    public int CallCount => _calls.Count;

    /// <summary>
    /// Clears the recorded calls.
    /// </summary>
    public void Reset() => _calls.Clear();

    /// <summary>
    /// Records the value and returns the configured result.
    /// </summary>
    /// <param name="value">The checked value.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when <see cref="Exists"/> is set.</returns>
    public ValueTask<bool> CheckAsync(TValue value, CancellationToken cancellationToken = default) {
        cancellationToken.ThrowIfCancellationRequested();
        _calls.Add(value);
        return ValueTask.FromResult(Exists);
    }
}
