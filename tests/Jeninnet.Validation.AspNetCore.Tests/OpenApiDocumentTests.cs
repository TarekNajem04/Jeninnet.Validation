//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.AspNetCore.Tests;

internal sealed class OpenApiDocumentModel {
    public string? Name { get; set; }
    public string? Email { get; set; }
    public int Age { get; set; }
    public decimal UnitPrice { get; set; }
    public string? ConditionalNote { get; set; }
    public List<string>? Tags { get; set; }
    public List<OpenApiDocumentLine>? Lines { get; set; }
    public OpenApiDocumentAddress? Address { get; set; }

    [JsonPropertyName("custom-code")]
    public string? Code { get; set; }
}

internal sealed class OpenApiDocumentAddress {
    public string? Street { get; set; }
}

internal sealed class OpenApiDocumentLine {
    public string? Sku { get; set; }
}

file sealed class OpenApiDocumentLineValidator : Validator<OpenApiDocumentLine> {
    protected override void Configure(ValidatorRuleBuilder<OpenApiDocumentLine> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Sku, nameof(OpenApiDocumentLine.Sku))
               .NotEmpty()
               .Length(1, 20);
    }
}

file sealed class OpenApiDocumentAddressValidator : Validator<OpenApiDocumentAddress> {
    protected override void Configure(ValidatorRuleBuilder<OpenApiDocumentAddress> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Street, nameof(OpenApiDocumentAddress.Street))
               .NotEmpty()
               .Length(3, 80);
    }
}

file sealed class OpenApiDocumentValidator : Validator<OpenApiDocumentModel> {
    protected override void Configure(ValidatorRuleBuilder<OpenApiDocumentModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Name, nameof(OpenApiDocumentModel.Name))
               .NotEmpty()
               .Length(2, 50);

        builder.RuleFor(static x => x.Email, nameof(OpenApiDocumentModel.Email))
               .EmailAddress();

        builder.RuleFor(static x => x.Age, nameof(OpenApiDocumentModel.Age))
               .GreaterThan(0);

        builder.RuleFor(static x => x.UnitPrice, nameof(OpenApiDocumentModel.UnitPrice))
               .MultipleOf(0.05m);

        // A conditional rule is an opaque delegate: the schema must not claim it unconditionally.
        builder.RuleFor(static x => x.ConditionalNote, nameof(OpenApiDocumentModel.ConditionalNote))
               .NotEmpty()
               .When(static model => model.Age >= 18);

        builder.RuleFor(static x => x.Tags, nameof(OpenApiDocumentModel.Tags))
               .Count(1, 5);

        builder.RuleFor(static x => x.Lines, nameof(OpenApiDocumentModel.Lines))
               .Count(1, 5)
               .ForEach(new OpenApiDocumentLineValidator());

        builder.RuleFor(static x => x.Address, nameof(OpenApiDocumentModel.Address))
               .SetValidator(new OpenApiDocumentAddressValidator());

        builder.RuleFor(static x => x.Code, nameof(OpenApiDocumentModel.Code))
               .NotEmpty();
    }
}

[TestClass]
public sealed class OpenApiDocumentTests {
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task GeneratedDocument_CarriesPerMemberConstraintsAsync() {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi("v1");
        builder.Services.AddSchemaConstraintsFromValidators(
            new OpenApiDocumentValidator(),
            new OpenApiDocumentAddressValidator(),
            new OpenApiDocumentLineValidator());

        await using var app = builder.Build();
        app.MapOpenApi();
        app.MapPost("/document-model", (OpenApiDocumentModel model) => Results.Ok(model));

        await app.StartAsync(TestContext.CancellationToken).ConfigureAwait(false);
        using var client = app.GetTestClient();
        var json = await client.GetStringAsync("/openapi/v1.json", TestContext.CancellationToken).ConfigureAwait(false);
        var document = JsonNode.Parse(json)!;
        var schemas = document["components"]!["schemas"]!;
        var schema = schemas["OpenApiDocumentModel"]!;
        var properties = schema["properties"]!;
        var name = properties["name"]!;
        var email = properties["email"]!;
        var age = properties["age"]!;
        var unitPrice = properties["unitPrice"]!;
        var conditionalNote = properties["conditionalNote"]!;
        var tags = properties["tags"]!;
        var lines = properties["lines"]!;

        MSTestAssertions.That(() => name["minLength"]!.GetValue<int>().Should().Be(2));
        MSTestAssertions.That(() => name["maxLength"]!.GetValue<int>().Should().Be(50));
        MSTestAssertions.That(() => email["format"]!.GetValue<string>().Should().Be("email"));
        MSTestAssertions.That(() => age["exclusiveMinimum"].Should().NotBeNull());
        MSTestAssertions.That(() => unitPrice["multipleOf"]!.GetValue<decimal>().Should().Be(0.05m));
        MSTestAssertions.That(() => conditionalNote["minLength"].Should().BeNull());
        MSTestAssertions.That(() => conditionalNote["x-validation-rules"].Should().BeNull());
        MSTestAssertions.That(() => tags["minItems"]!.GetValue<int>().Should().Be(1));
        MSTestAssertions.That(() => tags["maxItems"]!.GetValue<int>().Should().Be(5));
        MSTestAssertions.That(() => lines["minItems"]!.GetValue<int>().Should().Be(1));
        MSTestAssertions.That(() => lines["maxItems"]!.GetValue<int>().Should().Be(5));
        MSTestAssertions.That(() => schema["required"]!.AsArray()
            .Select(static node => node!.GetValue<string>())
            .Should().Contain("name"));
        MSTestAssertions.That(() => schema["required"]!.AsArray()
            .Select(static node => node!.GetValue<string>())
            .Should().Contain("custom-code"));
        MSTestAssertions.That(() => schema["required"]!.AsArray()
            .Select(static node => node!.GetValue<string>())
            .Should().NotContain("conditionalNote"));

        var address = schemas["OpenApiDocumentAddress"]!;
        MSTestAssertions.That(() => address["properties"]!["street"]!["minLength"]!.GetValue<int>().Should().Be(3));
        MSTestAssertions.That(() => address["required"]!.AsArray()
            .Select(static node => node!.GetValue<string>())
            .Should().Contain("street"));

        var lineItem = lines["items"]!;
        MSTestAssertions.That(() => lineItem["properties"]!["sku"]!["minLength"]!.GetValue<int>().Should().Be(1));
        MSTestAssertions.That(() => lineItem["properties"]!["sku"]!["maxLength"]!.GetValue<int>().Should().Be(20));
        MSTestAssertions.That(() => lineItem["required"]!.AsArray()
            .Select(static node => node!.GetValue<string>())
            .Should().Contain("sku"));
    }
}
