//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.ClientRules;

internal sealed class FormAddress {
    public string? City { get; set; }
    public string? PostalCode { get; set; }
}

internal enum FormKind {
    Personal = 0,
    Business = 1
}

internal sealed class FormContact {
    public string? Name { get; set; }
    public string? Email { get; set; }
    public int? Age { get; set; }
    public FormKind Kind { get; set; }
    public FormAddress? Address { get; set; }
    public List<FormAddress>? Addresses { get; set; }
}

file sealed class FormAddressValidator : Validator<FormAddress> {
    protected override void Configure(ValidatorRuleBuilder<FormAddress> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.City, nameof(FormAddress.City))
               .NotEmpty();
        builder.RuleFor(static x => x.PostalCode, nameof(FormAddress.PostalCode)).NotEmpty();
    }
}

file sealed class FormContactValidator : Validator<FormContact> {
    protected override void Configure(ValidatorRuleBuilder<FormContact> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Name, nameof(FormContact.Name))
               .NotEmpty();
        builder.RuleFor(static x => x.Email, nameof(FormContact.Email)).EmailAddress();
        builder.RuleFor(static x => x.Age, nameof(FormContact.Age)).InclusiveBetween(18, 120);
        builder.RuleFor(static x => x.Kind, nameof(FormContact.Kind)).NotNull();
        builder.RuleFor(static x => x.Address, nameof(FormContact.Address))
               .SetValidator(new FormAddressValidator());
        builder.RuleFor(static x => x.Addresses, nameof(FormContact.Addresses))
               .ForEach(new FormAddressValidator());
    }
}

[TestClass]
public sealed class FormSchemaTests {
    [TestMethod]
    public void Write_ProjectsFlatFieldsWithHintsAndRequiredState() {
        var json = FormSchemaWriter.WriteProviders([new FormContactValidator()]);
        var form = SingleForm(json);

        MSTestAssertions.That(() => form["validator"]!.GetValue<string>().Should().Be(typeof(FormContactValidator).FullName));
        MSTestAssertions.That(() => form["model"]!.GetValue<string>().Should().Be(typeof(FormContact).FullName));

        var name = Field(form, "Name");
        MSTestAssertions.That(() => name["required"]!.GetValue<bool>().Should().BeTrue());
        MSTestAssertions.That(() => name["input"]!.GetValue<string>().Should().Be("text"));

        var email = Field(form, "Email");
        MSTestAssertions.That(() => email["required"]!.GetValue<bool>().Should().BeFalse());
        MSTestAssertions.That(() => email["input"]!.GetValue<string>().Should().Be("email"));

        var age = Field(form, "Age");
        MSTestAssertions.That(() => age["input"]!.GetValue<string>().Should().Be("number"));

        var kind = Field(form, "Kind");
        MSTestAssertions.That(() => kind["input"]!.GetValue<string>().Should().Be("select"));
    }

    [TestMethod]
    public void Write_ProjectsNestedGroupsAndCollectionItems() {
        var json = FormSchemaWriter.WriteProviders([new FormContactValidator()]);
        var form = SingleForm(json);

        var address = Field(form, "Address");
        MSTestAssertions.That(() => address["input"]!.GetValue<string>().Should().Be("group"));
        MSTestAssertions.That(() => address["fields"]!.AsArray().Count.Should().Be(2));
        MSTestAssertions.That(() => NestedField(address, "City")["name"]!.GetValue<string>().Should().Be("City"));

        var addresses = Field(form, "Addresses");
        MSTestAssertions.That(() => addresses["input"]!.GetValue<string>().Should().Be("list"));
        var itemFields = addresses["items"]!["fields"]!.AsArray();
        MSTestAssertions.That(() => itemFields
            .Select(static node => node!["path"]!.GetValue<string>())
            .Should()
            .Contain("Addresses[].City"));
        MSTestAssertions.That(() => itemFields
            .Select(static node => node!["path"]!.GetValue<string>())
            .Should()
            .Contain("Addresses[].PostalCode"));
    }

    [TestMethod]
    public void Write_UsesDisplayNameFromDescriptor() {
        var descriptor = new ValidationDescriptor(
            "LabelValidator",
            [
                new ValidationMemberDescriptor(
                    "Name",
                    [new ValidationRuleDescriptor("NotEmpty", displayName: "Full name")])
            ]);

        var field = Field(SingleForm(FormSchemaWriter.Write([descriptor])), "Name");

        MSTestAssertions.That(() => field["label"]!.GetValue<string>().Should().Be("Full name"));
    }

    [TestMethod]
    public void Write_HonorsExplicitFieldHints() {
        var options = new FormSchemaOptions();
        options.Hints["Email"] = new FormFieldHint {
            Label = "Work email",
            Input = "text",
            ReadOnly = true,
            Visible = false
        };

        var json = FormSchemaWriter.WriteProviders([new FormContactValidator()], options);
        var email = Field(SingleForm(json), "Email");

        MSTestAssertions.That(() => email["label"]!.GetValue<string>().Should().Be("Work email"));
        MSTestAssertions.That(() => email["input"]!.GetValue<string>().Should().Be("text"));
        MSTestAssertions.That(() => email["readOnly"]!.GetValue<bool>().Should().BeTrue());
        MSTestAssertions.That(() => email["visible"]!.GetValue<bool>().Should().BeFalse());
    }

