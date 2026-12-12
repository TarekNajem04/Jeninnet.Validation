//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AspNetCore.Tests;

/// <summary>
/// Covers <c>IFormFile</c> file rules and the ASP.NET Core header reader.
/// </summary>
[TestClass]
public sealed class FormFileRuleTests {
    [TestMethod]
    public async Task FormFileRules_AcceptAValidImageAsync() {
        var validator = new UploadValidator();
        var file = CreateFile(UploadRuleTests.Png(100, 50), "image/png");

        var result = await validator.ValidateAsync(new UploadModel { File = file }, TestContext.CancellationToken);

        MSTestAssertions.That(() => result.IsValid.Should().BeTrue(
            string.Join(Environment.NewLine, result.Errors.Select(static error => error.Message))));
    }

    [TestMethod]
    public async Task FormFileRules_RejectRenamedAndMismatchedContentAsync() {
        var validator = new UploadValidator();
        var pdf = CreateFile("%PDF-1.7"u8.ToArray(), "image/png");
        var text = CreateFile(UploadRuleTests.Png(100, 50), "text/plain");

        var renamed = await validator.ValidateAsync(new UploadModel { File = pdf }, TestContext.CancellationToken);
        var mismatched = await validator.ValidateAsync(new UploadModel { File = text }, TestContext.CancellationToken);

        MSTestAssertions.That(() => renamed.Errors.Should().Contain(static error => error.MessageKey == ValidationMessageKeys.FILE_SIGNATURE));
        MSTestAssertions.That(() => renamed.Errors.Should().Contain(static error => error.MessageKey == ValidationMessageKeys.IMAGE_DIMENSIONS));
        MSTestAssertions.That(() => mismatched.Errors.Should().Contain(static error => error.MessageKey == ValidationMessageKeys.CONTENT_TYPE));
    }

    [TestMethod]
    public async Task FormFileRules_PassNullAndRejectSizeAsync() {
        var validator = new UploadValidator();

        var missing = await validator.ValidateAsync(new UploadModel { File = null }, TestContext.CancellationToken);
        var oversized = await validator.ValidateAsync(new UploadModel {
            File = CreateFile(new byte[101], "image/png")
        }, TestContext.CancellationToken);

        MSTestAssertions.That(() => missing.IsValid.Should().BeTrue());
        MSTestAssertions.That(() => oversized.Errors.Should().Contain(static error => error.MessageKey == ValidationMessageKeys.FILE_SIZE));
    }

    [TestMethod]
    public async Task FormFileHeaderReader_HonorsCancellationAsync() {
        var file = CreateFile(UploadRuleTests.Png(10, 10), "image/png");
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        Func<Task> act = () => FileHeaderReaders
            .ReadFormFileAsync(file, 64, cancellation.Token)
            .AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static FormFile CreateFile(byte[] content, string contentType) {
        var stream = new MemoryStream(content);

        return new FormFile(stream, 0, content.Length, "file", "upload.bin") {
            Headers = new HeaderDictionary {
                ["Content-Type"] = contentType
            }
        };
    }

    private sealed class UploadModel {
        public IFormFile? File { get; set; }
    }

    private sealed class UploadValidator : Validator<UploadModel> {
        protected override void Configure(ValidatorRuleBuilder<UploadModel> builder) {
            ArgumentNullException.ThrowIfNull(builder);

            builder.RuleFor(static model => model.File, nameof(UploadModel.File))
                   .FileSize(1, 100)
                   .ContentType("image/png")
                   .FileSignature(FileFormat.Png)
                   .ImageDimensions(10, 200, 10, 200);
        }
    }

    internal static class UploadRuleTests {
        public static byte[] Png(int width, int height) {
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

        private static void WriteBigEndian(byte[] target, int offset, int value) {
            target[offset] = (byte)(value >> 24);
            target[offset + 1] = (byte)(value >> 16);
            target[offset + 2] = (byte)(value >> 8);
            target[offset + 3] = (byte)value;
        }
    }

    public TestContext TestContext { get; set; } = null!;
}
