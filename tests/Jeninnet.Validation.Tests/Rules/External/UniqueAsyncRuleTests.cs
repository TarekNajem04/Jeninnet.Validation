//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Rules.External;

/// <summary>
/// Covers the optional async uniqueness rule: null/empty policy, cache behavior, update skip,
/// cancellation, infrastructure failures, and client classification.
/// </summary>
[TestClass]
public sealed class UniqueAsyncRuleTests {
    [TestMethod]
    public async Task UniqueAsync_ReportsAnExistingValueAsync() {
        var recorder = new ExternalCheckRecorder<string?> { Exists = true };
        var result = await RuleRunner.RunAsync(Rule(recorder), new Account { Email = "used@example.com" }, TestContext.CancellationToken);

        ValidationAssert.HasError(result, nameof(Account.Email));
        MSTestAssertions.That(() => recorder.CallCount.Should().Be(1));
    }

    [TestMethod]
    public async Task UniqueAsync_AcceptsAnAvailableValueAsync() {
        var recorder = new ExternalCheckRecorder<string?>();
        var result = await RuleRunner.RunAsync(Rule(recorder), new Account { Email = "free@example.com" }, TestContext.CancellationToken);

        ValidationAssert.IsValid(result);
        MSTestAssertions.That(() => recorder.Calls[0].Should().Be("free@example.com"));
    }

    [TestMethod]
    public async Task UniqueAsync_SkipsNullAndEmptyByDefaultAsync() {
        var recorder = new ExternalCheckRecorder<string?>();

        ValidationAssert.IsValid(await RuleRunner.RunAsync(Rule(recorder), new Account { Email = null }, TestContext.CancellationToken));
        ValidationAssert.IsValid(await RuleRunner.RunAsync(Rule(recorder), new Account { Email = "" }, TestContext.CancellationToken));
        MSTestAssertions.That(() => recorder.CallCount.Should().Be(0));
    }

