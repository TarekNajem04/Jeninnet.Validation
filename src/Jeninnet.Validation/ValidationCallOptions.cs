//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation;

/// <summary>
/// Per-call validation options: rule-set selection, class-level cascade override, and fail-fast.
/// </summary>
public sealed record ValidationCallOptions {
    /// <summary>
    /// Gets the rule sets to apply. When <see langword="null"/> or empty, all rules run, including
    /// rules in named sets. Pass <c>["default"]</c> to run only ungrouped rules, or set
    /// <see cref="IncludeAllRuleSets"/> to select every set explicitly.
    /// </summary>
    public IEnumerable<string>? RuleSets { get; init; }

    /// <summary>
    /// Gets a value indicating whether every named rule set is selected for this call. Explicit
    /// <see cref="RuleSets"/> selection is bypassed; <see cref="ExcludeRuleSets"/> still applies.
    /// </summary>
    public bool IncludeAllRuleSets { get; init; }

    /// <summary>
    /// Gets a value indicating whether a failed validation throws <see cref="ValidationException"/>
    /// instead of returning the failed result. The exception contains all collected errors.
    /// </summary>
    public bool ThrowOnFailures { get; init; }

    /// <summary>
    /// Gets the class-level cascade mode for this call, overriding the validator's
    /// <c>ClassLevelCascadeMode</c>. Rule-level cascade modes still take precedence within a member.
    /// </summary>
    public CascadeMode? CascadeMode { get; init; }

    /// <summary>
    /// Gets a value indicating whether validation stops at the first error, total. When
    /// <see langword="true"/>, rule groups stop internally at their first failure and the remaining
    /// members (including the async phase after a sync failure) are skipped.
    /// </summary>
    public bool FailFast { get; init; }

    /// <summary>
    /// Gets the member paths to include. When non-null, only rules whose member path matches a
    /// listed path are evaluated; an empty collection evaluates nothing. A path may target a leaf
    /// (<c>Address.City</c>), a collection index (<c>Lines[2].Quantity</c>), a dictionary key
    /// (<c>Orders["A-100"].Total</c>), or use <c>[]</c>/<c>[*]</c> as an index wildcard. Matching
    /// is ordinal.
    /// </summary>
    public IReadOnlyCollection<string>? IncludeProperties { get; init; }

    /// <summary>
    /// Gets the member paths to exclude. Exclusion wins over inclusion. Paths use the same syntax
    /// as <see cref="IncludeProperties"/>; excluding a leaf does not exclude its containing
    /// collection or object rule. Matching is ordinal.
    /// </summary>
    public IReadOnlyCollection<string>? ExcludeProperties { get; init; }

    /// <summary>
    /// Gets the rule-set names to exclude (case-insensitive). The special name
    /// <c>"default"</c> excludes rules that are not part of a named rule set.
    /// </summary>
    public IReadOnlyCollection<string>? ExcludeRuleSets { get; init; }

    /// <summary>
    /// Gets the optional cooperative deadline for an asynchronous validation run. The deadline is
    /// relative to the start of <c>ValidateAsync</c> and includes asynchronous lifecycle hooks.
    /// <para>
    /// A deadline is cooperative: a rule that ignores its cancellation token can run past the
    /// budget. Synchronous <c>Validate</c> calls reject a non-null value; zero and negative values
    /// are rejected by <c>ValidateAsync</c>. Caller cancellation takes precedence and is not
    /// replaced by <see cref="ValidationTimeoutException"/>.
    /// </para>
    /// </summary>
    public TimeSpan? Timeout { get; init; }

    /// <summary>
    /// Gets the optional service provider exposed to rules through
    /// <see cref="ValidationContext{T}.ServiceProvider"/>. The engine never resolves services itself;
    /// integration packages use this hook.
    /// </summary>
    public IServiceProvider? ServiceProvider { get; init; }

    /// <summary>
    /// Gets the optional caller-owned root-data bag shared with lifecycle hooks and rules.
    /// Generated validators set this when a hook requires a shared bag; ordinary callers should
    /// leave it <see langword="null"/> so the engine can use its pooled bag.
    /// </summary>
    public RootContextData? RootData { get; init; }

    /// <summary>
    /// Gets the optional custom selector applied after rule-set and include/exclude filtering.
    /// A rule executes only when the selector returns <see langword="true"/>.
    /// </summary>
    public IValidatorSelector? Selector { get; init; }
}
