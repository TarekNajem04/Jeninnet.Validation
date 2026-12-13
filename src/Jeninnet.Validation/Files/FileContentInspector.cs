//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Files;

/// <summary>
/// Embedded magic-byte and image-header parsing. The parser is allocation-free and reads only the
/// supplied header window.
/// </summary>
internal static class FileContentInspector {
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> PdfSignature => "%PDF-"u8;
    private static ReadOnlySpan<byte> ZipSignature => [0x50, 0x4B, 0x03, 0x04];
    private static ReadOnlySpan<byte> EmptyZipSignature => [0x50, 0x4B, 0x05, 0x06];

    /// <summary>
    /// Detects the file format from the header.
    /// </summary>
    /// <param name="header">The bounded header.</param>
    /// <param name="format">The detected format.</param>
    /// <returns><see langword="true"/> when a known signature matched.</returns>
    public static bool TryDetect(ReadOnlySpan<byte> header, out FileFormat format) {
        if(header.StartsWith(PngSignature)) {
            format = FileFormat.Png;
            return true;
        }

        if(header.Length >= 3 && header[0] is 0xFF && header[1] is 0xD8 && header[2] is 0xFF) {
            format = FileFormat.Jpeg;
            return true;
        }

        if(header.Length >= 6 &&
           (header.StartsWith("GIF87a"u8) || header.StartsWith("GIF89a"u8))) {
            format = FileFormat.Gif;
            return true;
        }

        if(header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) {
            format = FileFormat.WebP;
            return true;
        }

        if(header.StartsWith(PdfSignature)) {
            format = FileFormat.Pdf;
            return true;
        }

        if(header.StartsWith(ZipSignature) || header.StartsWith(EmptyZipSignature)) {
            format = FileFormat.Zip;
            return true;
        }

        format = default;
        return false;
    }

    /// <summary>
    /// Parses image dimensions for PNG, GIF, JPEG, and WebP headers.
    /// </summary>
    /// <param name="header">The bounded header.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns><see langword="true"/> when the dimensions were parsed.</returns>
    public static bool TryGetImageDimensions(ReadOnlySpan<byte> header, out int width, out int height) {
        width = 0;
        height = 0;

        if(header.StartsWith(PngSignature)) {
            return TryGetPngDimensions(header, out width, out height);
        }

        if(header.Length >= 10 &&
           (header.StartsWith("GIF87a"u8) || header.StartsWith("GIF89a"u8))) {
            width = ReadUInt16LittleEndian(header, 6);
            height = ReadUInt16LittleEndian(header, 8);
            return width > 0 && height > 0;
        }

        if(header.Length >= 3 && header[0] is 0xFF && header[1] is 0xD8 && header[2] is 0xFF) {
            return TryGetJpegDimensions(header, out width, out height);
        }

        if(header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) {
            return TryGetWebPDimensions(header, out width, out height);
        }

        return false;
    }

    private static bool TryGetPngDimensions(ReadOnlySpan<byte> header, out int width, out int height) {
        width = 0;
        height = 0;

        if(header.Length < 24 || !header[12..16].SequenceEqual("IHDR"u8)) {
            return false;
        }

        width = ReadInt32BigEndian(header, 16);
        height = ReadInt32BigEndian(header, 20);
        return width > 0 && height > 0;
    }

    private static bool TryGetJpegDimensions(ReadOnlySpan<byte> header, out int width, out int height) {
        width = 0;
        height = 0;
        var index = 2;

        while(index + 3 < header.Length) {
            var segment = FindNextJpegSegment(header, index);

            if(segment is not { } found) {
                return false;
            }

            if(IsJpegStartOfFrame(found.Marker)) {
                return TryReadJpegFrame(header, found, out width, out height);
            }

            index = found.Index + 2 + found.SegmentLength;
        }

        return false;
    }

    private static JpegSegment? FindNextJpegSegment(ReadOnlySpan<byte> header, int index) {
        while(index + 3 < header.Length) {
            if(header[index] is not 0xFF) {
                index++;
                continue;
            }

            var marker = header[index + 1];

            if(marker is 0xFF) {
                index++;
                continue;
            }

            if(marker is 0xD8 or 0xD9 or 0x01 or (>= 0xD0 and <= 0xD7)) {
                index += 2;
                continue;
            }

            if(index + 4 > header.Length) {
                return null;
            }

            var segmentLength = (header[index + 2] << 8) | header[index + 3];

            if(segmentLength < 2 || index + 2 + segmentLength > header.Length) {
                return null;
            }

            return new JpegSegment(index, marker, segmentLength);
        }

        return null;
    }

    private static bool IsJpegStartOfFrame(byte marker) =>
        marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;

    private static bool TryReadJpegFrame(
        ReadOnlySpan<byte> header,
        JpegSegment segment,
        out int width,
        out int height) {
        width = 0;
        height = 0;

        if(segment.SegmentLength < 7 || segment.Index + 9 > header.Length) {
            return false;
        }

        height = (header[segment.Index + 5] << 8) | header[segment.Index + 6];
        width = (header[segment.Index + 7] << 8) | header[segment.Index + 8];
        return width > 0 && height > 0;
    }

    private readonly record struct JpegSegment(int Index, byte Marker, int SegmentLength);

    private static bool TryGetWebPDimensions(ReadOnlySpan<byte> header, out int width, out int height) {
        width = 0;
        height = 0;

        if(header.Length < 16) {
            return false;
        }

        if(header[12..16].SequenceEqual("VP8X"u8)) {
            if(header.Length < 30) {
                return false;
            }

            width = 1 + (header[24] | (header[25] << 8) | (header[26] << 16));
            height = 1 + (header[27] | (header[28] << 8) | (header[29] << 16));
            return true;
        }

        if(header[12..16].SequenceEqual("VP8 "u8)) {
            if(header.Length < 30 ||
               header[23] is not 0x9D ||
               header[24] is not 0x01 ||
               header[25] is not 0x2A) {
                return false;
            }

            width = ReadUInt16LittleEndian(header, 26) & 0x3FFF;
            height = ReadUInt16LittleEndian(header, 28) & 0x3FFF;
            return width > 0 && height > 0;
        }

        if(header[12..16].SequenceEqual("VP8L"u8)) {
            if(header.Length < 25 || header[20] is not 0x2F) {
                return false;
            }

            width = 1 + (header[21] | ((header[22] & 0x3F) << 8));
            height = 1 + ((header[22] >> 6) | (header[23] << 2) | ((header[24] & 0x0F) << 10));
            return true;
        }

        return false;
    }

    private static int ReadUInt16LittleEndian(ReadOnlySpan<byte> source, int offset) =>
        source[offset] | (source[offset + 1] << 8);

    private static int ReadInt32BigEndian(ReadOnlySpan<byte> source, int offset) =>
        (source[offset] << 24) |
        (source[offset + 1] << 16) |
        (source[offset + 2] << 8) |
        source[offset + 3];
}
