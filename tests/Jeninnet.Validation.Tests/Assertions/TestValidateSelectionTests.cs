//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Assertions;

// ---------------------------------------------------------------------------
// Domain stubs
// ---------------------------------------------------------------------------

internal sealed class SelectionModel {
    public string? Email { get; set; }
    public int Age { get; set; }
    public string? Note { get; set; }
}

internal sealed class SelectionValidator : Validator<SelectionModel> {
    protected override void Configure(ValidatorRuleBuilder<SelectionModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Email, nameof(SelectionModel.Email))
               .NotEmpty()
               .EmailAddress();

        builder.RuleSet("adult", adult => adult
            .RuleFor(static x => x.Age, nameof(SelectionModel.Age))
            .GreaterThan(17));

        builder.RuleSet("note", note => note
            .RuleFor(static x => x.Note, nameof(SelectionModel.Note))
            .NotEmpty());
    }
}

internal sealed class AsyncSelectionValidator : Validator<SelectionModel> {
    protected override void Configure(ValidatorRuleBuilder<SelectionModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleSet("async-email", email => email
            .RuleFor(static x => x.Email, nameof(SelectionModel.Email))
            .Must(
                static (value, _) => new ValueTask<bool>(value?.Contains('@', StringComparison.Ordinal) is true),
                "Email must contain '@'."));
    }
}

file sealed class EmailOnlySelector : IValidatorSelector {
    public bool CanExecute<T>(IValidationRuleDescriptor rule, string memberName, ValidationContext<T> context) {
        _ = rule;
        _ = context;

        return string.Equals(memberName, nameof(SelectionModel.Email), StringComparison.Ordinal);
    }
}

file sealed class NeverSelector : IValidatorSelector {
    public bool CanExecute<T>(IValidationRuleDescriptor rule, string memberName, ValidationContext<T> context) {
        _ = rule;
        _ = memberName;
        _ = context;

        return false;
    }
}

file sealed class PlainSyncValidator : ISyncValidator<SelectionModel> {
    public ValidationResult Validate(SelectionModel instance) => ValidationResult.Success;

    public ValidationResult Validate(SelectionModel instance, IEnumerable<string> ruleSets) => ValidationResult.Success;
}

// ---------------------------------------------------------------------------
// Assertions
// ---------------------------------------------------------------------------

[TestClass]
public sealed class TestValidateSelectionTests {
    private readonly SelectionValidator _validator = new();

    [TestMethod]
    public void TestValidate_WithRuleSet_RunsOnlyThatSet() {
        var test = _validator.TestValidate(
            new SelectionModel { Email = null, Age = 10, Note = null },
            ["adult"]);

        test.ShouldHaveValidationErrors().WithErrorCount(1);
        test.ShouldHaveValidationErrorFor(nameof(SelectionModel.Age)).WithCount(1);
        test.ShouldNotHaveValidationErrorFor(nameof(SelectionModel.Email))
            .ShouldNotHaveValidationErrorFor(nameof(SelectionModel.Note));
    }

    [TestMethod]
    public void TestValidate_WithDefaultRuleSet_RunsUngroupedRules() {
        var test = _validator.TestValidate(
            new SelectionModel { Email = "not-an-email", Age = 10, Note = null },
            ["default"]);

        test.ShouldHaveValidationErrorFor(nameof(SelectionModel.Email));
        test.ShouldNotHaveValidationErrorFor(nameof(SelectionModel.Age))
            .ShouldNotHaveValidationErrorFor(nameof(SelectionModel.Note));
    }

    [TestMethod]
    public void TestValidate_WithUnknownRuleSet_ThrowsSelectionException() {
        var act = () => _validator.TestValidate(new SelectionModel(), ["missing"]);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ValidationSelectionException>()
            .Which.Message.Should().Contain("'missing'"));
    }

    [TestMethod]
    public void TestValidate_WithEmptyRuleSets_ThrowsArgumentException() {
        var act = () => _validator.TestValidate(new SelectionModel(), Array.Empty<string>());

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentException>());
    }

    [TestMethod]
    public void TestValidate_WithNullRuleSets_ThrowsArgumentNullException() {
        IEnumerable<string> ruleSets = null!;
        var act = () => _validator.TestValidate(new SelectionModel(), ruleSets);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentNullException>());
    }

    [TestMethod]
    public void TestValidate_WithSelector_RunsOnlySelectedRules() {
        var test = _validator.TestValidate(
            new SelectionModel { Email = null, Age = 10, Note = null },
            new EmailOnlySelector());

        test.ShouldHaveValidationErrorFor(nameof(SelectionModel.Email));
        test.ShouldNotHaveValidationErrorFor(nameof(SelectionModel.Age))
            .ShouldNotHaveValidationErrorFor(nameof(SelectionModel.Note));
    }

    [TestMethod]
    public void TestValidate_WithSelectorMatchingNothing_ThrowsSelectionException() {
        var act = () => _validator.TestValidate(new SelectionModel(), new NeverSelector());

        MSTestAssertions.That(() => act.Should().ThrowExactly<ValidationSelectionException>()
            .Which.Message.Should().Contain(nameof(NeverSelector)));
    }

    [TestMethod]
    public void TestValidate_WithNullSelector_ThrowsArgumentNullException() {
        IValidatorSelector selector = null!;
        var act = () => _validator.TestValidate(new SelectionModel(), selector);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentNullException>());
    }

    [TestMethod]
    public void TestValidate_WithRuleSet_ValidatorWithoutOptionsSupport_ThrowsNotSupported() {
        var act = () => new PlainSyncValidator().TestValidate(new SelectionModel(), ["adult"]);

        MSTestAssertions.That(() => act.Should().ThrowExactly<NotSupportedException>()
            .Which.Message.Should().Contain(nameof(IValidationOptionsValidator<SelectionModel>)));
    }

    [TestMethod]
    public async Task TestValidateAsync_WithRuleSet_RunsOnlyThatSet() {
        var validator = new AsyncSelectionValidator();
        var test = await validator.TestValidateAsync(
            new SelectionModel { Email = "invalid" },
            ["async-email"],
            TestContext?.CancellationToken ?? CancellationToken.None);

        test.ShouldHaveValidationErrorFor(nameof(SelectionModel.Email))
            .ContainingMessage("'@'");
    }

    [TestMethod]
    public async Task TestValidateAsync_WithSelectorMatchingNothing_ThrowsSelectionException() {
        var validator = new AsyncSelectionValidator();

        var act = async () => await validator.TestValidateAsync(
            new SelectionModel { Email = "invalid" },
            new NeverSelector(),
            TestContext?.CancellationToken ?? CancellationToken.None);

        await MSTestAssertions.ThatAsync(async () => await act.Should().ThrowAsync<ValidationSelectionException>());
    }

    public TestContext TestContext { get; set; } = null!;
}
