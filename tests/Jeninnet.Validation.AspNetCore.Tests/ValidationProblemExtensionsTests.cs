//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.AspNetCore.Tests;

[TestClass]
public sealed class ValidationProblemExtensionsTests {
    [TestMethod]
    public void ToProblemErrors_GroupsByMemberAndPreservesOrder() {
        var errors = new[] {
            new ValidationError("Email", new MessageId("Email"), "Email", message: "not an email"),
            new ValidationError("Email", new MessageId("NotEmpty"), "NotEmpty", message: "required"),
            new ValidationError("Name", new MessageId("NotEmpty"), "NotEmpty", message: "required")
        };

        var map = errors.ToProblemErrors();

        MSTestAssertions.That(() => map.ContainsKey("Email").Should().BeTrue());
        MSTestAssertions.That(() => map["Email"].Should().HaveCount(2));
        MSTestAssertions.That(() => map["Email"][0].Should().Be("not an email"));
        MSTestAssertions.That(() => map["Email"][1].Should().Be("required"));
        MSTestAssertions.That(() => map["Name"].Should().HaveCount(1));
    }

    [TestMethod]
    public void ToProblemErrors_PreservesIndexedCollectionPaths() {
        var errors = new[] {
            new ValidationError("Lines[0].ProductName", new MessageId("NotEmpty"), "NotEmpty", message: "required"),
            new ValidationError("Lines[1].Quantity", new MessageId("GreaterThan"), "GreaterThan", message: "positive")
        };

        var map = errors.ToProblemErrors();

        MSTestAssertions.That(() => map.ContainsKey("Lines[0].ProductName").Should().BeTrue());
        MSTestAssertions.That(() => map.ContainsKey("Lines[1].Quantity").Should().BeTrue());
        MSTestAssertions.That(() => map["Lines[0].ProductName"][0].Should().Be("required"));
        MSTestAssertions.That(() => map["Lines[1].Quantity"][0].Should().Be("positive"));
    }

    [TestMethod]
    public void ToProblemErrors_FallsBackToMessageKeyWhenNoAuthoredMessageExists() {
        var errors = new[] {
            new ValidationError("Name", new MessageId("NotEmpty"), "NotEmpty")
        };

        var map = errors.ToProblemErrors();

        MSTestAssertions.That(() => map["Name"][0].Should().Be("NotEmpty"));
    }

    [TestMethod]
    public async Task UsesTheMessageLocalizerForKeyAsync() {
        var errors = new[] {
            new ValidationError(
                "Name",
                new MessageId("NotEmpty"),
                "NotEmpty",
                messageParameters: new Dictionary<string, object> { ["PropertyName"] = "Name" })
        };

        var map = await errors.ToProblemErrorsAsync(
            null,
            new FixedMessageLocalizer("Name is required."),
            CultureInfo.InvariantCulture,
            CancellationToken.None);

        MSTestAssertions.That(() => map["Name"][0].Should().Be("Name is required."));
    }

    [TestMethod]
    public void ToProblemErrors_IncludesCodesAndSeveritiesWhenConfigured() {
        var errors = new[] {
            new ValidationError(
                "Email",
                new MessageId("Email"),
                "Email",
                message: "not an email",
                errorCode: "EMAIL_FORMAT",
                severity: ValidationErrorSeverity.Warning)
        };

        var map = errors.ToProblemErrors(new ValidationProblemOptions {
            IncludeErrorCodes = true,
            IncludeSeverities = true
        });

        MSTestAssertions.That(() => map["Email"][0].Should().Be("not an email [EMAIL_FORMAT] (Warning)"));
    }

    [TestMethod]
    public void ToProblemErrors_UsesTheCanonicalModelLevelProjection() {
        var error = new ValidationError(
            memberName: string.Empty,
            messageId: new MessageId("ModelInvalid"),
            messageKey: null,
            messageParameters: null,
            message: "Request is invalid.",
            errorCode: "REQUEST_INVALID",
            severity: ValidationErrorSeverity.Error);

        var projection = ValidationErrorProjection.From(error);
        var map = new[] { error }.ToProblemErrors(new ValidationProblemOptions {
            IncludeErrorCodes = true,
            IncludeSeverities = true
        });

        MSTestAssertions.That(() => projection.Field.Should().Be(ValidationErrorProjection.ModelLevelField));
        MSTestAssertions.That(() => projection.Message.Should().Be("Request is invalid."));
        MSTestAssertions.That(() => projection.ErrorCode.Should().Be("REQUEST_INVALID"));
        MSTestAssertions.That(() => projection.Severity.Should().Be(ValidationErrorSeverity.Error));
        MSTestAssertions.That(() => map.ContainsKey("$").Should().BeTrue());
        MSTestAssertions.That(() => map["$"][0].Should().Be("Request is invalid. [REQUEST_INVALID] (Error)"));
    }

