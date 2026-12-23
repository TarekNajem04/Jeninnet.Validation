//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Tests.Core;

// ---------------------------------------------------------------------------
// Models and validators
// ---------------------------------------------------------------------------

internal sealed class AllocationModel {
    public string? Name { get; set; }
    public int Age { get; set; }
}

file sealed class AllocationModelValidator : Validator<AllocationModel> {
    protected override void Configure(ValidatorRuleBuilder<AllocationModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Name, nameof(AllocationModel.Name))
               .NotEmpty();

        builder.RuleFor(static x => x.Age, nameof(AllocationModel.Age))
               .InclusiveBetween(18, 99);
    }
}

internal sealed class NestedAllocationModel {
    public AllocationModel? Child { get; set; }
}

file sealed class NestedAllocationModelValidator : Validator<NestedAllocationModel> {
    protected override void Configure(ValidatorRuleBuilder<NestedAllocationModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Child, nameof(NestedAllocationModel.Child))
               .ChildRules(child =>
                   child.RuleFor(static x => x.Name, nameof(AllocationModel.Name))
                        .NotEmpty());
    }
}

internal sealed class AsyncAllocationModel {
    public string? Name { get; set; }
}

file sealed class AsyncAllocationModelValidator : Validator<AsyncAllocationModel> {
    protected override void Configure(ValidatorRuleBuilder<AsyncAllocationModel> builder) {
        ArgumentNullException.ThrowIfNull(builder);

        builder.RuleFor(static x => x.Name, nameof(AsyncAllocationModel.Name))
               .Must(static async (value, cancellationToken) => {
                   await Task.Yield();
                   cancellationToken.ThrowIfCancellationRequested();
                   return value == "ok";
               });
    }
}

// ---------------------------------------------------------------------------
// Tests
// ---------------------------------------------------------------------------

[TestClass]
public sealed class AllocationAndConcurrencyTests {
    /// <summary>
    /// The no-hook hot path stays allocation-neutral; hook-context work is exercised by
    /// <see cref="Jeninnet.Validation.Tests.Fluent.LifecycleHookTests"/>.
    /// </summary>
    [TestMethod]
    public void Validate_HappyPath_DoesNotAllocateAfterWarmup() {
        var validator = new AllocationModelValidator();
        var model = new AllocationModel { Name = "Valid", Age = 25 };

        var allocated = MeasureAllocatedBytes(() => validator.Validate(model));

#if DEBUG
        // Debug codegen allocates the pooled collector per call; Release is zero.
        const int maximumAllocated = 32 * 1_000;
#else
        const int maximumAllocated = 0;
#endif
        MSTestAssertions.That(() => (allocated <= maximumAllocated).Should().BeTrue(
            $"the happy path should not allocate beyond the pooled budget, but allocated {allocated} bytes"));
    }

    [TestMethod]
    [DoNotParallelize]
    public void Validate_InvalidPath_StaysWithinReviewedAllocationBudget() {
        var validator = new AllocationModelValidator();
        var invalid = new AllocationModel { Name = "", Age = 100 };

        var allocated = MeasureAllocatedBytes(() => _ = validator.Validate(invalid));

#if DEBUG
        // Debug codegen rents the pooled collector differently; keep only a runaway guard.
        const int maximumAllocated = 64 * 1_000 * 1_000;
#else
        // Two errors (NotEmpty + InclusiveBetween) measured at 1,128 B/op on .NET 10.0.15.
        // The ceiling catches a return to the two-dictionary path (about 2,100 B/op).
        const int maximumAllocated = 1_600 * 1_000;
#endif
        MSTestAssertions.That(() => (allocated <= maximumAllocated).Should().BeTrue(
            $"the invalid path should stay within the reviewed allocation budget, but allocated {allocated} bytes"));
    }

