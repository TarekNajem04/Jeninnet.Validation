//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Rules.Age;

/// <summary>
/// Covers the calendar-age math, birthday boundaries, leap days, time-zone policy, nullable and
/// future values, the fixed <c>asOf</c> option, and <see cref="TimeProvider"/> resolution.
/// </summary>
[TestClass]
public sealed class AgeRuleTests {
    private static readonly DateOnly _asOf = new(2026, 6, 15);

    [TestMethod]
    public void MinimumAge_IsInclusiveOnTheBirthdayByDefault() {
        ValidationAssert.IsValid(RunMinimum(new DateOnly(2008, 6, 15), _asOf));
        ValidationAssert.IsValid(RunMinimum(new DateOnly(2008, 6, 14), _asOf));
        ValidationAssert.HasError(RunMinimum(new DateOnly(2008, 6, 16), _asOf), nameof(AgeModel.BirthDate));
    }

    [TestMethod]
    public void MinimumAge_IncludeTodayFalse_RequiresTheNextDay() {
        ValidationAssert.HasError(
            RunMinimum(new DateOnly(2008, 6, 15), _asOf, includeToday: false),
            nameof(AgeModel.BirthDate));
        ValidationAssert.IsValid(RunMinimum(new DateOnly(2008, 6, 14), _asOf, includeToday: false));
    }

    [TestMethod]
    public void MaximumAge_HonorsTheBirthdayPolicy() {
        ValidationAssert.HasError(
            RunMaximum(new DateOnly(1960, 6, 15), _asOf),
            nameof(AgeModel.BirthDate));
        ValidationAssert.IsValid(RunMaximum(new DateOnly(1961, 6, 15), _asOf));
        ValidationAssert.IsValid(RunMaximum(new DateOnly(1960, 6, 15), _asOf, includeToday: false));
        ValidationAssert.HasError(
            RunMaximum(new DateOnly(1960, 6, 14), _asOf, includeToday: false),
            nameof(AgeModel.BirthDate));
    }

    [TestMethod]
    public void LeapDay_IsObservedOnMarchFirstInNonLeapYears() {
        var birthDate = new DateOnly(2000, 2, 29);

        ValidationAssert.HasError(
            RunMinimum(birthDate, new DateOnly(2018, 2, 28)),
            nameof(AgeModel.BirthDate));
        ValidationAssert.IsValid(RunMinimum(birthDate, new DateOnly(2018, 3, 1)));
        ValidationAssert.IsValid(RunMaximum(birthDate, new DateOnly(2018, 2, 28), years: 17));
        ValidationAssert.HasError(
            RunMaximum(birthDate, new DateOnly(2018, 3, 1), years: 17),
            nameof(AgeModel.BirthDate));
    }

    [TestMethod]
    public void DateTimeOffset_UsesTheUtcDate() {
        // 2000-01-01T23:00:00-05:00 is 2000-01-02 in UTC.
        var value = new DateTimeOffset(2000, 1, 1, 23, 0, 0, TimeSpan.FromHours(-5));
        var rule = new MinimumAgeRule<OffsetModel, DateTimeOffset>(
            ValidatorFactory.Accessor<OffsetModel, DateTimeOffset>(
                static model => model.BirthDate, nameof(OffsetModel.BirthDate)),
            18,
            new DateOnly(2018, 1, 1),
            includeToday: true,
            message: null);

        ValidationAssert.HasError(RuleRunner.Run(rule, new OffsetModel { BirthDate = value }), nameof(OffsetModel.BirthDate));

        var validRule = new MinimumAgeRule<OffsetModel, DateTimeOffset>(
            ValidatorFactory.Accessor<OffsetModel, DateTimeOffset>(
                static model => model.BirthDate, nameof(OffsetModel.BirthDate)),
            18,
            new DateOnly(2018, 1, 2),
            includeToday: true,
            message: null);

        ValidationAssert.IsValid(RuleRunner.Run(validRule, new OffsetModel { BirthDate = value }));
    }

