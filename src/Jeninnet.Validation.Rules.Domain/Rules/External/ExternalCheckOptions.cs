//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Options for <see cref="UniqueAsyncRule{T, TValue}"/>.
/// </summary>
public sealed record ExternalCheckOptions {
    /// <summary>
    /// Gets a value indicating whether a null value skips the external check. Defaults to
    /// <see langword="true"/>.
    /// </summary>
    public bool IgnoreNull { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether an empty string skips the external check. Defaults to
    /// <see langword="true"/>.
    /// </summary>
    public bool IgnoreEmptyString { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether lookups are cached for the duration of one validation call.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool CacheResults { get; init; } = true;
}
