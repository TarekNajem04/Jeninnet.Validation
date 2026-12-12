//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Rules.Files;

/// <summary>
/// Covers the BCL file-upload rules: size, magic bytes, dimensions, stream position restoration,
/// cancellation, and truncated headers.
/// </summary>
[TestClass]
public sealed class FileUploadRuleTests {
    [TestMethod]
    public void FileSize_ChecksLengthAndPassesNull() {
        var rule = SizeRule(min: 2, max: 4);

        ValidationAssert.IsValid(RuleRunner.Run(rule, new UploadModel { Bytes = [1, 2] }));
        ValidationAssert.IsValid(RuleRunner.Run(rule, new UploadModel { Bytes = [1, 2, 3, 4] }));
        ValidationAssert.HasError(RuleRunner.Run(rule, new UploadModel { Bytes = [1] }), nameof(UploadModel.Bytes));
        ValidationAssert.HasError(RuleRunner.Run(rule, new UploadModel { Bytes = [1, 2, 3, 4, 5] }), nameof(UploadModel.Bytes));
        ValidationAssert.IsValid(RuleRunner.Run(rule, new UploadModel { Bytes = null }));
    }

    [TestMethod]
    public void FileSize_RejectsMissingLength() {
        var rule = new FileSizeRule<UploadModel, Stream>(
            ValidatorFactory.Accessor<UploadModel, Stream>(
                static model => model.Stream!, nameof(UploadModel.Stream)),
            static value => value?.CanSeek == true ? value.Length : null,
            min: 1,
            max: 10,
            message: null);

        ValidationAssert.HasError(
            RuleRunner.Run(rule, new UploadModel { Stream = new NonSeekableStream([1, 2]) }),
            nameof(UploadModel.Stream));
    }

