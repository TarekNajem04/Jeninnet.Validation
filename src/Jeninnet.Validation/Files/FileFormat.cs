//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Files;

/// <summary>
/// File formats recognized by <see cref="Rules.FileSignatureRule{T, TValue}"/> and
/// <see cref="Rules.ImageDimensionsRule{T, TValue}"/>.
/// </summary>
public enum FileFormat {
    /// <summary>Portable Network Graphics.</summary>
    Png = 0,

    /// <summary>JPEG image.</summary>
    Jpeg = 1,

    /// <summary>Graphics Interchange Format.</summary>
    Gif = 2,

    /// <summary>WebP image.</summary>
    WebP = 3,

    /// <summary>PDF document.</summary>
    Pdf = 4,

    /// <summary>ZIP archive (including OOXML containers).</summary>
    Zip = 5
}