    [TestMethod]
    public void DateTime_LocalKind_IsConvertedToUtc() {
        var local = new DateTime(2000, 1, 2, 0, 30, 0, DateTimeKind.Local);
        var birthDate = DateOnly.FromDateTime(local.ToUniversalTime());
        var asOf = birthDate.AddYears(18);
        var rule = new MinimumAgeRule<DateTimeModel, DateTime>(
            ValidatorFactory.Accessor<DateTimeModel, DateTime>(
                static model => model.BirthDate, nameof(DateTimeModel.BirthDate)),
            18,
            asOf,
            includeToday: true,
            message: null);

        ValidationAssert.IsValid(RuleRunner.Run(rule, new DateTimeModel { BirthDate = local }));
    }

    [TestMethod]
    public void NullableValue_PassesAndFutureValueFails() {
        var rule = new MinimumAgeRule<AgeModel, DateOnly?>(
            ValidatorFactory.Accessor<AgeModel, DateOnly?>(
                static model => model.OptionalBirthDate, nameof(AgeModel.OptionalBirthDate)),
            18,
            _asOf,
            includeToday: true,
            message: null);

        ValidationAssert.IsValid(RuleRunner.Run(rule, new AgeModel { OptionalBirthDate = null }));
        ValidationAssert.HasError(
            RuleRunner.Run(rule, new AgeModel { OptionalBirthDate = _asOf.AddDays(1) }),
            nameof(AgeModel.OptionalBirthDate));
    }

