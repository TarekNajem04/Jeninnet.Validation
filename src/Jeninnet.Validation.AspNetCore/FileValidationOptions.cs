//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.AspNetCore;

/// <summary>
/// Controls file-parameter validation in the ASP.NET Core filters.
/// </summary>
/// <remarks>
/// File validation is active only when an <see cref="IValidator{T}"/> for the file type is
/// registered. The defaults preserve existing behavior when no file validator exists.
/// </remarks>
public sealed class FileValidationOptions {
    /// <summary>
    /// Gets or sets a value indicating whether direct <c>IFormFile</c> parameters are validated.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool ValidateFormFiles { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether direct <c>IFormFileCollection</c> parameters are
    /// validated. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ValidateFileCollections { get; set; } = true;

    /// <summary>
    /// Gets a shared default instance used when no options are registered.
    /// </summary>
    internal static FileValidationOptions Default { get; } = new();
}
