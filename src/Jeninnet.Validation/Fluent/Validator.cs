//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Provides a base class for defining validators using a fluent API.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
public abstract class Validator<T> : ValidatorDefinition<T>, IValidator<T>, IValidationOptionsValidator<T>, IValidationContextValidator<T> {

    /// <summary>
    /// Initializes a new instance of the <see cref="Validator{T}"/> class.
    /// </summary>
    /// <param name="ruleLevelCascadeMode">
    /// An explicit rule-level cascade mode for this validator, or <see langword="null"/> to use
    /// the effective <see cref="ValidationOptions.DefaultRuleLevelCascadeMode"/> at validation time.
    /// </param>
    protected Validator(CascadeMode? ruleLevelCascadeMode = null)
        : base(ruleLevelCascadeMode) =>
        InnerValidator = Build();

    /// <summary>
    /// Gets the composite validator used to perform validation operations on the current object.
    /// </summary>
    protected CompositeValidator<T> InnerValidator { get; }

    /// <inheritdoc/>
    public ValidationResult Validate(T instance) =>
        ValidateCore(instance, ruleSets: null, ExplicitClassLevelCascadeMode, failFast: false, filter: default);

    /// <inheritdoc/>
    public ValidationResult Validate(T instance, IEnumerable<string> ruleSets) =>
        ValidateCore(instance, ruleSets, ExplicitClassLevelCascadeMode, failFast: false, filter: default);

    /// <summary>
    /// Validates the specified instance with per-call options (rule sets, class-level cascade
    /// override, and fail-fast).
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <param name="options">The per-call options.</param>
    /// <returns>The validation result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    public ValidationResult Validate(T instance, ValidationCallOptions options) {
        ArgumentNullException.ThrowIfNull(options);
        AsyncValidationDeadline.ThrowIfSynchronous(options);

