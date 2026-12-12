//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AspNetCore.Tests;

internal sealed class FileUploadModel {
    public IFormFile? File { get; set; }

    public string? Name { get; set; }
}

file sealed class FileUploadModelValidator : Validator<FileUploadModel> {
    protected override void Configure(ValidatorRuleBuilder<FileUploadModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static model => model.File, nameof(FileUploadModel.File))
               .FileSize(1, 100)
               .FileSignature(FileFormat.Png);
    }
}

file sealed class FormFileValidator : Validator<IFormFile> {
    protected override void Configure(ValidatorRuleBuilder<IFormFile> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static file => file.Length, nameof(IFormFile.Length))
               .GreaterThan(0);
    }
}

file sealed class FormFileCollectionValidator : Validator<IFormFileCollection> {
    protected override void Configure(ValidatorRuleBuilder<IFormFileCollection> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static files => files.Count, nameof(IFormFileCollection.Count))
               .InclusiveBetween(1, 2);
    }
}

file sealed class CancellationFileValidator : Validator<IFormFile> {
    protected override void Configure(ValidatorRuleBuilder<IFormFile> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static file => file.Length, nameof(IFormFile.Length))
               .Must(static async (_, cancellationToken) => {
                   await Task.Yield();
                   cancellationToken.ThrowIfCancellationRequested();
                   return true;
               });
    }
}