    [TestMethod]
    public void DynamicRule_UsesTheContextTimeProvider() {
        var rule = new MinimumAgeRule<AgeModel, DateOnly>(
            ValidatorFactory.Accessor<AgeModel, DateOnly>(
                static model => model.BirthDate, nameof(AgeModel.BirthDate)),
            18,
            asOf: null,
            includeToday: true,
            message: null);

        ValidationAssert.HasError(
            RunWithProvider(rule, new AgeModel { BirthDate = new DateOnly(2008, 6, 16) }, new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero)),
            nameof(AgeModel.BirthDate));
        ValidationAssert.IsValid(
            RunWithProvider(rule, new AgeModel { BirthDate = new DateOnly(2008, 6, 16) }, new DateTimeOffset(2026, 6, 16, 0, 0, 0, TimeSpan.Zero)));
    }

    [TestMethod]
    public void Metadata_ExposesYearsIncludeTodayAndAsOf() {
        var rule = new MinimumAgeRule<AgeModel, DateOnly>(
            ValidatorFactory.Accessor<AgeModel, DateOnly>(
                static model => model.BirthDate, nameof(AgeModel.BirthDate)),
            18,
            _asOf,
            includeToday: false,
            message: null);

        var parameters = ((IRuleMetadataProvider)rule).GetMetadataParameters();

        MSTestAssertions.That(() => parameters["Years"].Should().Be(18));
        MSTestAssertions.That(() => parameters["IncludeToday"].Should().Be(false));
        MSTestAssertions.That(() => parameters["AsOf"].Should().Be("2026-06-15"));
    }

    [TestMethod]
    public void FluentRule_RejectsUnsupportedTypesAndNegativeYears() {
        Action unsupported = () => {
            var builder = new ValidatorRuleBuilder<TextAgeModel>([], []);
            builder.RuleFor(static model => model.Text, nameof(TextAgeModel.Text))
                   .MinimumAge(18);
        };
        Action negative = () => {
            var builder = new ValidatorRuleBuilder<AgeModel>([], []);
            builder.RuleFor(static model => model.BirthDate, nameof(AgeModel.BirthDate))
                   .MinimumAge(-1);
        };

        MSTestAssertions.That(() => unsupported.Should().ThrowExactly<NotSupportedException>());
        MSTestAssertions.That(() => negative.Should().ThrowExactly<ArgumentOutOfRangeException>());
    }

    [TestMethod]
    public void FluentNoMessageOverloads_ConfigureExpectedRules() {
        var descriptor = new FluentOverloadValidator().Describe();

        var birthDate = descriptor.RulesForMember(nameof(AgeModel.BirthDate)).Single();
        var optional = descriptor.RulesForMember(nameof(AgeModel.OptionalBirthDate)).Single();

        MSTestAssertions.That(() => birthDate.Kind.Should().Be("MinimumAge"));
        MSTestAssertions.That(() => birthDate.Parameters["IncludeToday"].Should().Be(false));
        MSTestAssertions.That(() => optional.Kind.Should().Be("MaximumAge"));
        MSTestAssertions.That(() => optional.Parameters["AsOf"].Should().Be("2026-06-15"));
        MSTestAssertions.That(() => optional.Parameters["IncludeToday"].Should().Be(false));
    }

    [TestMethod]
    public void FixedAgeValidator_AppearsInDescriptorsAndClientRules() {
        var descriptor = new FixedAgeValidator().Describe();
        var rule = descriptor.RulesForMember(nameof(AgeModel.BirthDate)).Single();

        MSTestAssertions.That(() => rule.Kind.Should().Be("MinimumAge"));
        MSTestAssertions.That(() => rule.Parameters["AsOf"].Should().Be("2026-06-15"));

        var json = ClientRulesWriter.WriteToString([descriptor]);
        MSTestAssertions.That(() => json.Should().Contain("\"rule\": \"MinimumAge\""));
        MSTestAssertions.That(() => json.Should().NotContain("\"serverOnly\": true"));
    }

    private static ValidationResult RunMinimum(
        DateOnly birthDate,
        DateOnly asOf,
        bool includeToday = true,
        int years = 18) {
        var rule = new MinimumAgeRule<AgeModel, DateOnly>(
            ValidatorFactory.Accessor<AgeModel, DateOnly>(
                static model => model.BirthDate, nameof(AgeModel.BirthDate)),
            years,
            asOf,
            includeToday,
            message: null);

        return RuleRunner.Run(rule, new AgeModel { BirthDate = birthDate });
    }

    private static ValidationResult RunMaximum(
        DateOnly birthDate,
        DateOnly asOf,
        bool includeToday = true,
        int years = 65) {
        var rule = new MaximumAgeRule<AgeModel, DateOnly>(
            ValidatorFactory.Accessor<AgeModel, DateOnly>(
                static model => model.BirthDate, nameof(AgeModel.BirthDate)),
            years,
            asOf,
            includeToday,
            message: null);

        return RuleRunner.Run(rule, new AgeModel { BirthDate = birthDate });
    }

    private static ValidationResult RunWithProvider(
        MinimumAgeRule<AgeModel, DateOnly> rule,
        AgeModel instance,
        DateTimeOffset now) {
        var collector = new ValidationErrorCollector();
        var context = new ValidationContext<AgeModel>(
            instance,
            MemberPath: string.Empty,
            ServiceProvider: new FixedServiceProvider(new FixedTimeProvider(now)));

        rule.Validate(in context, collector);
        return ValidationResult.FromErrors(collector);
    }

    internal sealed class AgeModel {
        public DateOnly BirthDate { get; set; }

        public DateOnly? OptionalBirthDate { get; set; }
    }

    internal sealed class OffsetModel {
        public DateTimeOffset BirthDate { get; set; }
    }

    internal sealed class DateTimeModel {
        public DateTime BirthDate { get; set; }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FixedServiceProvider(object service) : IServiceProvider {
        public object? GetService(Type serviceType) =>
            serviceType == typeof(TimeProvider) ? service : null;
    }

    private sealed class TextAgeModel {
        public string? Text { get; set; }
    }

    private sealed class FluentOverloadValidator : Validator<AgeModel> {
        protected override void Configure(ValidatorRuleBuilder<AgeModel> builder) {
            ArgumentNullException.ThrowIfNull(builder);

            builder.RuleFor(static model => model.BirthDate, nameof(AgeModel.BirthDate))
                   .MinimumAge(18, includeToday: false);

            builder.RuleFor(static model => model.OptionalBirthDate, nameof(AgeModel.OptionalBirthDate))
                   .MaximumAge(65, new DateOnly(2026, 6, 15), includeToday: false);
        }
    }

    private sealed class FixedAgeValidator : Validator<AgeModel> {
        protected override void Configure(ValidatorRuleBuilder<AgeModel> builder) {
            ArgumentNullException.ThrowIfNull(builder);

            builder.RuleFor(static model => model.BirthDate, nameof(AgeModel.BirthDate))
                   .MinimumAge(18, new DateOnly(2026, 6, 15), message: null);
        }
    }
}