        var result = ValidateCore(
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
                options.Selector));

        return ThrowIfRequested(result, options);
    }

    /// <summary>
    /// Validates the specified instance using a chained per-call strategy.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <param name="configureStrategy">The strategy configuration callback.</param>
    /// <returns>The validation result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configureStrategy"/> is null.</exception>
    public ValidationResult Validate(T instance, Action<ValidationStrategy> configureStrategy) {
        ArgumentNullException.ThrowIfNull(configureStrategy);

        var strategy = new ValidationStrategy();
        configureStrategy(strategy);
        return Validate(instance, strategy.Build());
    }

    /// <inheritdoc />
    public ValidationResult Validate(T instance, ValidationContext<T> context) {
        if(PreValidateAsyncHook is not null) {
            throw new InvalidOperationException(
                "An asynchronous PreValidate hook is configured on this validator; call ValidateAsync instead.");
        }

        var (effectiveContext, hookContext, ownedRootData) = PrepareContextExecution(instance, context);

        try {
            if(!TryRunPreValidate(effectiveContext, hookContext)) {
                return ValidationResult.Success;
            }

            var result = InnerValidator.Validate(instance, effectiveContext, ExplicitClassLevelCascadeMode);
            RunFailureHooks(result, hookContext);
            return result;
        }
        finally {
            ReturnOwnedRootData(ownedRootData, context.RootData);
        }
    }

    /// <inheritdoc/>
    public ValueTask<ValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default) =>
        ValidateCoreAsync(instance, ruleSets: null, ExplicitClassLevelCascadeMode, failFast: false, filter: default, cancellationToken);

    /// <inheritdoc/>
    public ValueTask<ValidationResult> ValidateAsync(T instance, IEnumerable<string> ruleSets, CancellationToken cancellationToken = default) =>
        ValidateCoreAsync(instance, ruleSets, ExplicitClassLevelCascadeMode, failFast: false, filter: default, cancellationToken);

    /// <summary>
    /// Validates the specified instance asynchronously with per-call options (rule sets,
    /// class-level cascade override, and fail-fast).
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <param name="options">The per-call options.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    public ValueTask<ValidationResult> ValidateAsync(T instance, ValidationCallOptions options, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(options);
        AsyncValidationDeadline.Validate(options.Timeout);

        return ValidateWithOptionsAsync(instance, options, cancellationToken);
    }

    /// <summary>
    /// Validates the specified instance asynchronously using a chained per-call strategy.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <param name="configureStrategy">The strategy configuration callback.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configureStrategy"/> is null.</exception>
    public ValueTask<ValidationResult> ValidateAsync(
        T instance,
        Action<ValidationStrategy> configureStrategy,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(configureStrategy);

        var strategy = new ValidationStrategy();
        configureStrategy(strategy);
        return ValidateAsync(instance, strategy.Build(), cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<ValidationResult> ValidateAsync(
        T instance,
        ValidationContext<T> context,
        CancellationToken cancellationToken = default) {
        var (effectiveContext, hookContext, ownedRootData) = PrepareContextExecution(instance, context);

        try {
            if(!TryRunPreValidate(effectiveContext, hookContext)) {
                return ValidationResult.Success;
            }

            if(PreValidateAsyncHook is not null &&
               !await InvokePreValidateAsync(PreValidateAsyncHook, effectiveContext, hookContext, cancellationToken).ConfigureAwait(false)) {
                return ValidationResult.Success;
            }

            var result = await InnerValidator.ValidateAsync(instance, effectiveContext, ExplicitClassLevelCascadeMode, cancellationToken).ConfigureAwait(false);
            RunFailureHooks(result, hookContext);

            if(!result.IsValid && OnFailureAsyncHook is not null) {
                await InvokeOnFailureAsync(OnFailureAsyncHook, result, hookContext, cancellationToken).ConfigureAwait(false);
            }

            return result;
        }
        finally {
            ReturnOwnedRootData(ownedRootData, context.RootData);
        }
    }

    private async ValueTask<ValidationResult> ValidateWithOptionsAsync(
        T instance,
        ValidationCallOptions options,
        CancellationToken cancellationToken) {
        var result = await AsyncValidationDeadline.ExecuteAsync(
            options,
            token => ValidateCoreAsync(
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
                token),
            cancellationToken).ConfigureAwait(false);

        return ThrowIfRequested(result, options);
    }

    private ValidationResult ValidateCore(T instance, IEnumerable<string>? ruleSets, CascadeMode? classLevelCascadeMode, bool failFast, ValidationFilter filter) {
        if(PreValidateAsyncHook is not null) {
            throw new InvalidOperationException(
                "An asynchronous PreValidate hook is configured on this validator; call ValidateAsync instead.");
        }

        var (context, hookContext, rootData) = CreateCoreExecutionContext(instance, ruleSets, failFast, filter);

        try {
            if(!TryRunPreValidate(context, hookContext)) {
                return ValidationResult.Success;
            }

            var result = InnerValidator.Validate(instance, ruleSets, classLevelCascadeMode, failFast, filter, rootData);
            RunFailureHooks(result, hookContext);
            return result;
        }
        finally {
            ReturnRootData(rootData);
        }
    }

    private async ValueTask<ValidationResult> ValidateCoreAsync(
        T instance,
        IEnumerable<string>? ruleSets,
        CascadeMode? classLevelCascadeMode,
        bool failFast,
        ValidationFilter filter,
        CancellationToken cancellationToken) {
        var (context, hookContext, rootData) = CreateCoreExecutionContext(instance, ruleSets, failFast, filter);

        try {
            if(!TryRunPreValidate(context, hookContext)) {
                return ValidationResult.Success;
            }

            if(PreValidateAsyncHook is not null &&
               !await InvokePreValidateAsync(PreValidateAsyncHook, context, hookContext, cancellationToken).ConfigureAwait(false)) {
                return ValidationResult.Success;
            }

            var result = await InnerValidator.ValidateAsync(instance, ruleSets, classLevelCascadeMode, failFast, filter, rootData, cancellationToken).ConfigureAwait(false);
            RunFailureHooks(result, hookContext);

            if(!result.IsValid && OnFailureAsyncHook is not null) {
                await InvokeOnFailureAsync(OnFailureAsyncHook, result, hookContext, cancellationToken).ConfigureAwait(false);
            }

            return result;
        }
        finally {
            ReturnRootData(rootData);
        }
    }

    private (ValidationContext<T> Context, ValidationHookContext HookContext, RootContextData? RootData) CreateCoreExecutionContext(
        T instance,
        IEnumerable<string>? ruleSets,
        bool failFast,
        ValidationFilter filter) {
        var rootData = HasLifecycleHooks ? RootContextData.Rent() : null;
        var context = new ValidationContext<T>(
            instance,
            MemberPath: string.Empty,
            ruleSets,
            failFast,
            Root: instance,
            RootData: rootData,
            ServiceProvider: filter.ServiceProvider,
            Options: ValidationConfiguration.ResolveOptions(filter.ServiceProvider));
        return (context, CreateHookContext(context), rootData);
    }

    private bool TryRunPreValidate(ValidationContext<T> context, ValidationHookContext hookContext) =>
        PreValidateHook is null || InvokePreValidate(PreValidateHook, context, hookContext);

    private void RunFailureHooks(ValidationResult result, ValidationHookContext hookContext) {
        if(!result.IsValid && OnFailureHook is not null) {
            InvokeOnFailure(OnFailureHook, result, hookContext);
        }
    }

    private static void ReturnRootData(RootContextData? rootData) {
        if(rootData is not null) {
            RootContextData.Return(rootData);
        }
    }

    private static ValidationResult ThrowIfRequested(ValidationResult result, ValidationCallOptions options) {
        if(options.ThrowOnFailures && !result.IsValid) {
            throw new ValidationException(result.Errors);
        }

        return result;
    }

    private (ValidationContext<T> EffectiveContext, ValidationHookContext HookContext, RootContextData? OwnedRootData) PrepareContextExecution(
        T instance,
        ValidationContext<T> context) {
        var rootData = context.RootData;
        RootContextData? ownedRootData = null;

        if(HasLifecycleHooks && rootData is null) {
            rootData = RootContextData.Rent();
            ownedRootData = rootData;
        }

        var effectiveContext = CreateEffectiveContext(context, instance, rootData);
        return (effectiveContext, CreateHookContext(effectiveContext), ownedRootData);
    }

    private static void ReturnOwnedRootData(RootContextData? ownedRootData, RootContextData? originalRootData) {
        if(ownedRootData is not null && !ReferenceEquals(ownedRootData, originalRootData)) {
            RootContextData.Return(ownedRootData);
        }
    }
    private static ValidationContext<T> CreateEffectiveContext(
        ValidationContext<T> context,
        T instance,
        RootContextData? rootData) {
        var root = context.Root ?? instance;

        if(ReferenceEquals(context.Root, root) && ReferenceEquals(context.RootData, rootData)) {
            return context;
        }

        return context with { Root = root, RootData = rootData };
    }

    private static ValidationHookContext CreateHookContext(ValidationContext<T> context) =>
        new(context.Root ?? context.Instance, context.RootData, context.ServiceProvider);

    private static bool InvokePreValidate(
        Func<ValidationContext<T>, ValidationHookContext, bool> hook,
        ValidationContext<T> context,
        ValidationHookContext hookContext) {
        try {
            return hook(context, hookContext);
        }
        catch(Exception exception) when(exception is not OperationCanceledException) {
            throw new ValidationException("The PreValidate hook threw an exception.", exception);
        }
    }

    private static async ValueTask<bool> InvokePreValidateAsync(
        Func<ValidationContext<T>, ValidationHookContext, CancellationToken, ValueTask<bool>> hook,
        ValidationContext<T> context,
        ValidationHookContext hookContext,
        CancellationToken cancellationToken) {
        try {
            return await hook(context, hookContext, cancellationToken).ConfigureAwait(false);
        }
        catch(Exception exception) when(exception is not OperationCanceledException) {
            throw new ValidationException("The PreValidateAsync hook threw an exception.", exception);
        }
    }

    private static void InvokeOnFailure(
        Action<ValidationResult, ValidationHookContext> hook,
        ValidationResult result,
        ValidationHookContext hookContext) {
        try {
            hook(result, hookContext);
        }
        catch(Exception exception) when(exception is not OperationCanceledException) {
            throw new ValidationException("The OnFailure hook threw an exception.", exception);
        }
    }

    private static async ValueTask InvokeOnFailureAsync(
        Func<ValidationResult, ValidationHookContext, CancellationToken, ValueTask> hook,
        ValidationResult result,
        ValidationHookContext hookContext,
        CancellationToken cancellationToken) {
        try {
            await hook(result, hookContext, cancellationToken).ConfigureAwait(false);
        }
        catch(Exception exception) when(exception is not OperationCanceledException) {
            throw new ValidationException("The OnFailureAsync hook threw an exception.", exception);
        }
    }

    /// <summary>
    /// Validates the specified instance and throws a <see cref="ValidationException"/> if validation fails.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <exception cref="ValidationException">Thrown when the validation result contains errors.</exception>
    public void ValidateAndThrow(T instance) {
        var result = Validate(instance);
        if(!result.IsValid) {
            throw new ValidationException(result.Errors);
        }
    }

    /// <summary>
    /// Validates the specified instance using the specified rule sets and throws a <see cref="ValidationException"/> if validation fails.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <param name="ruleSets">The rule sets to apply.</param>
    /// <exception cref="ValidationException">Thrown when the validation result contains errors.</exception>
    public void ValidateAndThrow(T instance, IEnumerable<string> ruleSets) {
        var result = Validate(instance, ruleSets);
        if(!result.IsValid) {
            throw new ValidationException(result.Errors);
        }
    }

    /// <summary>
    /// Asynchronously validates the specified instance and throws a <see cref="ValidationException"/> if validation fails.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ValidationException">Thrown when the validation result contains errors.</exception>
    public async ValueTask ValidateAndThrowAsync(T instance, CancellationToken cancellationToken = default) {
        var result = await ValidateAsync(instance, cancellationToken).ConfigureAwait(false);
        if(!result.IsValid) {
            throw new ValidationException(result.Errors);
        }
    }

    /// <summary>
    /// Asynchronously validates the specified instance using the specified rule sets and throws a <see cref="ValidationException"/> if validation fails.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <param name="ruleSets">The rule sets to apply.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ValidationException">Thrown when the validation result contains errors.</exception>
    public async ValueTask ValidateAndThrowAsync(T instance, IEnumerable<string> ruleSets, CancellationToken cancellationToken = default) {
        var result = await ValidateAsync(instance, ruleSets, cancellationToken).ConfigureAwait(false);
        if(!result.IsValid) {
            throw new ValidationException(result.Errors);
        }
    }
}
