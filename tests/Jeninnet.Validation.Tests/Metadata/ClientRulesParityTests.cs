//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Metadata;

internal sealed class ClientParityModel {
    public string? Name { get; set; }
    public string? Email { get; set; }
    public int Age { get; set; }
    public List<string>? Tags { get; set; }
}

file sealed class ClientParityValidator : Validator<ClientParityModel> {
    protected override void Configure(ValidatorRuleBuilder<ClientParityModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static model => model.Name, nameof(ClientParityModel.Name))
               .NotEmpty()
               .Length(2, 10);

        builder.RuleFor(static model => model.Email, nameof(ClientParityModel.Email))
               .EmailAddress();

        builder.RuleFor(static model => model.Age, nameof(ClientParityModel.Age))
               .InclusiveBetween(18, 120)
               .MultipleOf(2);

        builder.RuleFor(static model => model.Tags, nameof(ClientParityModel.Tags))
               .Count(1, 3)
               .Unique();
    }
}

[TestClass]
public sealed partial class ClientRulesParityTests {
    [GeneratedRegex("^\\s+\"(?<rule>[^\"]+)\",$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex JavascriptRulePattern();

    [TestMethod]
    public void Manifest_CSharpSupport_AndJavaScriptSupport_AreIdentical() {
        var manifestRules = ReadManifestRules();
        var csharpRules = ClientRuleSupport.SupportedRules
            .OrderBy(static rule => rule, StringComparer.Ordinal)
            .ToArray();
        var javascriptSource = File.ReadAllText(Path.Combine(
            RepositoryRoot,
            "client",
            "src",
            "client-rule-support.generated.js"));
        var javascriptRules = JavascriptRulePattern().Matches(javascriptSource)
            .Select(static match => match.Groups["rule"].Value)
            .OrderBy(static rule => rule, StringComparer.Ordinal)
            .ToArray();

        manifestRules.Should().Equal(csharpRules, "The C# support list drifted from the manifest.");
        manifestRules.Should().Equal(javascriptRules, "The JavaScript support list drifted from the manifest.");
    }

    [TestMethod]
    public void AllSupportedRulesFixture_CoversTheManifestAndHasNoServerOnlyRules() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "all-supported-rules-valid");
        var payloadRules = fixtureCase["payload"]!["validators"]![0]!["members"]!.AsArray()
            .SelectMany(static member => member!["rules"]!.AsArray())
            .ToArray();

        ReadManifestRules().Should().BeEquivalentTo(
            [.. payloadRules.Select(static rule => rule!["rule"]!.GetValue<string>())],
            "The parity fixture must cover every supported rule.");

        foreach(var rule in payloadRules) {
            rule!["serverOnly"].Should().BeNull(
                $"Rule '{rule["rule"]}' must not be server-only in the supported fixture.");
        }
    }

