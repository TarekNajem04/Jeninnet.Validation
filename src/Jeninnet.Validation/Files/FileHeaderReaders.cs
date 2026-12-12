//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Files;

/// <summary>
/// Bounded header readers for the file-upload rules. Every reader inspects at most
/// <see cref="DefaultMaxBytes"/>; no full-file buffering is performed.
/// </summary>
public static class FileHeaderReaders {
    /// <summary>
    /// The maximum number of bytes a header rule inspects. The window is large enough for ordinary
    /// JPEG SOF markers while keeping the work bounded.
    /// </summary>
    public const int DefaultMaxBytes = 64 * 1024;

    /// <summary>
    /// Returns a slice of the byte array without copying.
    /// </summary>
    /// <param name="value">The upload bytes; may be null.</param>
    /// <param name="maxBytes">The maximum header window.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The header bytes.</returns>
    public static ValueTask<ReadOnlyMemory<byte>> ReadByteArrayAsync(
        byte[]? value,
        int maxBytes,
        CancellationToken cancellationToken = default) {
        cancellationToken.ThrowIfCancellationRequested();

        if(value is null || value.Length is 0 || maxBytes <= 0) {
            return ValueTask.FromResult(ReadOnlyMemory<byte>.Empty);
        }

        return ValueTask.FromResult<ReadOnlyMemory<byte>>(
            value.AsMemory(0, Math.Min(value.Length, maxBytes)));
    }

    /// <summary>
    /// Reads a bounded header from a stream. A seekable stream is restored to its original
    /// position; a non-seekable stream is left after the inspected header.
    /// </summary>
    /// <param name="value">The upload stream; may be null.</param>
    /// <param name="maxBytes">The maximum header window.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The header bytes.</returns>
    public static async ValueTask<ReadOnlyMemory<byte>> ReadStreamAsync(
        Stream? value,
        int maxBytes,
        CancellationToken cancellationToken = default) {
        cancellationToken.ThrowIfCancellationRequested();

        if(value is null || maxBytes <= 0) {
            return ReadOnlyMemory<byte>.Empty;
        }

        return await ReadBoundedAsync(value, maxBytes, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads a bounded header from a file, opening it read-only with sequential scanning.
    /// </summary>
    /// <param name="value">The file; may be null.</param>
    /// <param name="maxBytes">The maximum header window.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The header bytes.</returns>
    public static async ValueTask<ReadOnlyMemory<byte>> ReadFileInfoAsync(
        FileInfo? value,
        int maxBytes,
        CancellationToken cancellationToken = default) {
        cancellationToken.ThrowIfCancellationRequested();

        if(value is null || maxBytes <= 0 || !value.Exists) {
            return ReadOnlyMemory<byte>.Empty;
        }

        await using var stream = new FileStream(
            value.FullName,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        return await ReadBoundedAsync(stream, maxBytes, cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<ReadOnlyMemory<byte>> ReadBoundedAsync(
        Stream stream,
        int maxBytes,
        CancellationToken cancellationToken) {
        var originalPosition = stream.CanSeek ? stream.Position : 0;
        var window = maxBytes;

        if(stream.CanSeek) {
            var remaining = Math.Max(0, stream.Length - stream.Position);
            window = (int)Math.Min(maxBytes, remaining);
        }

        if(window is 0) {
            return ReadOnlyMemory<byte>.Empty;
        }

        var buffer = new byte[window];
        var read = 0;

        try {
            while(read < buffer.Length) {
                var current = await stream
                    .ReadAsync(buffer.AsMemory(read), cancellationToken)
                    .ConfigureAwait(false);

                if(current is 0) {
                    break;
                }

                read += current;
            }
        }
        finally {
            if(stream.CanSeek) {
                stream.Position = originalPosition;
            }
        }

        return buffer.AsMemory(0, read);
    }
}