    /// <summary>
    /// Warms the hot path up for 1,000 calls, then measures the bytes one further 1,000-call
    /// sequence allocates — always on a dedicated thread.
    /// <para>
    /// A dedicated thread is mandatory: this assembly parallelizes at method level, so a test
    /// normally executes on a thread-pool thread. During the measured window another test's
    /// continuation (for example an awaited <c>ValidateAsync</c> from a sibling test) can be
    /// scheduled onto that same thread, and its bytes are then charged to this measurement —
    /// the cause of the intermittent zero-budget failures on the non-Windows CI runners.
    /// No thread-pool work can ever run on the thread created here, so the measurement sees
    /// only the hot path under test. The budget itself is unchanged: zero in Release.
    /// </para>
    /// </summary>
    /// <param name="call">One hot-path validation call to warm up and then measure.</param>
    /// <returns>The bytes the dedicated thread allocated during the measured window.</returns>
    private static long MeasureAllocatedBytes(Action call) {
        ArgumentNullException.ThrowIfNull(call);

        var allocated = 0L;
        var measurementThread = new Thread(() => {
            for(var i = 0; i < WARMUP_CALLS; i++) {
                call();
            }

            var before = GC.GetAllocatedBytesForCurrentThread();

            for(var i = 0; i < MEASURED_CALLS; i++) {
                call();
            }

            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        }) {
            IsBackground = true,
            Name = "Jeninnet.Validation.AllocationMeasurement",
        };

        measurementThread.Start();
        measurementThread.Join();

        return allocated;
    }

    /// <summary>Calls executed before the measured window so JIT tier-up and lazy first-use
    /// initialization settle outside the measurement.</summary>
    private const int WARMUP_CALLS = 1_000;

    /// <summary>Calls inside the measured window; the asserted budget applies to this window.</summary>
    private const int MEASURED_CALLS = 1_000;

    [TestMethod]
    public void Validate_InvalidPathAcrossThreads_DoesNotLeakErrors() {
        var validator = new AllocationModelValidator();
        var invalid = new AllocationModel { Name = "", Age = 100 };
        var expected = validator.Validate(invalid).Errors.Count;
        var failures = 0;

        Parallel.For(0, 10_000, _ => {
            var result = validator.Validate(invalid);

            if(result.Errors.Count != expected) {
                Interlocked.Increment(ref failures);
            }
        });

        MSTestAssertions.That(() => expected.Should().Be(2));
        MSTestAssertions.That(() => failures.Should().Be(0));
    }

    [TestMethod]
    public void Validate_NestedValidators_RepeatedCallsAreStable() {
        var validator = new NestedAllocationModelValidator();
        var invalid = new NestedAllocationModel { Child = new AllocationModel { Name = "", Age = 25 } };
        var valid = new NestedAllocationModel { Child = new AllocationModel { Name = "ok", Age = 25 } };

        for(var i = 0; i < 1_000; i++) {
            MSTestAssertions.That(() => validator.Validate(invalid).Errors.Should().HaveCount(1));
            MSTestAssertions.That(() => validator.Validate(valid).IsValid.Should().BeTrue());
        }
    }

    [TestMethod]
    public async Task ValidateAsync_AfterContinuation_DoesNotLeakErrorsAsync() {
        var validator = new AsyncAllocationModelValidator();
        var invalid = new AsyncAllocationModel { Name = "bad" };
        var valid = new AsyncAllocationModel { Name = "ok" };

        for(var i = 0; i < 1_000; i++) {
            var invalidResult = await validator.ValidateAsync(invalid, TestCancellation);
            var validResult = await validator.ValidateAsync(valid, TestCancellation);

            MSTestAssertions.That(() => invalidResult.Errors.Should().HaveCount(1));
            MSTestAssertions.That(() => validResult.IsValid.Should().BeTrue());
        }
    }

    private CancellationToken TestCancellation => TestContext?.CancellationToken ?? CancellationToken.None;

    public TestContext TestContext { get; set; } = null!;
}
