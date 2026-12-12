//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Formats;

/// <summary>
/// Options shared by the business-format rules. Only the options relevant to the selected
/// <see cref="BusinessFormatKind"/> are consulted.
/// </summary>
public sealed record BusinessFormatOptions {
    /// <summary>
    /// Gets the maximum string length for <see cref="BusinessFormatKind.Json"/> and
    /// <see cref="BusinessFormatKind.Xml"/>. Defaults to 1 MiB.
    /// </summary>
    public int MaxBytes { get; init; } = 1024 * 1024;

    /// <summary>
    /// Gets a value indicating whether <see cref="BusinessFormatKind.CountryCode"/> accepts ISO
    /// 3166-1 alpha-3 codes. Defaults to <see langword="true"/>.
    /// </summary>
    public bool AllowAlpha3 { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether <see cref="BusinessFormatKind.CountryCode"/> cross-checks
    /// the code through <see cref="System.Globalization.RegionInfo"/>. Defaults to
    /// <see langword="false"/>.
    /// </summary>
    public bool RegionInfoCheck { get; init; }

    /// <summary>
    /// Gets a value indicating whether <see cref="BusinessFormatKind.LanguageCode"/> accepts ISO
    /// 639-2 three-letter codes. Defaults to <see langword="true"/>.
    /// </summary>
    public bool AllowThreeLetter { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether <see cref="BusinessFormatKind.SemVer"/> accepts a leading
    /// <c>v</c>/<c>V</c>. Defaults to <see langword="true"/>.
    /// </summary>
    public bool AllowVPrefix { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether <see cref="BusinessFormatKind.HexColor"/> accepts the
    /// 8-digit alpha form. Defaults to <see langword="true"/>.
    /// </summary>
    public bool AllowAlpha { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether <see cref="BusinessFormatKind.HexColor"/> accepts the
    /// 3-digit short form. Defaults to <see langword="true"/>.
    /// </summary>
    public bool AllowShort { get; init; } = true;
}