/// <summary>
/// Covers direct and model-bound form-file validation, framework-parameter filtering, opt-out, and
/// MVC integration.
/// </summary>
[TestClass]
public sealed class FileAwareFilterTests {
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task ModelWithFile_IsValidatedByTheEndpointFilterAsync() {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IValidator<FileUploadModel>, FileUploadModelValidator>();
        builder.Services.AddSingleton(new ValidationProblemOptions());

        await using var app = builder.Build();
        app.MapPost("/upload", ([FromForm] FileUploadModel body) => Results.Ok(body.Name))
           .AddRequestValidation()
           .DisableAntiforgery();

        await app.StartAsync(TestContext.CancellationToken);
        using var client = app.GetTestClient();

        using var valid = CreateMultipart(Png(10, 10), "image/png");
        using var validResponse = await client.PostAsync("/upload", valid, TestContext.CancellationToken);
        MSTestAssertions.That(() => validResponse.StatusCode.Should().Be(HttpStatusCode.OK));

        using var invalid = CreateMultipart("%PDF-1.7"u8.ToArray(), "image/png");
        using var invalidResponse = await client.PostAsync("/upload", invalid, TestContext.CancellationToken);
        var problem = await invalidResponse.Content.ReadFromJsonAsync<JsonObject>(TestContext.CancellationToken);

        MSTestAssertions.That(() => invalidResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest));
        MSTestAssertions.That(() => problem!["errors"]!.AsObject().ContainsKey("File").Should().BeTrue());
    }

    [TestMethod]
    public async Task DirectFormFileAndCollection_UseRegisteredValidatorsAsync() {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IValidator<IFormFile>, FormFileValidator>();
        builder.Services.AddSingleton<IValidator<IFormFileCollection>, FormFileCollectionValidator>();
        builder.Services.AddSingleton(new ValidationProblemOptions());

        await using var app = builder.Build();
        app.MapPost("/file", ([FromForm] IFormFile file) => {
            _ = file;
            return Results.Ok();
        })
           .AddRequestValidation()
           .DisableAntiforgery();
        app.MapPost("/files", ([FromForm] IFormFileCollection files) => {
            _ = files;
            return Results.Ok();
        })
           .AddRequestValidation()
           .DisableAntiforgery();

        await app.StartAsync(TestContext.CancellationToken);
        using var client = app.GetTestClient();

        using var emptyFile = CreateMultipart([], "image/png", includeFile: true);
        using var emptyResponse = await client.PostAsync("/file", emptyFile, TestContext.CancellationToken);
        var emptyProblem = await emptyResponse.Content.ReadFromJsonAsync<JsonObject>(TestContext.CancellationToken);

        MSTestAssertions.That(() => emptyResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest));
        MSTestAssertions.That(() => emptyProblem!["errors"]!.AsObject().ContainsKey("file.Length").Should().BeTrue());

        using var validFile = CreateMultipart(Png(10, 10), "image/png", includeFile: true);
        using var validResponse = await client.PostAsync("/file", validFile, TestContext.CancellationToken);
        MSTestAssertions.That(() => validResponse.StatusCode.Should().Be(HttpStatusCode.OK));

        using var many = CreateMultipart(Png(10, 10), "image/png", fileCount: 3);
        using var manyResponse = await client.PostAsync("/files", many, TestContext.CancellationToken);
        var manyProblem = await manyResponse.Content.ReadFromJsonAsync<JsonObject>(TestContext.CancellationToken);

        MSTestAssertions.That(() => manyResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest));
        MSTestAssertions.That(() => manyProblem!["errors"]!.AsObject().ContainsKey("files.Count").Should().BeTrue());
    }

    [TestMethod]
    public async Task FrameworkParameters_AreNotValidatedAsModelsAsync() {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IValidator<FileUploadModel>, FileUploadModelValidator>();
        builder.Services.AddSingleton(new ValidationProblemOptions());

        await using var app = builder.Build();
        app.MapPost("/framework", (HttpContext http, CancellationToken cancellationToken, [FromForm] FileUploadModel body) => {
            _ = http;
            _ = cancellationToken;
            return Results.Ok(body.Name);
        }).AddRequestValidation().DisableAntiforgery();

        await app.StartAsync(TestContext.CancellationToken);
        using var client = app.GetTestClient();
        using var content = CreateMultipart(Png(10, 10), "image/png");

        using var response = await client.PostAsync("/framework", content, TestContext.CancellationToken);

        MSTestAssertions.That(() => response.StatusCode.Should().Be(HttpStatusCode.OK));
    }

    [TestMethod]
    public async Task FileValidationOptOut_PreservesExistingBehaviorAsync() {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IValidator<IFormFile>, FormFileValidator>();
        builder.Services.AddSingleton(new ValidationProblemOptions());
        builder.Services.AddFileValidation(options => options.ValidateFormFiles = false);

        await using var app = builder.Build();
        app.MapPost("/opt-out", ([FromForm] IFormFile file) => {
            _ = file;
            return Results.Ok();
        })
           .AddRequestValidation()
           .DisableAntiforgery();

        await app.StartAsync(TestContext.CancellationToken);
        using var client = app.GetTestClient();
        using var content = CreateMultipart([], "image/png", includeFile: true);

        using var response = await client.PostAsync("/opt-out", content, TestContext.CancellationToken);

        MSTestAssertions.That(() => response.StatusCode.Should().Be(HttpStatusCode.OK));
    }

    [TestMethod]
    public async Task NonGenericFilter_ValidatesDirectFormFileUnitAsync() {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<IFormFile>, FormFileValidator>();
        services.AddSingleton(new ValidationProblemOptions());
        await using var provider = services.BuildServiceProvider();

        var method = typeof(FileAwareFilterTests).GetMethod(
            nameof(FileHandler),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var filter = new ValidationEndpointFilter(method);
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var file = CreateFile([], "image/png");
        var context = new EndpointFilterContext(httpContext, file);

        var result = await filter.InvokeAsync(context, static _ => ValueTask.FromResult<object?>("next"));

        if(result is not ProblemHttpResult { ProblemDetails: HttpValidationProblemDetails details }) {
            false.Should().BeTrue("Expected a validation problem result.");
            return;
        }

        MSTestAssertions.That(() => details.Errors.ContainsKey("file.Length").Should().BeTrue());
    }

    [TestMethod]
    public async Task NonGenericFilter_RespectsFileValidationOptOutUnitAsync() {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<IFormFile>, FormFileValidator>();
        services.AddFileValidation(options => options.ValidateFormFiles = false);
        await using var provider = services.BuildServiceProvider();

        var method = typeof(FileAwareFilterTests).GetMethod(
            nameof(FileHandler),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var filter = new ValidationEndpointFilter(method);
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var context = new EndpointFilterContext(httpContext, CreateFile([], "image/png"));

        var result = await filter.InvokeAsync(context, static _ => ValueTask.FromResult<object?>("next"));

        MSTestAssertions.That(() => result.Should().Be("next"));
    }

    [TestMethod]
    public async Task NonGenericFilter_PassesRequestAbortedToFileValidatorsAsync() {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<IFormFile>, CancellationFileValidator>();
        services.AddSingleton(new ValidationProblemOptions());
        await using var provider = services.BuildServiceProvider();

        var method = typeof(FileAwareFilterTests).GetMethod(
            nameof(FileHandler),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var filter = new ValidationEndpointFilter(method);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var httpContext = new DefaultHttpContext {
            RequestServices = provider,
            RequestAborted = cancellation.Token
        };
        var context = new EndpointFilterContext(httpContext, CreateFile([1], "image/png"));

        Func<Task> act = async () => await filter.InvokeAsync(
            context,
            static _ => ValueTask.FromResult<object?>("next"));

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static void FileHandler(IFormFile file) => _ = file;

    [TestMethod]
    public async Task MvcFilter_ValidatesDirectFormFileArgumentsAsync() {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<IFormFile>, FormFileValidator>();
        services.AddSingleton(new ValidationProblemOptions());
        await using var provider = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var files = new FormFileCollection { CreateFile([], "image/png") };
        var arguments = new Dictionary<string, object?>(StringComparer.Ordinal) {
            ["file"] = files[0]
        };
        var context = new ActionExecutingContext(actionContext, [], arguments, new object());
        var filter = new JeninnetValidationFilter(new MvcValidationOptions());

        await filter.OnActionExecutionAsync(context, static () => Task.FromResult(new ActionExecutedContext(new ActionContext(), [], new object())));

        MSTestAssertions.That(() => context.ModelState.ContainsKey("file.Length").Should().BeTrue());
    }

    private static byte[] Png(int width, int height) {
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

    private static MultipartFormDataContent CreateMultipart(
        byte[] content,
        string contentType,
        bool includeFile = true,
        int fileCount = 1) {
        var form = new MultipartFormDataContent();
        var count = includeFile ? fileCount : 0;

        for(var index = 0; index < count; index++) {
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            form.Add(file, "file", $"upload-{index}.bin");
        }

        form.Add(new StringContent("name"), "Name");
        return form;
    }

    private static FormFile CreateFile(byte[] content, string contentType) {
        var stream = new MemoryStream(content);

        return new FormFile(stream, 0, content.Length, "file", "upload.bin") {
            Headers = new HeaderDictionary {
                ["Content-Type"] = contentType
            }
        };
    }
}
