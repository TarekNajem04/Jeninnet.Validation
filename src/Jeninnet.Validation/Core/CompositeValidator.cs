//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Core;

/// <summary>
/// Represents a composite validator that aggregates multiple validation rules for a given type.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <param name="syncRules">The set of synchronous validation rules.</param>
/// <param name="asyncRules">The set of asynchronous validation rules.</param>
/// <param name="validatorName">
/// The display name of the validator owning this composite; used in the
/// <see cref="AsyncValidatorInvokedSynchronouslyException"/> message. Falls back to
/// <c>typeof(T).FullName</c> when omitted.
/// </param>
/// <param name="sanitizers">
/// Optional preprocessing steps that run in registration order before validation rules on every
/// <c>Validate</c>/<c>ValidateAsync</c> call. Sanitization is explicit opt-in preprocessing, not
/// validation: steps run even when rule-set filtering selects no rules, and never appear in
/// descriptors or client payloads.
/// </param>
/// <param name="options">
/// Optional validation options captured for this validator. A container-registered
/// <see cref="ValidationOptions"/> resolved from the per-call service provider takes precedence.
/// </param>
/// <remarks>
/// Synchronous execution is honest by construction: a validator whose content carries
/// asynchronous rules but no synchronous rules throws
/// <see cref="AsyncValidatorInvokedSynchronouslyException"/> instead of returning a false
/// <see cref="ValidationResult.Success"/>. Use the async path for such validators.
/// </remarks>
public sealed class CompositeValidator<T>(
    IEnumerable<ISyncValidationRule<T>>? syncRules = null,
    IEnumerable<IAsyncValidationRule<T>>? asyncRules = null,
    string? validatorName = null,
    IEnumerable<ISanitizationStep<T>>? sanitizers = null,
    ValidationOptions? options = null
) : IValidator<T>, IValidationOptionsValidator<T>, IValidationContextValidator<T> {
    private ISyncValidationRule<T>[] SyncRules { get; } = [.. syncRules ?? []];
    private IAsyncValidationRule<T>[] AsyncRules { get; } = [.. asyncRules ?? []];
    private readonly string? _validatorName = validatorName;
    private ISanitizationStep<T>[] Sanitizers { get; } = [.. sanitizers ?? []];
    private ValidationOptions? Options { get; } = options;
    [SuppressMessage(
        "Style",
        "IDE0032:Use auto property",
        Justification = "The backing field distinguishes an explicit caller value from the inherited default resolved at validation time.")]
    private CascadeMode _classLevelCascadeMode = ValidationConfiguration.Options.DefaultClassLevelCascadeMode;
    private bool _classLevelCascadeModeSet;

    /// <summary>
    /// Gets or sets the class-level cascade mode used when a call does not override it.
    /// </summary>
    public CascadeMode ClassLevelCascadeMode {
        get => _classLevelCascadeMode;
        set {
            _classLevelCascadeMode = value;
            _classLevelCascadeModeSet = true;
        }
    }

    private CascadeMode? ExplicitClassLevelCascadeMode =>
        _classLevelCascadeModeSet ? _classLevelCascadeMode : null;

    /// <summary>
    /// Resolves effective options. Precedence (most specific wins): context options, DI-registered
    /// options, validator-captured options, then process-wide <see cref="ValidationConfiguration.Options"/>.
    /// </summary>
    /// <param name="serviceProvider">The optional service provider.</param>
    /// <param name="contextOptions">The options carried by the validation context.</param>
    /// <returns>The effective validation options.</returns>
    private ValidationOptions ResolveOptions(IServiceProvider? serviceProvider, ValidationOptions? contextOptions) =>
        contextOptions ??
        serviceProvider?.GetService<ValidationOptions>() ??
        Options ??
        ValidationConfiguration.Options;

    /// <summary>
    /// Fluent registration parks every member rule group in BOTH lists, so the length of
    /// SyncRules alone cannot prove synchronous executability: a group whose own sync list
    /// is empty contributes nothing. The scan runs once, lazily, and is cached — the happy
    /// path pays a single boolean check it already paid as a length check before.
    /// </summary>
    private bool? _hasSyncContent;

    /// <summary>
    /// Gets a value indicating whether any registered synchronous rule contributes synchronous content.
    /// </summary>
    private bool HasSyncContent {
        get {
            if(_hasSyncContent is bool cached) {
                return cached;
            }

            var hasSyncContent = RuleContentInspector.HasSyncContent(SyncRules);

            _hasSyncContent = hasSyncContent;
            return hasSyncContent;
        }
    }

    private static ValidationResult ThrowIfRequested(ValidationResult result, ValidationCallOptions options) {
        if(options.ThrowOnFailures && !result.IsValid) {
            throw new ValidationException(result.Errors);
        }

        return result;
    }

    /// <summary>
    /// Runs the registered sanitization steps in order. A <see langword="null"/> instance is
    /// skipped: there is nothing to sanitize, and rules report presence failures themselves.
    /// </summary>
    /// <param name="instance">The model instance.</param>
    private void RunSanitizers(T instance) {
        if(instance is null || Sanitizers.Length is 0) {
            return;
        }

        foreach(var sanitizer in Sanitizers) {
            sanitizer.Sanitize(instance);
        }
    }

    /// <inheritdoc cref="ISyncValidator{T}.Validate(T)" />
    public ValidationResult Validate(T instance) => Validate(instance, ruleSets: null);

    /// <inheritdoc />
    public ValidationResult Validate(T instance, ValidationCallOptions options) {
        ArgumentNullException.ThrowIfNull(options);

        return ValidateWithOptions(instance, options, options.RootData);
    }

    /// <inheritdoc cref="ISyncValidator{T}.Validate(T, IEnumerable{string})"/>
    /// <exception cref="AsyncValidatorInvokedSynchronouslyException">
    /// Thrown when the composite carries asynchronous rules but no synchronous content.
    /// </exception>
    public ValidationResult Validate(T instance, IEnumerable<string>? ruleSets) =>
        Validate(instance, ruleSets, ExplicitClassLevelCascadeMode, failFast: false, filter: default);

    /// <inheritdoc />
    public ValidationResult Validate(T instance, ValidationContext<T> context) =>
        Validate(instance, context, ExplicitClassLevelCascadeMode);

    internal ValidationResult Validate(T instance, ValidationContext<T> context, CascadeMode? classLevelCascadeMode) {
        var diagnostics = ValidationDiagnostics.Sink?.Begin(
            typeof(T), _validatorName, context.RuleSets, isAsync: false);
        var trace = RuleDecisionTrace.Begin(diagnostics, context.RootData);

        try {
            if(!HasSyncContent) {
                if(AsyncRules.Length is 0) {
                    var success = ValidationResult.Success;
                    diagnostics?.Complete(success);
                    return success;
                }

                throw new AsyncValidatorInvokedSynchronouslyException(
                    _validatorName ?? typeof(T).FullName!, AsyncRules.Length);
            }

            RunSanitizers(instance);

            var errors = ValidationErrorCollectorPool.Rent();

            try {
                var effectiveOptions = ResolveOptions(context.ServiceProvider, context.Options);
                var effectiveContext = new ValidationContext<T>(
                    instance,
                    context.MemberPath,
                    context.RuleSets,
                    context.FailFast,
                    context.Root ?? instance,
                    context.RootData,
                    context.ServiceProvider,
                    effectiveOptions);
                var effectiveClassLevelCascadeMode = classLevelCascadeMode ?? effectiveOptions.DefaultClassLevelCascadeMode;

                var filter = context.RootData?.Filter ?? default;
                var selected = RuleFilter<T>.Select(SyncRules, context.RuleSets, filter, context.MemberPath, in effectiveContext);

                ValidationRuleRunner<T>.RunSync(in effectiveContext, selected, errors, effectiveClassLevelCascadeMode, context.FailFast);

                var result = ValidationResult.FromErrors(errors);
                diagnostics?.Complete(result);
                return result;
            }
            finally {
                ValidationErrorCollectorPool.Return(errors);
            }
        }
        catch(Exception exception) {
            diagnostics?.Fail(exception);
            throw;
        }
        finally {
            trace?.Dispose();
            diagnostics?.Dispose();
        }
    }

    internal ValidationResult Validate(
        T instance,
        IEnumerable<string>? ruleSets,
        CascadeMode? classLevelCascadeMode,
        bool failFast,
        ValidationFilter filter,
        RootContextData? rootData = null) {
        var diagnostics = ValidationDiagnostics.Sink?.Begin(
            typeof(T), _validatorName, ruleSets, isAsync: false);

        try {
            if(!HasSyncContent) {
                if(AsyncRules.Length is 0) {
                    var success = ValidationResult.Success;
                    diagnostics?.Complete(success);
                    return success;
                }

                throw new AsyncValidatorInvokedSynchronouslyException(
                    _validatorName ?? typeof(T).FullName!, AsyncRules.Length);
            }

            RunSanitizers(instance);

            var errors = ValidationErrorCollectorPool.Rent();
            var effectiveRootData = rootData ?? RootContextData.Rent();
            var ownsRootData = rootData is null;
            var trace = RuleDecisionTrace.Begin(diagnostics, effectiveRootData);

            try {
                var context = CreateFilteredContext(
                    instance,
                    ruleSets,
                    failFast,
                    filter,
                    effectiveRootData,
                    classLevelCascadeMode,
                    out var effectiveClassLevelCascadeMode);
                var selected = RuleFilter<T>.Select(SyncRules, ruleSets, filter, string.Empty, in context);

                ValidationRuleRunner<T>.RunSync(in context, selected, errors, effectiveClassLevelCascadeMode, failFast);

                var result = ValidationResult.FromErrors(errors);
                diagnostics?.Complete(result);
                return result;
            }
            finally {
                trace?.Dispose();
                ValidationErrorCollectorPool.Return(errors);

                if(ownsRootData) {
                    RootContextData.Return(effectiveRootData);
                }
            }
        }
        catch(Exception exception) {
            diagnostics?.Fail(exception);
            throw;
        }
        finally {
            diagnostics?.Dispose();
        }
    }

    private ValidationResult ValidateWithOptions(
        T instance,
        ValidationCallOptions options,
        RootContextData? rootData) {
        AsyncValidationDeadline.ThrowIfSynchronous(options);

        var result = Validate(
            instance,
            options.RuleSets,
            options.CascadeMode ?? ExplicitClassLevelCascadeMode,
            options.FailFast,
            new ValidationFilter(
                options.IncludeProperties,
                options.ExcludeProperties,
                options.ExcludeRuleSets,
                options.ServiceProvider,
                options.IncludeAllRuleSets,
                options.Selector),
            rootData);

        return ThrowIfRequested(result, options);
    }

    /// <inheritdoc cref="IAsyncValidator{T}.ValidateAsync(T, CancellationToken)"/>
    public ValueTask<ValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default) =>
        ValidateAsync(instance, ruleSets: null, cancellationToken);

    /// <inheritdoc cref="IAsyncValidator{T}.ValidateAsync(T, IEnumerable{string}, CancellationToken)"/>
    public ValueTask<ValidationResult> ValidateAsync(T instance, IEnumerable<string>? ruleSets, CancellationToken cancellationToken = default) =>
        ValidateAsync(instance, ruleSets, ExplicitClassLevelCascadeMode, failFast: false, filter: default, rootData: null, cancellationToken);

    /// <inheritdoc />
    public ValueTask<ValidationResult> ValidateAsync(
        T instance,
        ValidationCallOptions options,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(options);

        return ValidateWithOptionsAsync(instance, options, options.RootData, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ValidationResult> ValidateAsync(
        T instance,
        ValidationContext<T> context,
        CancellationToken cancellationToken = default) =>
        ValidateAsync(instance, context, ExplicitClassLevelCascadeMode, cancellationToken);

    internal async ValueTask<ValidationResult> ValidateAsync(
        T instance,
        ValidationContext<T> context,
        CascadeMode? classLevelCascadeMode,
        CancellationToken cancellationToken = default) {
        var diagnostics = ValidationDiagnostics.Sink?.Begin(
            typeof(T), _validatorName, context.RuleSets, isAsync: true);
        var trace = RuleDecisionTrace.Begin(diagnostics, context.RootData);

        try {
            var hasSync = SyncRules.Length > 0;
            var hasAsync = AsyncRules.Length > 0;

            if(!hasSync && !hasAsync) {
                var success = ValidationResult.Success;
                diagnostics?.Complete(success);
                return success;
            }

            RunSanitizers(instance);

            var errors = ValidationErrorCollectorPool.Rent();

            try {
                var effectiveOptions = ResolveOptions(context.ServiceProvider, context.Options);
                var effectiveContext = new ValidationContext<T>(
                    instance,
                    context.MemberPath,
                    context.RuleSets,
                    context.FailFast,
                    context.Root ?? instance,
                    context.RootData,
                    context.ServiceProvider,
                    effectiveOptions);
                var effectiveClassLevelCascadeMode = classLevelCascadeMode ?? effectiveOptions.DefaultClassLevelCascadeMode;

                var filter = context.RootData?.Filter ?? default;
                var stopOnError = context.FailFast || effectiveClassLevelCascadeMode is CascadeMode.Stop;

                var selectedSync = RuleFilter<T>.Select(SyncRules, context.RuleSets, filter, context.MemberPath, in effectiveContext);
                ValidationRuleRunner<T>.RunSync(in effectiveContext, selectedSync, errors, effectiveClassLevelCascadeMode, context.FailFast);

                if(!stopOnError || errors.Count == 0) {
                    var selectedAsync = RuleFilter<T>.Select(AsyncRules, context.RuleSets, filter, context.MemberPath, in effectiveContext);
                    await ValidationRuleRunner<T>.RunAsync(
                        effectiveContext,
                        selectedAsync,
                        errors,
                        effectiveClassLevelCascadeMode,
                        context.FailFast,
                        cancellationToken).ConfigureAwait(false);
                } else if(RuleDecisionTrace.Current(in effectiveContext) is { } activeTrace) {
                    var skippedAsync = RuleFilter<T>.Select(AsyncRules, context.RuleSets, filter, context.MemberPath, in effectiveContext);
                    activeTrace.SkipRemaining(skippedAsync, 0, in effectiveContext, RuleTracePhase.Async);
                }

                var result = ValidationResult.FromErrors(errors);
                diagnostics?.Complete(result);
                return result;
            }
            finally {
                ValidationErrorCollectorPool.Return(errors);
            }
        }
        catch(Exception exception) {
            diagnostics?.Fail(exception);
            throw;
        }
        finally {
            trace?.Dispose();
            diagnostics?.Dispose();
        }
    }

    internal async ValueTask<ValidationResult> ValidateAsync(
        T instance,
        IEnumerable<string>? ruleSets,
        CascadeMode? classLevelCascadeMode,
        bool failFast,
        ValidationFilter filter,
        RootContextData? rootData = null,
        CancellationToken cancellationToken = default) {
        var diagnostics = ValidationDiagnostics.Sink?.Begin(
            typeof(T), _validatorName, ruleSets, isAsync: true);

        try {
            var hasSync = SyncRules.Length > 0;
            var hasAsync = AsyncRules.Length > 0;

            if(!hasSync && !hasAsync) {
                var success = ValidationResult.Success;
                diagnostics?.Complete(success);
                return success;
            }

            RunSanitizers(instance);

            var errors = ValidationErrorCollectorPool.Rent();
            var effectiveRootData = rootData ?? RootContextData.Rent();
            var ownsRootData = rootData is null;
            var trace = RuleDecisionTrace.Begin(diagnostics, effectiveRootData);

            try {
                var context = CreateFilteredContext(
                    instance,
                    ruleSets,
                    failFast,
                    filter,
                    effectiveRootData,
                    classLevelCascadeMode,
                    out var effectiveClassLevelCascadeMode);
                var stopOnError = failFast || effectiveClassLevelCascadeMode is CascadeMode.Stop;

                // 1. Sync Rules
                var selectedSync = RuleFilter<T>.Select(SyncRules, ruleSets, filter, string.Empty, in context);
                ValidationRuleRunner<T>.RunSync(in context, selectedSync, errors, effectiveClassLevelCascadeMode, failFast);

                // 2. Async Rules — skipped when the sync phase already failed under stop/fail-fast.
                if(!stopOnError || errors.Count == 0) {
                    var selectedAsync = RuleFilter<T>.Select(AsyncRules, ruleSets, filter, string.Empty, in context);
                    await ValidationRuleRunner<T>.RunAsync(context, selectedAsync, errors, effectiveClassLevelCascadeMode, failFast, cancellationToken).ConfigureAwait(false);
                } else if(RuleDecisionTrace.Current(in context) is { } activeTrace) {
                    var skippedAsync = RuleFilter<T>.Select(AsyncRules, ruleSets, filter, string.Empty, in context);
                    activeTrace.SkipRemaining(skippedAsync, 0, in context, RuleTracePhase.Async);
                }

                var result = ValidationResult.FromErrors(errors);
                diagnostics?.Complete(result);
                return result;
            }
            finally {
                trace?.Dispose();
                ValidationErrorCollectorPool.Return(errors);

                if(ownsRootData) {
                    RootContextData.Return(effectiveRootData);
                }
            }
        }
        catch(Exception exception) {
            diagnostics?.Fail(exception);
            throw;
        }
        finally {
            diagnostics?.Dispose();
        }
    }

    private async ValueTask<ValidationResult> ValidateWithOptionsAsync(
        T instance,
        ValidationCallOptions options,
        RootContextData? rootData,
        CancellationToken cancellationToken) {
        AsyncValidationDeadline.Validate(options.Timeout);

        var result = await AsyncValidationDeadline.ExecuteAsync(
            options,
            token => ValidateAsync(
                instance,
                options.RuleSets,
                options.CascadeMode ?? ExplicitClassLevelCascadeMode,
                options.FailFast,
                new ValidationFilter(
                    options.IncludeProperties,
                    options.ExcludeProperties,
                    options.ExcludeRuleSets,
                    options.ServiceProvider,
                    options.IncludeAllRuleSets,
                    options.Selector),
                rootData,
                token),
            cancellationToken).ConfigureAwait(false);

        return options.ThrowOnFailures ? ThrowIfRequested(result, options) : result;
    }

    private ValidationContext<T> CreateFilteredContext(
        T instance,
        IEnumerable<string>? ruleSets,
        bool failFast,
        ValidationFilter filter,
        RootContextData rootData,
        CascadeMode? classLevelCascadeMode,
        out CascadeMode effectiveClassLevelCascadeMode) {
        var effectiveOptions = ResolveOptions(filter.ServiceProvider, contextOptions: null);
        effectiveClassLevelCascadeMode = classLevelCascadeMode ?? effectiveOptions.DefaultClassLevelCascadeMode;
        rootData.Filter = filter;

        return new ValidationContext<T>(
            instance,
            MemberPath: string.Empty,
            ruleSets,
            failFast,
            Root: instance,
            RootData: rootData,
            ServiceProvider: filter.ServiceProvider,
            Options: effectiveOptions);
    }
}
