//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Rules.Dynamic.Tests;

/// <summary>
/// Tests for JSON-driven dynamic rule building.
/// </summary>
[TestClass]
public sealed class DynamicRuleRegistryTests {
    private sealed class Customer {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public int Age { get; set; }
        public decimal? Score { get; set; }
    }

    [TestMethod]
    public void BuildValidator_StringRules_Validates() {
        var registry = new DynamicRuleRegistry<Customer>()
            .Property(static x => x.Name, nameof(Customer.Name))
            .Property(static x => x.Email, nameof(Customer.Email));

        const string json = """
            {
              "rules": [
                { "property": "Name", "kind": "NotEmpty" },
                { "property": "Name", "kind": "MaximumLength", "max": 10 },
                { "property": "Email", "kind": "Email" }
              ]
            }
            """;

        var validator = registry.BuildValidator(json);

        var invalid = validator.Validate(new Customer { Name = "", Email = "not-an-email" });
        MSTestAssertions.That(() => invalid.IsValid.Should().BeFalse());
        MSTestAssertions.That(() => invalid.Errors.Should().Contain(e => e.MemberName == "Name"));
        MSTestAssertions.That(() => invalid.Errors.Should().Contain(e => e.MemberName == "Email"));

        var valid = validator.Validate(new Customer { Name = "Alice", Email = "alice@example.com" });
        MSTestAssertions.That(() => valid.IsValid.Should().BeTrue());
    }

    [TestMethod]
    public void BuildValidator_NumericRules_Validates() {
        var registry = new DynamicRuleRegistry<Customer>()
            .Property(static x => x.Age, nameof(Customer.Age))
            .Property(static x => x.Score, nameof(Customer.Score));

        const string json = """
            {
              "rules": [
                { "property": "Age", "kind": "InclusiveBetween", "from": 0, "to": 120 },
                { "property": "Score", "kind": "GreaterThan", "value": 0 }
              ]
            }
            """;

        var validator = registry.BuildValidator(json);

        var invalid = validator.Validate(new Customer { Age = -1, Score = 0m });
        MSTestAssertions.That(() => invalid.IsValid.Should().BeFalse());
        MSTestAssertions.That(() => invalid.Errors.Should().Contain(e => e.MemberName == "Age"));
        MSTestAssertions.That(() => invalid.Errors.Should().Contain(e => e.MemberName == "Score"));

        var valid = validator.Validate(new Customer { Age = 30, Score = 1.5m });
        MSTestAssertions.That(() => valid.IsValid.Should().BeTrue());
    }

    [TestMethod]
    public void BuildValidator_UnregisteredProperty_Throws() {
        var registry = new DynamicRuleRegistry<Customer>();
        const string json = """{ "rules": [ { "property": "Name", "kind": "NotEmpty" } ] }""";

        Action act = () => registry.BuildValidator(json);

        MSTestAssertions.That(() => act.Should().Throw<InvalidOperationException>());
    }

    [TestMethod]
    public void BuildValidator_UnsupportedKind_Throws() {
        var registry = new DynamicRuleRegistry<Customer>()
            .Property(static x => x.Name, nameof(Customer.Name));
        const string json = """{ "rules": [ { "property": "Name", "kind": "UnknownKind" } ] }""";

        Action act = () => registry.BuildValidator(json);

        MSTestAssertions.That(() => act.Should().Throw<InvalidOperationException>());
    }

    [TestMethod]
    public void BuildValidator_InvalidJson_Throws() {
        var registry = new DynamicRuleRegistry<Customer>();

        Action act = () => registry.BuildValidator("{ bad json");

        MSTestAssertions.That(() => act.Should().Throw<System.Text.Json.JsonException>());
    }

    [TestMethod]
    public void BuildValidator_StringRuleKinds_Validates() {
        var registry = new DynamicRuleRegistry<Customer>()
            .Property(static x => x.Name, nameof(Customer.Name))
            .Property(static x => x.Email, nameof(Customer.Email));

        const string json = """
            {
              "rules": [
                { "property": "Name", "kind": "NotNull" },
                { "property": "Name", "kind": "MinimumLength", "min": 2 },
                { "property": "Name", "kind": "Length", "min": 2, "max": 20 },
                { "property": "Name", "kind": "ExactLength", "length": 5 },
                { "property": "Email", "kind": "Regex", "pattern": "^.+@.+$" },
                { "property": "Email", "kind": "Url" },
                { "property": "Email", "kind": "CreditCard" }
              ]
            }
            """;

        var validator = registry.BuildValidator(json);
        var invalid = validator.Validate(new Customer { Name = "A", Email = "bad" });

        MSTestAssertions.That(() => invalid.IsValid.Should().BeFalse());
    }

    [TestMethod]
    public void BuildValidator_ComparableRuleKinds_Validates() {
        var registry = new DynamicRuleRegistry<Customer>()
            .Property(static x => x.Age, nameof(Customer.Age))
            .Property(static x => x.Score, nameof(Customer.Score));

        const string json = """
            {
              "rules": [
                { "property": "Age", "kind": "Equal", "value": 30 },
                { "property": "Age", "kind": "NotEqual", "value": 0 },
                { "property": "Age", "kind": "GreaterThanOrEqual", "value": 18 },
                { "property": "Age", "kind": "LessThan", "value": 130 },
                { "property": "Age", "kind": "LessThanOrEqual", "value": 120 },
                { "property": "Age", "kind": "ExclusiveBetween", "from": 17, "to": 121 },
                { "property": "Score", "kind": "NotNull" }
              ]
            }
            """;

        var validator = registry.BuildValidator(json);
        var valid = validator.Validate(new Customer { Age = 30, Score = 1m });
        var invalid = validator.Validate(new Customer { Age = 10, Score = null });

        MSTestAssertions.That(() => valid.IsValid.Should().BeTrue());
        MSTestAssertions.That(() => invalid.IsValid.Should().BeFalse());
    }

    [TestMethod]
    public void BuildValidator_InvalidDocumentShapes_Throw() {
        var registry = new DynamicRuleRegistry<Customer>().Property(static x => x.Name, nameof(Customer.Name));

        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("[]"))).Should().Throw<InvalidOperationException>());
        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("{}"))).Should().Throw<InvalidOperationException>());
        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("""{ "rules": [1] }"""))).Should().Throw<InvalidOperationException>());
        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("""{ "rules": [ { "kind": "NotEmpty" } ] }"""))).Should().Throw<InvalidOperationException>());
        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("""{ "rules": [ { "property": "Name" } ] }"""))).Should().Throw<InvalidOperationException>());
    }

    [TestMethod]
    public void BuildValidator_InvalidRuleDefinitions_Throw() {
        var registry = new DynamicRuleRegistry<Customer>()
            .Property(static x => x.Name, nameof(Customer.Name))
            .Property(static x => x.Age, nameof(Customer.Age));

        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("""{ "rules": [ { "property": "Name", "kind": "MaximumLength" } ] }"""))).Should().Throw<InvalidOperationException>());
        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("""{ "rules": [ { "property": "Age", "kind": "GreaterThan" } ] }"""))).Should().Throw<InvalidOperationException>());
        MSTestAssertions.That(() => ((Action)(() => registry.BuildValidator("""{ "rules": [ { "property": "Age", "kind": "Nope", "value": 1 } ] }"""))).Should().Throw<InvalidOperationException>());
    }
}