    [TestMethod]
    public void Write_MarksTimeDependentRulesServerOnly() {
        var descriptor = new ValidationDescriptor(
            "TimeValidator",
            [
                new ValidationMemberDescriptor(
                    "BirthDate",
                    [new ValidationRuleDescriptor("MinimumAge")])
            ]);

        var json = FormSchemaWriter.Write([descriptor]);
        var field = Field(SingleForm(json), "BirthDate");

        MSTestAssertions.That(() => field["serverOnly"]!.GetValue<bool>().Should().BeTrue());
        MSTestAssertions.That(() => field["serverOnlyReasons"]!.AsArray()[0]!.GetValue<string>().Should().Be("timeDependent"));
        MSTestAssertions.That(() => field["clientRules"]!.AsArray()[0]!["serverOnly"]!.GetValue<bool>().Should().BeTrue());
    }

    [TestMethod]
    public void Write_DoesNotClaimMixedFieldsAreEntirelyServerOnly() {
        var descriptor = new ValidationDescriptor(
            "MixedValidator",
            [
                new ValidationMemberDescriptor(
                    "Value",
                    [
                        new ValidationRuleDescriptor("NotEmpty"),
                        new ValidationRuleDescriptor("MinimumAge")
                    ])
            ]);

        var field = Field(SingleForm(FormSchemaWriter.Write([descriptor])), "Value");

        MSTestAssertions.That(() => field["serverOnly"]!.GetValue<bool>().Should().BeFalse());
        MSTestAssertions.That(() => field["serverOnlyReasons"]!.AsArray()
            .Select(static node => node!.GetValue<string>())
            .Should()
            .Contain("timeDependent"));
    }

    [TestMethod]
    public void Write_StopsNestedExpansionAtMaxDepth() {
        var inner = new ValidationDescriptor(
            "InnerValidator",
            [new ValidationMemberDescriptor("Value", [new ValidationRuleDescriptor("NotEmpty")])]);
        var outer = new ValidationDescriptor(
            "OuterValidator",
            [
                new ValidationMemberDescriptor(
                    "Child",
                    [new ValidationRuleDescriptor("Nested", nestedDescriptor: inner)])
            ]);

        var field = Field(SingleForm(FormSchemaWriter.Write([outer], new FormSchemaOptions { MaxDepth = 0 })), "Child");

        MSTestAssertions.That(() => field["serverOnly"]!.GetValue<bool>().Should().BeTrue());
        MSTestAssertions.That(() => field.ContainsKey("fields").Should().BeFalse());
        MSTestAssertions.That(() => field["serverOnlyReasons"]!.AsArray()
            .Select(static node => node!.GetValue<string>())
            .Should()
            .Contain("nestedDepth"));
    }

    [TestMethod]
    public void Write_FiltersIncludedValidators() {
        var options = new FormSchemaOptions();
        options.ClientRules.IncludedValidators.Add("NotTheValidator");

        var json = FormSchemaWriter.WriteProviders([new FormContactValidator()], options);

        MSTestAssertions.That(() => json["forms"]!.AsArray().Count.Should().Be(0));
    }

    [TestMethod]
    public void Write_IsDeterministic() {
        var first = FormSchemaWriter.WriteProvidersToString([new FormContactValidator()]);
        var second = FormSchemaWriter.WriteProvidersToString([new FormContactValidator()]);

        MSTestAssertions.That(() => first.Should().Be(second));
    }

    [TestMethod]
    public void Write_RejectsNullDescriptorsAndInvalidOptions() {
        MSTestAssertions.That(
            () => Invoking(() => FormSchemaWriter.Write([null!]))
                .Should()
                .Throw<ArgumentException>());
        MSTestAssertions.That(
            () => Invoking(() => FormSchemaWriter.WriteProviders(
                    [new FormContactValidator()],
                    new FormSchemaOptions { MaxDepth = -1 }))
                .Should()
                .Throw<ArgumentException>());
        MSTestAssertions.That(
            () => Invoking(() => FormSchemaWriter.WriteProviders(
                    [new FormContactValidator()],
                    new FormSchemaOptions { SchemaVersion = " " }))
                .Should()
                .Throw<ArgumentException>());
    }

    private static JsonObject SingleForm(JsonObject json) =>
        json["forms"]!.AsArray()[0]!.AsObject();

    private static JsonObject Field(JsonObject form, string name) =>
        form["fields"]!.AsArray()
            .Select(static node => node!.AsObject())
            .Single(field => field["name"]!.GetValue<string>() == name);

    private static JsonObject NestedField(JsonObject field, string name) =>
        field["fields"]!.AsArray()
            .Select(static node => node!.AsObject())
            .Single(nested => nested["name"]!.GetValue<string>() == name);
}