    [TestMethod]
    public async Task UniqueAsync_CanCheckNullAndEmptyWhenConfiguredAsync() {
        var recorder = new ExternalCheckRecorder<string?> { Exists = true };
        var options = new ExternalCheckOptions { IgnoreNull = false, IgnoreEmptyString = false };
        var rule = Rule(recorder, options);

        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new Account { Email = null }, TestContext.CancellationToken),
            nameof(Account.Email));
        ValidationAssert.HasError(
            await RuleRunner.RunAsync(rule, new Account { Email = "" }, TestContext.CancellationToken),
            nameof(Account.Email));
        MSTestAssertions.That(() => recorder.CallCount.Should().Be(2));
    }

    [TestMethod]
    public async Task UniqueAsync_CachesOneLookupPerValidationWalkAsync() {
        var recorder = new ExternalCheckRecorder<string?>();
        var rule = Rule(recorder);
        var model = new Account { Email = "cached@example.com" };
        var rootData = new RootContextData();
        var context = new ValidationContext<Account>(model, MemberPath: string.Empty, RootData: rootData);
        var errors = new ValidationErrorCollector();

        await rule.ValidateAsync(context, errors, TestContext.CancellationToken);
        await rule.ValidateAsync(context, errors, TestContext.CancellationToken);

        MSTestAssertions.That(() => recorder.CallCount.Should().Be(1));
    }

    [TestMethod]
    public async Task UniqueAsync_CacheCanBeDisabledAsync() {
        var recorder = new ExternalCheckRecorder<string?>();
        var rule = Rule(recorder, new ExternalCheckOptions { CacheResults = false });
        var model = new Account { Email = "cached@example.com" };
        var rootData = new RootContextData();
        var context = new ValidationContext<Account>(model, MemberPath: string.Empty, RootData: rootData);
        var errors = new ValidationErrorCollector();

        await rule.ValidateAsync(context, errors, TestContext.CancellationToken);
        await rule.ValidateAsync(context, errors, TestContext.CancellationToken);

        MSTestAssertions.That(() => recorder.CallCount.Should().Be(2));
    }

    [TestMethod]
    public async Task UniqueAsync_SkipsTheLookupWhenTheValueIsUnchangedAsync() {
        var recorder = new ExternalCheckRecorder<string?>();
        var rule = Rule(recorder, originalValueSelector: static model => model.OriginalEmail);

        var unchanged = new Account { Email = "same@example.com", OriginalEmail = "same@example.com" };
        var changed = new Account { Email = "new@example.com", OriginalEmail = "old@example.com" };

        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, unchanged, TestContext.CancellationToken));
        ValidationAssert.IsValid(await RuleRunner.RunAsync(rule, changed, TestContext.CancellationToken));

        MSTestAssertions.That(() => recorder.CallCount.Should().Be(1));
        MSTestAssertions.That(() => recorder.Calls[0].Should().Be("new@example.com"));
    }

    [TestMethod]
    public async Task UniqueAsync_PropagatesCancellationAndInfrastructureFailuresAsync() {
        var recorder = new ExternalCheckRecorder<string?>();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        Func<Task> canceled = async () => await RuleRunner.RunAsync(
            Rule(recorder),
            new Account { Email = "x@example.com" },
            cancellation.Token);
        await canceled.Should().ThrowAsync<OperationCanceledException>();

        var failing = new UniqueAsyncRule<Account, string?>(
            ValidatorFactory.Accessor<Account, string?>(
                static model => model.Email, nameof(Account.Email)),
            static (_, _) => throw new InvalidOperationException("database down"),
            options: null,
            originalValueSelector: null,
            message: null);

        Func<Task> infrastructure = async () => await RuleRunner.RunAsync(
            failing,
            new Account { Email = "x@example.com" }, TestContext.CancellationToken);
        await infrastructure.Should().ThrowAsync<InvalidOperationException>();
    }

    [TestMethod]
    public async Task UniqueAsync_SharesTheCacheAcrossRulesUsingTheSameDelegateAsync() {
        var recorder = new ExternalCheckRecorder<string?>();
        Func<string?, CancellationToken, ValueTask<bool>> check = recorder.CheckAsync;
        var first = Rule(recorder, check: check);
        var second = Rule(recorder, check: check);
        var rootData = new RootContextData();
        var model = new Account { Email = "shared@example.com" };
        var context = new ValidationContext<Account>(model, MemberPath: string.Empty, RootData: rootData);
        var errors = new ValidationErrorCollector();

        await first.ValidateAsync(context, errors, TestContext.CancellationToken);
        await second.ValidateAsync(context, errors, TestContext.CancellationToken);

        MSTestAssertions.That(() => recorder.CallCount.Should().Be(1));
    }

    [TestMethod]
    public async Task UniqueAsync_IsServerOnlyInClientRulesAsync() {
        var recorder = new ExternalCheckRecorder<string?>();
        var descriptor = new ExternalValidator(recorder).Describe();
        var rule = descriptor.RulesForMember(nameof(Account.Email)).Single();

        MSTestAssertions.That(() => rule.Kind.Should().Be("UniqueAsync"));

        var json = ClientRulesWriter.WriteToString([descriptor]);
        MSTestAssertions.That(() => json.Should().Contain("\"serverOnly\": true"));
        MSTestAssertions.That(() => json.Should().Contain("\"reason\": \"externalCheck\""));
        MSTestAssertions.That(() => json.Should().Contain("\"messageKey\": \"UniqueAsync\""));
    }

    private static UniqueAsyncRule<Account, string?> Rule(
        ExternalCheckRecorder<string?> recorder,
        ExternalCheckOptions? options = null,
        Func<Account, string?>? originalValueSelector = null,
        Func<string?, CancellationToken, ValueTask<bool>>? check = null) =>
        new(
            ValidatorFactory.Accessor<Account, string?>(
                static model => model.Email, nameof(Account.Email)),
            check ?? recorder.CheckAsync,
            options,
            originalValueSelector,
            message: null);

    internal sealed class Account {
        public string? Email { get; set; }

        public string? OriginalEmail { get; set; }
    }

    private sealed class ExternalValidator(ExternalCheckRecorder<string?> recorder) : Validator<Account> {
        protected override void Configure(ValidatorRuleBuilder<Account> builder) {
            ArgumentNullException.ThrowIfNull(builder);

            builder.RuleFor(static model => model.Email, nameof(Account.Email))
                   .UniqueAsync(recorder.CheckAsync);
        }
    }

    public TestContext TestContext { get; set; } = null!;
}