    [TestMethod]
    public void ValidationErrorProjection_FallsBackToTheMessageId() {
        var error = new ValidationError("Name", new MessageId("NotEmpty"));

        var projection = ValidationErrorProjection.From(error);

        MSTestAssertions.That(() => projection.Field.Should().Be("Name"));
        MSTestAssertions.That(() => projection.Message.Should().Be("NotEmpty"));
        MSTestAssertions.That(() => projection.ErrorCode.Should().BeNull());
        MSTestAssertions.That(() => projection.Severity.Should().Be(ValidationErrorSeverity.Error));
    }

    [TestMethod]
    public void BuildProblemExtensions_AddsConfiguredDiagnostics() {
        var httpContext = new DefaultHttpContext {
            TraceIdentifier = "trace-1"
        };
        httpContext.Request.Headers["X-Correlation-Id"] = "corr-1";

        var extensions = ValidationProblemExtensions.BuildProblemExtensions(
            httpContext,
            new ValidationProblemOptions {
                IncludeCorrelationId = true,
                CorrelationIdHeader = "X-Correlation-Id",
                IncludeModelType = true,
                IncludeDuration = true
            },
            "My.Model",
            TimeSpan.FromMilliseconds(12.345));

        MSTestAssertions.That(() => extensions["correlationId"].Should().Be("corr-1"));
        MSTestAssertions.That(() => extensions["modelType"].Should().Be("My.Model"));
        MSTestAssertions.That(() => extensions["durationMs"].Should().Be(12.345));
    }

    [TestMethod]
    public void BuildProblemExtensions_FallsBackToTraceIdentifier() {
        var httpContext = new DefaultHttpContext {
            TraceIdentifier = "trace-1"
        };

        var extensions = ValidationProblemExtensions.BuildProblemExtensions(
            httpContext,
            new ValidationProblemOptions { IncludeCorrelationId = true });

        MSTestAssertions.That(() => extensions["correlationId"].Should().Be("trace-1"));
    }

    [TestMethod]
    public void EnrichProblem_AddsExtensionsToTheProblem() {
        var httpContext = new DefaultHttpContext {
            TraceIdentifier = "trace-1"
        };
        var problem = new ValidationProblemDetails();

        ValidationProblemExtensions.EnrichProblem(
            problem,
            httpContext,
            new ValidationProblemOptions {
                IncludeCorrelationId = true,
                IncludeModelType = true,
                IncludeDuration = true
            },
            "My.Model",
            TimeSpan.FromMilliseconds(1));

        MSTestAssertions.That(() => problem.Extensions["correlationId"].Should().Be("trace-1"));
        MSTestAssertions.That(() => problem.Extensions["modelType"].Should().Be("My.Model"));
        MSTestAssertions.That(() => problem.Extensions["durationMs"].Should().Be(1.0));
    }

    private sealed class FixedMessageLocalizer(string message) : IMessageLocalizer {
        public ValueTask<string?> LocalizeAsync(
            string key,
            IReadOnlyDictionary<string, object?> parameters,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<string?>(message);

        public ValueTask<string?> LocalizeAsync(
            string key,
            IReadOnlyDictionary<string, object?> parameters,
            CultureInfo culture,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<string?>(message);

        public ValueTask<string?> LocalizePluralAsync(
            string singularKey,
            string pluralKey,
            decimal count,
            IReadOnlyDictionary<string, object?> parameters,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<string?>(message);

        public ValueTask<string?> LocalizePluralAsync(
            string singularKey,
            string pluralKey,
            decimal count,
            IReadOnlyDictionary<string, object?> parameters,
            CultureInfo culture,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<string?>(message);

        public ValueTask<string?> LocalizeWithContextAsync(
            string key,
            string context,
            IReadOnlyDictionary<string, object?> parameters,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<string?>(message);

        public ValueTask<string?> LocalizeWithContextAsync(
            string key,
            string context,
            IReadOnlyDictionary<string, object?> parameters,
            CultureInfo culture,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<string?>(message);
    }
}
