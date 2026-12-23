//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
using Jeninnet.Validation.Core;
using Jeninnet.Validation.Metadata;

namespace Jeninnet.Validation.Assertions;

/// <summary>
/// Entry points for the stack-agnostic validation assertions.
/// </summary>
public static class ValidationAssertionExtensions {
    /// <summary>
    /// Asserts that the result contains at least one validation error.
    /// </summary>
    /// <param name="result">The validation result.</param>
    /// <returns>Result-scoped assertions for chaining.</returns>
    /// <exception cref="ValidationAssertionException">The result is valid.</exception>
    public static ValidationResultAssertions ShouldHaveValidationErrors(this ValidationResult result) {
        if(result.IsValid) {
            throw AssertionMessages.Failure("Expected validation errors, but the result is valid", result.Errors);
        }

        return new ValidationResultAssertions(result);
    }

    /// <summary>
    /// Asserts that the result contains no validation errors.
    /// </summary>
    /// <param name="result">The validation result.</param>
    /// <returns>Result-scoped assertions for chaining.</returns>
    /// <exception cref="ValidationAssertionException">The result contains errors.</exception>
    public static ValidationResultAssertions ShouldNotHaveValidationErrors(this ValidationResult result) =>
        new ValidationResultAssertions(result).ShouldNotHaveErrors();

    /// <summary>
    /// Validates the instance and returns assertions bound to the model and the result.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="validator">The synchronous validator.</param>
    /// <param name="instance">The model instance.</param>
    /// <returns>A test result that exposes the raw result and assertion helpers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/> or <paramref name="instance"/> is null.</exception>
    public static TestValidationResult<T> TestValidate<T>(this ISyncValidator<T> validator, T instance) {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(instance);

        return new TestValidationResult<T>(instance, validator.Validate(instance));
    }

    /// <summary>
    /// Validates the instance with the specified rule sets and returns assertions bound to the
    /// model and the result.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="validator">The synchronous validator.</param>
    /// <param name="instance">The model instance.</param>
    /// <param name="ruleSets">The rule sets to execute. At least one non-blank name is required.</param>
    /// <returns>A test result that exposes the raw result and assertion helpers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/>, <paramref name="instance"/>, or <paramref name="ruleSets"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="ruleSets"/> contains no usable name.</exception>
    /// <exception cref="NotSupportedException">The validator does not implement <see cref="IValidationOptionsValidator{T}"/>.</exception>
    /// <exception cref="ValidationSelectionException">The rule sets matched no rule.</exception>
    public static TestValidationResult<T> TestValidate<T>(
        this ISyncValidator<T> validator,
        T instance,
        IEnumerable<string> ruleSets) {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(instance);

        var names = NormalizeRuleSets(ruleSets);
        var recording = new RecordingValidatorSelector(inner: null);
        var result = GetExecutor<T>(validator).Validate(instance, new ValidationCallOptions {
            RuleSets = names,
            Selector = recording
        });
        ThrowIfSelectionMatchedNothing(recording, names, selector: null);
        return new TestValidationResult<T>(instance, result);
    }

    /// <summary>
    /// Validates the instance with the specified selector and returns assertions bound to the
    /// model and the result.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="validator">The synchronous validator.</param>
    /// <param name="instance">The model instance.</param>
    /// <param name="selector">The selector that decides which top-level rules execute.</param>
    /// <returns>A test result that exposes the raw result and assertion helpers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/>, <paramref name="instance"/>, or <paramref name="selector"/> is null.</exception>
    /// <exception cref="NotSupportedException">The validator does not implement <see cref="IValidationOptionsValidator{T}"/>.</exception>
    /// <exception cref="ValidationSelectionException">The selector matched no rule.</exception>
    public static TestValidationResult<T> TestValidate<T>(
        this ISyncValidator<T> validator,
        T instance,
        IValidatorSelector selector) {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(selector);

        var recording = new RecordingValidatorSelector(selector);
        var result = GetExecutor<T>(validator).Validate(instance, new ValidationCallOptions {
            Selector = recording
        });
        ThrowIfSelectionMatchedNothing(recording, ruleSets: null, selector);
        return new TestValidationResult<T>(instance, result);
    }

    // RS0027 is a heuristic: the token stays optional on the original async entry point so
    // existing call sites keep compiling, while the selection overloads need one more required
    // parameter. The group is kept together so the suppression covers exactly these members.
#pragma warning disable RS0027
    /// <summary>
    /// Validates the instance asynchronously and returns assertions bound to the model and the result.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="validator">The asynchronous validator.</param>
    /// <param name="instance">The model instance.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A test result that exposes the raw result and assertion helpers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/> or <paramref name="instance"/> is null.</exception>
    public static async ValueTask<TestValidationResult<T>> TestValidateAsync<T>(
        this IAsyncValidator<T> validator,
        T instance,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(instance);

        var result = await validator.ValidateAsync(instance, cancellationToken).ConfigureAwait(false);
        return new TestValidationResult<T>(instance, result);
    }

