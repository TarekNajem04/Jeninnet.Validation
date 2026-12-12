//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Files;

/// <summary>
/// Runtime adapters used by the generic fluent file rules. Web-specific inputs are handled by the
/// ASP.NET Core integration package; this type stays free of web references.
/// </summary>
internal static class FileValueAdapters {
    public static long? GetLength<TValue>(TValue? value) =>
        value switch {
            byte[] bytes => bytes.LongLength,
            Stream stream when stream.CanSeek => stream.Length,
            FileInfo file => file.Exists ? file.Length : null,
            _ => null
        };

    public static ValueTask<ReadOnlyMemory<byte>> ReadHeaderAsync<TValue>(
        TValue? value,
        int maxBytes,
        CancellationToken cancellationToken) =>
        value switch {
            byte[] bytes => FileHeaderReaders.ReadByteArrayAsync(bytes, maxBytes, cancellationToken),
            Stream stream => FileHeaderReaders.ReadStreamAsync(stream, maxBytes, cancellationToken),
            FileInfo file => FileHeaderReaders.ReadFileInfoAsync(file, maxBytes, cancellationToken),
            _ => ValueTask.FromResult(ReadOnlyMemory<byte>.Empty)
        };
}
