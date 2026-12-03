//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Fluent;

/// <summary>
/// Holds lifecycle hook registrations for a <see cref="Validator{T}"/>. Each hook family keeps
/// only the last registered callback, matching the validator DSL replacement semantics.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
internal sealed class ValidatorHooks<T> {
    /// <summary>
    /// Gets the synchronous pre-validation hook, or <see langword="null"/> when none is registered.
    /// </summary>
    internal Func<ValidationContext<T>, ValidationHookContext, bool>? PreValidate { get; private set; }

    /// <summary>
    /// Gets the asynchronous pre-validation hook, or <see langword="null"/> when none is registered.
    /// </summary>
    internal Func<ValidationContext<T>, ValidationHookContext, CancellationToken, ValueTask<bool>>? PreValidateAsync { get; private set; }

    /// <summary>
    /// Gets the synchronous failure hook, or <see langword="null"/> when none is registered.
    /// </summary>
    internal Action<ValidationResult, ValidationHookContext>? OnFailure { get; private set; }

    /// <summary>
    /// Gets the asynchronous failure hook, or <see langword="null"/> when none is registered.
    /// </summary>
    internal Func<ValidationResult, ValidationHookContext, CancellationToken, ValueTask>? OnFailureAsync { get; private set; }

    /// <summary>
    /// Gets a value indicating whether any lifecycle hook is registered.
    /// </summary>
    internal bool HasAny =>
        PreValidate is not null ||
        PreValidateAsync is not null ||
        OnFailure is not null ||
        OnFailureAsync is not null;

    /// <summary>
    /// Registers a synchronous pre-validation hook, replacing any previously registered hook.
    /// </summary>
    /// <param name="hook">The pre-validation callback.</param>
    internal void SetPreValidate(Func<ValidationContext<T>, ValidationHookContext, bool> hook) =>
        PreValidate = hook;

    /// <summary>
    /// Registers an asynchronous pre-validation hook, replacing any previously registered hook.
    /// </summary>
    /// <param name="hook">The asynchronous pre-validation callback.</param>
    internal void SetPreValidateAsync(Func<ValidationContext<T>, ValidationHookContext, CancellationToken, ValueTask<bool>> hook) =>
        PreValidateAsync = hook;

    /// <summary>
    /// Registers a synchronous failure hook, replacing any previously registered hook.
    /// </summary>
    /// <param name="hook">The failure callback.</param>
    internal void SetOnFailure(Action<ValidationResult, ValidationHookContext> hook) =>
        OnFailure = hook;

    /// <summary>
    /// Registers an asynchronous failure hook, replacing any previously registered hook.
    /// </summary>
    /// <param name="hook">The asynchronous failure callback.</param>
    internal void SetOnFailureAsync(Func<ValidationResult, ValidationHookContext, CancellationToken, ValueTask> hook) =>
        OnFailureAsync = hook;
}
