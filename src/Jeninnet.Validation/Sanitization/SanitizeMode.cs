//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sanitization;

/// <summary>
/// Selects how <c>[Sanitize]</c> applies its transforms.
/// </summary>
public enum SanitizeMode {
    /// <summary>
    /// The historical behavior: the validator mutates the model before running rules. This is the
    /// default and requires an assignable (non-init) setter.
    /// </summary>
    InPlace = 0,

    /// <summary>
    /// Returns a sanitized copy instead of mutating the original. The copy path is available for
    /// records and record structs; ordinary classes with <c>init</c> setters are rejected with
    /// <c>VAL0027</c>.
    /// </summary>
    Copy = 1
}
