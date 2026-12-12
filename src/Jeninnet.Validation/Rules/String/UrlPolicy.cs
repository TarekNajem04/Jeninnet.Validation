//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules;

/// <summary>
/// Selects the URL shape used by <c>Url</c> and <c>[Url]</c>.
/// </summary>
public enum UrlPolicy {
    /// <summary>
    /// Any absolute URI. This is the historical behavior and the default.
    /// </summary>
    Absolute = 0,

    /// <summary>
    /// An absolute <c>http</c> or <c>https</c> URI with a non-empty host.
    /// </summary>
    HttpOrHttps = 1,

    /// <summary>
    /// Any absolute URI, or a relative reference without whitespace.
    /// </summary>
    RelativeOrAbsolute = 2
}