    [TestMethod]
    public void CSharpExporter_MatchesTheSharedErrorFixturePayload() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "supported-errors");
        var actual = JsonNode.Parse(ClientRulesWriter.WriteToString([BuildErrorDescriptor()]));

        MSTestAssertions.That(() => JsonNode.DeepEquals(actual, fixtureCase["payload"]).Should().BeTrue(
            "the C# exporter payload must match the shared fixture"));
    }

    [TestMethod]
    public void CSharpValidator_ProducesTheSharedErrorFixtureErrors() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "supported-errors");
        var model = BuildModel(fixtureCase["model"]!.AsObject());

        var actualErrors = new JsonArray(
            new ClientParityValidator().Validate(model).Errors
                .OrderBy(static error => error.MemberName, StringComparer.Ordinal)
                .ThenBy(static error => error.MessageKey, StringComparer.Ordinal)
                .Select(static error => (JsonNode)new JsonObject {
                    ["member"] = error.MemberName,
                    ["rule"] = error.MessageKey,
                    ["messageKey"] = error.MessageKey,
                    ["severity"] = error.Severity.ToString()
                })
                .ToArray());

        MSTestAssertions.That(() => JsonNode.DeepEquals(actualErrors, fixtureCase["expected"]!["errors"]).Should().BeTrue(
            "the C# validator errors must match the shared fixture"));
    }

    [TestMethod]
    public void ClientMessageCatalogFixture_MatchesTheCanonicalServerPacks() {
        var fixture = ReadFixture();
        var catalog = fixture["messageCatalog"]!;

        catalog["schemaVersion"]!.GetValue<int>().Should().Be(1);
        catalog["defaultCulture"]!.GetValue<string>().Should().Be("en");

        foreach(var culture in catalog["cultures"]!.AsObject()) {
            var serverPack = DefaultValidationMessageProvider.GetPack(culture.Key);

            foreach(var message in culture.Value!.AsObject()) {
                serverPack.TryGetValue(message.Key, out var template).Should().BeTrue(
                    $"Catalog key '{message.Key}' must exist in the server pack for '{culture.Key}'.");
                message.Value!.GetValue<string>().Should().Be(template);
            }
        }
    }

    [TestMethod]
    public async Task ServerLocalizer_MatchesTheSharedLocalizedMessagesAsync() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "supported-errors");
        var model = BuildModel(fixtureCase["model"]!.AsObject());
        var errors = (await new ClientParityValidator().ValidateAsync(model, CancellationToken.None)).Errors;

        await using var provider = BuildLocalizationProvider();
        var localizer = provider.GetRequiredService<IMessageLocalizer>();

        foreach(var culture in fixtureCase["expected"]!["localizedMessages"]!.AsObject()) {
            var actual = new JsonObject();

            foreach(var error in errors.OrderBy(static error => error.MemberName, StringComparer.Ordinal)) {
                actual[$"{error.MemberName}|{error.MessageKey}"] = await localizer.LocalizeValidationErrorAsync(
                    error,
                    new CultureInfo(culture.Key),
                    CancellationToken.None);
            }

            MSTestAssertions.That(() => JsonNode.DeepEquals(actual, culture.Value).Should().BeTrue(
                $"the server localizer must match the shared messages for '{culture.Key}'"));
        }
    }

    [TestMethod]
    public async Task ServerLocalizer_FormatsPositionalAliasesFromRuleParametersAsync() {
        var model = BuildClientParityModel("valid", "person@example.com", 15, ["item"]);
        var error = (await new ClientParityValidator().ValidateAsync(model, CancellationToken.None)).Errors
            .Single(item => item.MessageKey == ValidationMessageKeys.INCLUSIVE_BETWEEN);

        await using var provider = BuildLocalizationProvider();
        var localizer = provider.GetRequiredService<IMessageLocalizer>();
        var message = await localizer.LocalizeValidationErrorAsync(
            error,
            new CultureInfo("en"),
            CancellationToken.None);

        MSTestAssertions.That(() => message.Should().Be("Age must be between 18 and 120."));
    }

    [TestMethod]
    public void ServerOnlyFixture_IsMarkedServerOnlyByTheCSharpExporter() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "server-only-conditional-custom");
        var actual = JsonNode.Parse(ClientRulesWriter.WriteToString([BuildServerOnlyDescriptor()]));

        MSTestAssertions.That(() => JsonNode.DeepEquals(actual, fixtureCase["payload"]).Should().BeTrue(
            "the server-only fixture payload must match the C# exporter"));

        var rules = fixtureCase["payload"]!["validators"]![0]!["members"]!.AsArray()
            .SelectMany(static member => member!["rules"]!.AsArray())
            .ToArray();

        rules.All(static rule => rule!["serverOnly"]!.GetValue<bool>())
            .Should().BeTrue("every rule in the server-only fixture must be marked serverOnly");
    }

    [TestMethod]
    public void DeclarativeConditionFixture_MatchesTheCSharpExporter() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "declarative-condition-client-capable");
        var descriptor = new ValidationDescriptor(
            "Parity.DeclarativeCondition",
            [
                new ValidationMemberDescriptor(
                    "Name",
                    [
                        new ValidationRuleDescriptor(
                            "NotEmpty",
                            "NotEmpty",
                            hasCondition: true,
                            parameters: new Dictionary<string, object?> {
                                ["ClientConditionMember"] = "Mode",
                                ["ClientConditionOperator"] = "Equal",
                                ["ClientConditionValueJson"] = "\"Express\"",
                                ["ClientConditionValueType"] = "string",
                                ["ClientConditionNegated"] = false
                            })
                    ],
                    typeof(string))
            ]);

        MSTestAssertions.That(() => JsonNode.DeepEquals(
            JsonNode.Parse(ClientRulesWriter.WriteToString([descriptor])),
            fixtureCase["payload"]).Should().BeTrue(
            "the declarative-condition fixture must match the C# exporter"));
    }

    [TestMethod]
    public void PropertyComparisonFixture_MatchesTheCSharpExporter() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "property-comparison-client-capable");
        var descriptor = new ValidationDescriptor(
            "Parity.PropertyComparison",
            [
                new ValidationMemberDescriptor(
                    "Confirmation",
                    [new ValidationRuleDescriptor("PropertyEqual", "Equal", parameters: new Dictionary<string, object?> { ["Other"] = "Password" })],
                    typeof(string)),
                new ValidationMemberDescriptor(
                    "Minimum",
                    [new ValidationRuleDescriptor("PropertyGreaterThan", "GreaterThan", parameters: new Dictionary<string, object?> { ["Other"] = "Floor" })],
                    typeof(int))
            ]);

        MSTestAssertions.That(() => JsonNode.DeepEquals(
            JsonNode.Parse(ClientRulesWriter.WriteToString([descriptor])),
            fixtureCase["payload"]).Should().BeTrue(
            "the property-comparison fixture must match the C# exporter"));
    }

    [TestMethod]
    public void StaticDependencyFixture_MatchesTheCSharpExporter() {
        var fixture = ReadFixture();
        var fixtureCase = FindCase(fixture, "static-dependent-rules-client-capable");
        var descriptor = new ValidationDescriptor(
            "Parity.Dependent",
            [
                new ValidationMemberDescriptor(
                    "Name",
                    [
                        new ValidationRuleDescriptor("NotEmpty", "NotEmpty"),
                        new ValidationRuleDescriptor(
                            "Length",
                            "Length",
                            parameters: new Dictionary<string, object?> {
                                ["ClientDependsOn"] = 0,
                                ["Min"] = 2,
                                ["Max"] = 10
                            })
                    ],
                    typeof(string))
            ]);

        MSTestAssertions.That(() => JsonNode.DeepEquals(
            JsonNode.Parse(ClientRulesWriter.WriteToString([descriptor])),
            fixtureCase["payload"]).Should().BeTrue(
            "the static-dependency fixture must match the C# exporter"));
    }

    private static ValidationDescriptor BuildErrorDescriptor() =>
        new(
            "Parity.CustomerValidator",
            [
                new ValidationMemberDescriptor("Name", [Rule("NotEmpty"), Rule("Length", ("Min", 2), ("Max", 10))]),
                new ValidationMemberDescriptor("Email", [Rule("Email")]),
                new ValidationMemberDescriptor("Age", [Rule("InclusiveBetween", ("Min", 18), ("Max", 120)), Rule("MultipleOf", ("Divisor", 2m))]),
                new ValidationMemberDescriptor("Tags", [Rule("Count", ("Min", 1), ("Max", 3)), Rule("UniqueItems")])
            ]);

    private static ValidationDescriptor BuildServerOnlyDescriptor() =>
        new(
            "Parity.ServerOnly",
            [
                new ValidationMemberDescriptor("CustomValue", [Rule("Must")]),
                new ValidationMemberDescriptor("ConditionalValue", [Rule("NotEmpty", hasCondition: true)])
            ]);

    private static ValidationRuleDescriptor Rule(string kind, params (string Key, object? Value)[] parameters) =>
        new(
            kind,
            parameters: parameters.ToDictionary(static item => item.Key, static item => item.Value, StringComparer.Ordinal));

    private static ValidationRuleDescriptor Rule(string kind, bool hasCondition) =>
        new(kind, hasCondition: hasCondition);

    private static ClientParityModel BuildModel(JsonObject modelNode) =>
        BuildClientParityModel(
            modelNode["Name"]!.GetValue<string>(),
            modelNode["Email"]!.GetValue<string>(),
            modelNode["Age"]!.GetValue<int>(),
            [.. modelNode["Tags"]!.AsArray().Select(static tag => tag!.GetValue<string>())]);

    private static ClientParityModel BuildClientParityModel(string name, string email, int age, List<string> tags) =>
        new() {
            Name = name,
            Email = email,
            Age = age,
            Tags = tags
        };

    private static ServiceProvider BuildLocalizationProvider() {
        var services = new ServiceCollection();
        services.AddSingleton(new LocalizationOptions { DefaultCulture = "en" });
        services.AddDefaultMessagePacks();
        return services.BuildServiceProvider();
    }

    private static string[] ReadManifestRules() =>
        [.. ReadManifest()["supportedRules"]!.AsArray()
            .Select(static rule => rule!.GetValue<string>())
            .OrderBy(static rule => rule, StringComparer.Ordinal)];

    private static JsonObject ReadManifest() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryRoot, "client", "rules-manifest.json")))!.AsObject();

    private static JsonObject ReadFixture() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(
            RepositoryRoot,
            "client",
            "test",
            "fixtures",
            "client-rules-parity.json")))!.AsObject();

    private static JsonObject FindCase(JsonObject fixture, string name) =>
        fixture["cases"]!.AsArray()
            .Select(static item => item!.AsObject())
            .Single(item => item["name"]!.GetValue<string>() == name);

    private static string RepositoryRoot {
        get {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while(directory is not null) {
                if(File.Exists(Path.Combine(directory.FullName, "Jeninnet.Validation.slnx"))) {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("Could not locate the repository root from the test output directory.");
        }
    }
}