    /// <summary>
    /// Asynchronously validates the instance with the specified rule sets and returns assertions
    /// bound to the model and the result.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="validator">The asynchronous validator.</param>
    /// <param name="instance">The model instance.</param>
    /// <param name="ruleSets">The rule sets to execute. At least one non-blank name is required.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A test result that exposes the raw result and assertion helpers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/>, <paramref name="instance"/>, or <paramref name="ruleSets"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="ruleSets"/> contains no usable name.</exception>
    /// <exception cref="NotSupportedException">The validator does not implement <see cref="IValidationOptionsValidator{T}"/>.</exception>
    /// <exception cref="ValidationSelectionException">The rule sets matched no rule.</exception>
    public static async ValueTask<TestValidationResult<T>> TestValidateAsync<T>(
        this IAsyncValidator<T> validator,
        T instance,
        IEnumerable<string> ruleSets,
        CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(instance);

        var names = NormalizeRuleSets(ruleSets);
        var recording = new RecordingValidatorSelector(inner: null);
        var result = await GetExecutor<T>(validator).ValidateAsync(instance, new ValidationCallOptions {
            RuleSets = names,
            Selector = recording
        }, cancellationToken).ConfigureAwait(false);
        ThrowIfSelectionMatchedNothing(recording, names, selector: null);
        return new TestValidationResult<T>(instance, result);
    }

    /// <summary>
    /// Asynchronously validates the instance with the specified selector and returns assertions
    /// bound to the model and the result.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="validator">The asynchronous validator.</param>
    /// <param name="instance">The model instance.</param>
    /// <param name="selector">The selector that decides which top-level rules execute.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A test result that exposes the raw result and assertion helpers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/>, <paramref name="instance"/>, or <paramref name="selector"/> is null.</exception>
    /// <exception cref="NotSupportedException">The validator does not implement <see cref="IValidationOptionsValidator{T}"/>.</exception>
    /// <exception cref="ValidationSelectionException">The selector matched no rule.</exception>
    public static async ValueTask<TestValidationResult<T>> TestValidateAsync<T>(
        this IAsyncValidator<T> validator,
        T instance,
        IValidatorSelector selector,
        CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(selector);

        var recording = new RecordingValidatorSelector(selector);
        var result = await GetExecutor<T>(validator).ValidateAsync(instance, new ValidationCallOptions {
            Selector = recording
        }, cancellationToken).ConfigureAwait(false);
        ThrowIfSelectionMatchedNothing(recording, ruleSets: null, selector);
        return new TestValidationResult<T>(instance, result);
    }
#pragma warning restore RS0027

    private static string[] NormalizeRuleSets(IEnumerable<string> ruleSets) {
        ArgumentNullException.ThrowIfNull(ruleSets);

        var names = ruleSets.Where(static name => !string.IsNullOrWhiteSpace(name)).ToArray();

        if(names.Length is 0) {
            throw new ArgumentException("At least one rule-set name is required.", nameof(ruleSets));
        }

        return names;
    }

    private static IValidationOptionsValidator<T> GetExecutor<T>(object validator) =>
        validator as IValidationOptionsValidator<T>
        ?? throw new NotSupportedException(
            $"Validator '{validator.GetType().FullName}' does not implement " +
            $"{nameof(IValidationOptionsValidator<>)}<{typeof(T).FullName}>. " +
            "Use the basic TestValidate overload or upgrade the validator.");

    private static void ThrowIfSelectionMatchedNothing(
        RecordingValidatorSelector recording,
        IReadOnlyList<string>? ruleSets,
        IValidatorSelector? selector) {
        if(ruleSets is { Count: > 0 } && recording.ConsultedRuleCount is 0) {
            throw new ValidationSelectionException(
                $"The rule set(s) '{string.Join("', '", ruleSets)}' matched no rule. " +
                "Check the rule-set names declared on the validator.");
        }

        if(selector is not null && recording.ApprovedRuleCount is 0) {
            throw new ValidationSelectionException(
                $"The selector '{selector.GetType().FullName}' matched no rule. " +
                "Check the selector predicate against the validator's members.");
        }
    }

    /// <summary>
    /// Pass-through selector that records what the engine consulted and what it approved, so the
    /// assertions can tell "nothing matched" apart from "matched rules produced no errors".
    /// </summary>
    /// <param name="inner">The caller's selector, or <see langword="null"/> to approve every rule.</param>
    private sealed class RecordingValidatorSelector(IValidatorSelector? inner) : IValidatorSelector {
        public int ConsultedRuleCount { get; private set; }

        public int ApprovedRuleCount { get; private set; }

        public bool CanExecute<T>(IValidationRuleDescriptor rule, string memberName, ValidationContext<T> context) {
            ConsultedRuleCount++;
            var approved = inner?.CanExecute(rule, memberName, context) ?? true;

            if(approved) {
                ApprovedRuleCount++;
            }

            return approved;
        }
    }
}