    [TestMethod]
    public async Task FileSignature_DetectsRenamedAndSpoofedContentAsync() {
        var rule = new FileSignatureRule<UploadModel, byte[]>(
            ValidatorFactory.Accessor<UploadModel, byte[]>(
                static model => model.Bytes!, nameof(UploadModel.Bytes)),
            FileHeaderReaders.ReadByteArrayAsync,
            [FileFormat.Png],
            message: null);

        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, new UploadModel { Bytes = Png(10, 20) }, TestContext.CancellationToken));
        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new UploadModel { Bytes = "%PDF-1.7"u8.ToArray() }, TestContext.CancellationToken),
            nameof(UploadModel.Bytes));
        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new UploadModel { Bytes = [] }, TestContext.CancellationToken),
            nameof(UploadModel.Bytes));
        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, new UploadModel { Bytes = null }, TestContext.CancellationToken));
    }

    [TestMethod]
    public async Task FileSignature_RestoresSeekableStreamPositionAsync() {
        var bytes = Png(10, 20);
        await using var stream = new MemoryStream(bytes);
        stream.Position = 1;

        var rule = new FileSignatureRule<UploadModel, Stream>(
            ValidatorFactory.Accessor<UploadModel, Stream>(
                static model => model.Stream!, nameof(UploadModel.Stream)),
            FileHeaderReaders.ReadStreamAsync,
            [FileFormat.Png],
            message: null);

        var result = await RuleRunner.RunAsync(rule, new UploadModel { Stream = stream }, TestContext.CancellationToken);

        ValidationAssert.HasError(result, nameof(UploadModel.Stream));
        MSTestAssertions.That(() => stream.Position.Should().Be(1));
    }

    [TestMethod]
    public async Task FileSignature_TruncatedHeaderFailsAsync() {
        var rule = new FileSignatureRule<UploadModel, byte[]>(
            ValidatorFactory.Accessor<UploadModel, byte[]>(
                static model => model.Bytes!, nameof(UploadModel.Bytes)),
            FileHeaderReaders.ReadByteArrayAsync,
            [FileFormat.Png],
            message: null);

        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new UploadModel { Bytes = [0x89, 0x50] }, TestContext.CancellationToken),
            nameof(UploadModel.Bytes));
    }

    [TestMethod]
    public async Task FileSignature_HonorsCancellationAsync() {
        var rule = new FileSignatureRule<UploadModel, byte[]>(
            ValidatorFactory.Accessor<UploadModel, byte[]>(
                static model => model.Bytes!, nameof(UploadModel.Bytes)),
            FileHeaderReaders.ReadByteArrayAsync,
            [FileFormat.Png],
            message: null);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        Func<Task> act = async () => await RuleRunner.RunAsync(
            rule,
            new UploadModel { Bytes = Png(1, 1) },
            cancellation.Token);

        _ = await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [TestMethod]
    public async Task ImageDimensions_ParsesPngGifJpegAndWebPAsync() {
        var rule = new ImageDimensionsRule<UploadModel, byte[]>(
            ValidatorFactory.Accessor<UploadModel, byte[]>(
                static model => model.Bytes!, nameof(UploadModel.Bytes)),
            FileHeaderReaders.ReadByteArrayAsync,
            minWidth: 10,
            maxWidth: 200,
            minHeight: 10,
            maxHeight: 200,
            message: null);

        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, new UploadModel { Bytes = Png(100, 50) }, TestContext.CancellationToken));
        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, new UploadModel { Bytes = Gif(100, 50) }, TestContext.CancellationToken));
        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, new UploadModel { Bytes = Jpeg(100, 50) }, TestContext.CancellationToken));
        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, new UploadModel { Bytes = WebP(100, 50) }, TestContext.CancellationToken));
        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new UploadModel { Bytes = Png(5, 50) }, TestContext.CancellationToken),
            nameof(UploadModel.Bytes));
        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new UploadModel { Bytes = "%PDF-1.7"u8.ToArray() }, TestContext.CancellationToken),
            nameof(UploadModel.Bytes));
    }

    [TestMethod]
    public async Task ImageDimensions_RejectsTruncatedImageAsync() {
        var rule = new ImageDimensionsRule<UploadModel, byte[]>(
            ValidatorFactory.Accessor<UploadModel, byte[]>(
                static model => model.Bytes!, nameof(UploadModel.Bytes)),
            FileHeaderReaders.ReadByteArrayAsync,
            minWidth: 1,
            maxWidth: 100,
            minHeight: 1,
            maxHeight: 100,
            message: null);

        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new UploadModel { Bytes = Png(100, 50)[..8] }, TestContext.CancellationToken),
            nameof(UploadModel.Bytes));
    }

    [TestMethod]
    public void FileSize_RejectsInvalidRanges() {
        Action reversed = () => _ = SizeRule(min: 10, max: 1);
        Action negative = () => _ = SizeRule(min: -1, max: 1);
        Action dimensions = () => _ = new ImageDimensionsRule<UploadModel, byte[]>(
            ValidatorFactory.Accessor<UploadModel, byte[]>(
                static model => model.Bytes!, nameof(UploadModel.Bytes)),
            FileHeaderReaders.ReadByteArrayAsync,
            minWidth: 10,
            maxWidth: 1,
            minHeight: 1,
            maxHeight: 10,
            message: null);

        MSTestAssertions.That(() => reversed.Should().ThrowExactly<ArgumentOutOfRangeException>());
        MSTestAssertions.That(() => negative.Should().ThrowExactly<ArgumentOutOfRangeException>());
        MSTestAssertions.That(() => dimensions.Should().ThrowExactly<ArgumentOutOfRangeException>());
    }

    [TestMethod]
    public void ContentType_MatchesExactAndWildcardMediaTypes() {
        var rule = new ContentTypeRule<UploadModel, string?>(
            ValidatorFactory.Accessor<UploadModel, string?>(
                static model => model.ContentType, nameof(UploadModel.ContentType)),
            static value => value,
            ["image/*", "application/pdf"],
            allowMissing: false,
            message: null);

        ValidationAssert.IsValid(RuleRunner.Run(rule, new UploadModel { ContentType = "image/png; charset=binary" }));
        ValidationAssert.IsValid(RuleRunner.Run(rule, new UploadModel { ContentType = "APPLICATION/PDF" }));
        ValidationAssert.HasError(RuleRunner.Run(rule, new UploadModel { ContentType = "text/plain" }), nameof(UploadModel.ContentType));
        ValidationAssert.HasError(RuleRunner.Run(rule, new UploadModel { ContentType = string.Empty }), nameof(UploadModel.ContentType));

        var allowMissing = new ContentTypeRule<UploadModel, string?>(
            ValidatorFactory.Accessor<UploadModel, string?>(
                static model => model.ContentType, nameof(UploadModel.ContentType)),
            static value => value,
            ["image/*"],
            allowMissing: true,
            message: null);

        ValidationAssert.IsValid(RuleRunner.Run(allowMissing, new UploadModel { ContentType = string.Empty }));
    }

    [TestMethod]
    public async Task FileSignature_ReadsFileInfoAsync() {
        var path = Path.Combine(Path.GetTempPath(), $"jeninnet-file-{Guid.NewGuid():N}.png");
        await File.WriteAllBytesAsync(path, Png(10, 20), TestContext.CancellationToken);

        try {
            var rule = new FileSignatureRule<UploadModel, FileInfo>(
                ValidatorFactory.Accessor<UploadModel, FileInfo>(
                    static model => model.File!, nameof(UploadModel.File)),
                FileHeaderReaders.ReadFileInfoAsync,
                [FileFormat.Png],
                message: null);

            ValidationAssert.IsValid(await RuleRunner.RunAsync(
                rule,
                new UploadModel { File = new FileInfo(path) },
                TestContext.CancellationToken));
        }
        finally {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void FileSize_ReadsFileInfoAndTreatsMissingLengthAsInvalid() {
        var path = Path.Combine(Path.GetTempPath(), $"jeninnet-file-{Guid.NewGuid():N}.bin");
        File.WriteAllBytes(path, [1, 2, 3]);

        try {
            var rule = new FileSizeRule<UploadModel, FileInfo>(
                ValidatorFactory.Accessor<UploadModel, FileInfo>(
                    static model => model.File!, nameof(UploadModel.File)),
                FileValueAdapters.GetLength,
                min: 1,
                max: 4,
                message: null);

            ValidationAssert.IsValid(RuleRunner.Run(rule, new UploadModel { File = new FileInfo(path) }));
            ValidationAssert.HasError(
                RuleRunner.Run(rule, new UploadModel { File = new FileInfo(path + ".missing") }),
                nameof(UploadModel.File));
        }
        finally {
            File.Delete(path);
        }
    }


    private static FileSizeRule<UploadModel, byte[]> SizeRule(long min, long max) =>
        new(
            ValidatorFactory.Accessor<UploadModel, byte[]>(
                static model => model.Bytes!, nameof(UploadModel.Bytes)),
            static value => value?.LongLength,
            min,
            max,
            message: null);

    internal static byte[] Png(int width, int height) {
        var bytes = new byte[24];
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        signature.CopyTo(bytes, 0);
        bytes[12] = (byte)'I';
        bytes[13] = (byte)'H';
        bytes[14] = (byte)'D';
        bytes[15] = (byte)'R';
        WriteBigEndian(bytes, 16, width);
        WriteBigEndian(bytes, 20, height);
        return bytes;
    }

    internal static byte[] Gif(int width, int height) {
        var bytes = new byte[10];
        "GIF89a"u8.CopyTo(bytes);
        bytes[6] = (byte)(width & 0xFF);
        bytes[7] = (byte)(width >> 8);
        bytes[8] = (byte)(height & 0xFF);
        bytes[9] = (byte)(height >> 8);
        return bytes;
    }

    internal static byte[] Jpeg(int width, int height) {
        var bytes = new byte[24];
        bytes[0] = 0xFF;
        bytes[1] = 0xD8;
        bytes[2] = 0xFF;
        bytes[3] = 0xC0;
        bytes[4] = 0x00;
        bytes[5] = 0x11;
        bytes[6] = 8;
        bytes[7] = (byte)(height >> 8);
        bytes[8] = (byte)(height & 0xFF);
        bytes[9] = (byte)(width >> 8);
        bytes[10] = (byte)(width & 0xFF);
        return bytes;
    }

    internal static byte[] WebP(int width, int height) {
        var bytes = new byte[30];
        "RIFF"u8.CopyTo(bytes);
        "WEBP"u8.CopyTo(bytes.AsSpan(8));
        "VP8L"u8.CopyTo(bytes.AsSpan(12));
        bytes[20] = 0x2F;
        var w = width - 1;
        var h = height - 1;
        var bits = w | (h << 14);
        bytes[21] = (byte)(bits & 0xFF);
        bytes[22] = (byte)((bits >> 8) & 0xFF);
        bytes[23] = (byte)((bits >> 16) & 0xFF);
        bytes[24] = (byte)((bits >> 24) & 0xFF);
        return bytes;
    }

    private static void WriteBigEndian(byte[] target, int offset, int value) {
        target[offset] = (byte)(value >> 24);
        target[offset + 1] = (byte)(value >> 16);
        target[offset + 2] = (byte)(value >> 8);
        target[offset + 3] = (byte)value;
    }

    internal sealed class UploadModel {
        public byte[]? Bytes { get; set; }

        public Stream? Stream { get; set; }

        public FileInfo? File { get; set; }

        public string? ContentType { get; set; }
    }

    private sealed class NonSeekableStream(byte[] content) : MemoryStream(content) {
        public override bool CanSeek => false;
    }

    public TestContext TestContext { get; set; } = null!;
}
