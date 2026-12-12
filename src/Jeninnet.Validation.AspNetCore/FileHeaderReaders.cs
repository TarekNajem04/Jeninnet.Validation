//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.AspNetCore;

/// <summary>
/// ASP.NET Core file-header reader used by the <c>IFormFile</c> file rules.
/// </summary>
public static class FileHeaderReaders {
    /// <summary>
    /// Opens the form file's read stream and reads a bounded header. The stream is disposed after
    /// the read; no full-file buffering is performed.
    /// </summary>
    /// <param name="file">The form file; may be null.</param>
    /// <param name="maxBytes">The maximum header window.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The header bytes.</returns>
    public static async ValueTask<ReadOnlyMemory<byte>> ReadFormFileAsync(
        IFormFile? file,
        int maxBytes,
        CancellationToken cancellationToken = default) {
        cancellationToken.ThrowIfCancellationRequested();

        if(file is null || maxBytes <= 0) {
            return ReadOnlyMemory<byte>.Empty;
        }

        await using var stream = file.OpenReadStream();

        return await Files.FileHeaderReaders
            .ReadStreamAsync(stream, maxBytes, cancellationToken)
            .ConfigureAwait(false);
    }
}
