//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Sanitization;

internal sealed record CopyPerson(string? Name, string? Code, IList<string?>? Tags);

internal readonly record struct CopyPoint(string? Label);

file sealed class CopyPersonValidator : Validator<CopyPerson> {
    protected override void Configure(ValidatorRuleBuilder<CopyPerson> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static model => model.Name, nameof(CopyPerson.Name))
               .NotEmpty();

        builder.SanitizeCopy(static model => model with {
            Name = Sanitize.Trim(model.Name),
            Code = Sanitize.ToUpperInvariant(model.Code),
            Tags = Sanitize.EachElement(Sanitize.Trim)(model.Tags)
        });
    }
}

file sealed class NoCopyValidator : Validator<CopyPerson> {
    protected override void Configure(ValidatorRuleBuilder<CopyPerson> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static model => model.Name, nameof(CopyPerson.Name))
               .NotEmpty();
    }
}

file sealed class CopyPointValidator : Validator<CopyPoint> {
    protected override void Configure(ValidatorRuleBuilder<CopyPoint> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.SanitizeCopy(static model => model with {
            Label = Sanitize.Trim(model.Label)
        });
    }
}

[TestClass]
public sealed class CopySanitizationTests {
    [TestMethod]
    public void SanitizeCopy_ReturnsANewRecordAndLeavesTheOriginalUntouched() {
        var original = new CopyPerson("  Ada  ", "abc", ["  x  ", null]);
        var validator = new CopyPersonValidator();

        var copy = validator.Sanitize(original);

        MSTestAssertions.That(() => ReferenceEquals(copy, original).Should().BeFalse());
        MSTestAssertions.That(() => original.Name.Should().Be("  Ada  "));
        MSTestAssertions.That(() => original.Code.Should().Be("abc"));
        MSTestAssertions.That(() => copy.Name.Should().Be("Ada"));
        MSTestAssertions.That(() => copy.Code.Should().Be("ABC"));
        MSTestAssertions.That(() => copy.Tags![0].Should().Be("x"));
        MSTestAssertions.That(() => copy.Tags![1].Should().BeNull());
    }

    [TestMethod]
    public void ValidationDoesNotMutateTheOriginal_AndTheCopyIsValidated() {
        var original = new CopyPerson(string.Empty, "abc", null);
        var validator = new CopyPersonValidator();

        ValidationAssert.HasError(validator.Validate(original), nameof(CopyPerson.Name));

        var copy = validator.Sanitize(original);
        ValidationAssert.HasError(validator.Validate(copy), nameof(CopyPerson.Name));
        MSTestAssertions.That(() => original.Name.Should().BeEmpty());
        MSTestAssertions.That(() => copy.Name.Should().BeEmpty());
    }

    [TestMethod]
    public void SanitizeCopy_IsIdempotent() {
        var validator = new CopyPersonValidator();
        var first = validator.Sanitize(new CopyPerson("  Ada  ", "abc", ["  x  "]));

        var second = validator.Sanitize(first);

        MSTestAssertions.That(() => second.Name.Should().Be(first.Name));
        MSTestAssertions.That(() => second.Code.Should().Be(first.Code));
        MSTestAssertions.That(() => second.Tags![0].Should().Be(first.Tags![0]));
    }

    [TestMethod]
    public void ValidatorWithoutCopySteps_ReturnsTheSameInstance() {
        var original = new CopyPerson("Ada", "abc", null);

        var copy = new NoCopyValidator().Sanitize(original);

        MSTestAssertions.That(() => ReferenceEquals(copy, original).Should().BeTrue());
    }

    [TestMethod]
    public void RecordStructCopy_ReturnsATrimmedValue() {
        var original = new CopyPoint("  Ada  ");

        var copy = new CopyPointValidator().Sanitize(original);

        MSTestAssertions.That(() => original.Label.Should().Be("  Ada  "));
        MSTestAssertions.That(() => copy.Label.Should().Be("Ada"));
    }

    [TestMethod]
    public void MemberCopyStep_ReturnsANewRecordOnlyWhenTheValueChanged() {
        var step = Sanitizers.MemberCopy<CopyPerson, string?>(
            static model => model.Name,
            nameof(CopyPerson.Name),
            static (model, value) => model with { Name = value },
            Sanitize.Trim);

        var original = new CopyPerson("Ada", "abc", null);
        var unchanged = step.Sanitize(original);
        var changed = step.Sanitize(new CopyPerson("  Ada  ", "abc", null));

        MSTestAssertions.That(() => ReferenceEquals(unchanged, original).Should().BeTrue());
        MSTestAssertions.That(() => changed.Name.Should().Be("Ada"));
    }
}
