//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Core;

/// <summary>
/// Executes selected synchronous and asynchronous validation rules, honoring fail-fast/cascade
/// semantics and emitting rule decision traces when active.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
internal static class ValidationRuleRunner<T> {
    /// <summary>
    /// Executes synchronous rules in order, stopping early when fail-fast or class-level cascade
    /// requires it and an error has been recorded.
    /// </summary>
    /// <param name="context">The validation context.</param>
    /// <param name="rules">The selected synchronous rules.</param>
    /// <param name="errors">The collector receiving validation errors.</param>
    /// <param name="classLevelCascadeMode">The effective class-level cascade mode.</param>
    /// <param name="failFast">Whether validation should stop at the first error.</param>
    internal static void RunSync(
        in ValidationContext<T> context,
        ISyncValidationRule<T>[] rules,
        ValidationErrorCollector errors,
        CascadeMode classLevelCascadeMode,
        bool failFast) {
        var stopOnError = failFast || classLevelCascadeMode is CascadeMode.Stop;
        var trace = RuleDecisionTrace.Current(in context);

        for(var i = 0; i < rules.Length; i++) {
            var countBefore = errors.Count;
            var startedAt = RuleDecisionTraceSession.Start(trace);
            rules[i].Validate(in context, errors);

            var failed = errors.Count > countBefore;
            trace?.Complete(rules[i], in context, startedAt, failed);

            if(stopOnError && failed) {
                trace?.SkipRemaining(rules, i + 1, in context, RuleTracePhase.Sync);
                break;
            }
        }
    }

    /// <summary>
    /// Executes asynchronous rules in order, stopping early when fail-fast or class-level cascade
    /// requires it and an error has been recorded.
    /// </summary>
    /// <param name="context">The validation context.</param>
    /// <param name="rules">The selected asynchronous rules.</param>
    /// <param name="errors">The collector receiving validation errors.</param>
    /// <param name="classLevelCascadeMode">The effective class-level cascade mode.</param>
    /// <param name="failFast">Whether validation should stop at the first error.</param>
    /// <param name="cancellationToken">A token to observe while waiting for completion.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    internal static async ValueTask RunAsync(
        ValidationContext<T> context,
        IAsyncValidationRule<T>[] rules,
        ValidationErrorCollector errors,
        CascadeMode classLevelCascadeMode,
        bool failFast,
        CancellationToken cancellationToken) {
        var stopOnError = failFast || classLevelCascadeMode is CascadeMode.Stop;
        var trace = RuleDecisionTrace.Current(in context);

        for(var i = 0; i < rules.Length; i++) {
            var countBefore = errors.Count;
            var startedAt = RuleDecisionTraceSession.Start(trace);
            await rules[i].ValidateAsync(context, errors, cancellationToken)
                          .ConfigureAwait(false);

            var failed = errors.Count > countBefore;
            trace?.Complete(rules[i], in context, startedAt, failed);

            if(stopOnError && failed) {
                trace?.SkipRemaining(rules, i + 1, in context, RuleTracePhase.Async);
                break;
            }
        }
    }
}
