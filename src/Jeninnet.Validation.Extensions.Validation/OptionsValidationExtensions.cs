//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Extensions.Validation;

/// <summary>
/// Registers Jeninnet validators as Microsoft.Extensions.Options validators.
/// </summary>
public static class OptionsValidationExtensions {
    /// <summary>
    /// Adds a Jeninnet <see cref="IValidator{T}"/> as an options validator and enables
    /// <c>ValidateOnStart</c>. Register the validator before resolving the options.
    /// </summary>
    /// <typeparam name="T">The options type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is null.</exception>
    public static IServiceCollection AddValidatedOptions<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] T>(this IServiceCollection services)
        where T : class {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<T>().AddValidatedOptions();
        return services;
    }

    /// <summary>
    /// Adds a Jeninnet <see cref="IValidator{T}"/> as an options validator and enables
    /// <c>ValidateOnStart</c>.
    /// </summary>
    /// <typeparam name="T">The options type.</typeparam>
    /// <param name="builder">The options builder.</param>
    /// <returns>The same options builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static OptionsBuilder<T> AddValidatedOptions<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] T>(this OptionsBuilder<T> builder)
        where T : class {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<T>, JeninnetOptionsValidator<T>>());

#if NET11_0_OR_GREATER
        // The net11 options infrastructure detects IAsyncValidateOptions<T> on a registered
        // IValidateOptions<T> implementation; registering the async interface directly bypasses
        // the async startup path.
        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<T>, JeninnetAsyncOptionsValidator<T>>());
#else
        // net10.0 has only the synchronous IStartupValidator contract. Register a startup adapter
        // that performs the same async validation after the normal options validation pass.
        builder.Services.TryAddSingleton<JeninnetOptionsCapture<T>>();
        var targets = JeninnetAsyncOptionsStartupTargets.GetOrAdd(builder.Services);
        targets.Add(new JeninnetAsyncOptionsStartupTarget<T>(builder.Name));
#endif

        builder.ValidateOnStart();

#if !NET11_0_OR_GREATER
        // Register after ValidateOnStart so the host resolves this adapter last on net10.0.
        builder.Services.AddSingleton<IStartupValidator, JeninnetAsyncOptionsStartupValidator>();
#endif

        return builder;
    }
}

internal sealed class JeninnetOptionsValidator<T>(
    IServiceProvider services
#if !NET11_0_OR_GREATER
    , JeninnetOptionsCapture<T> capture
#endif
    ) : IValidateOptions<T>
    where T : class {
    public ValidateOptionsResult Validate(string? name, T options) {
#if !NET11_0_OR_GREATER
        capture.Set(name, options);
#endif

        return JeninnetOptionsValidation.Validate(services, name, options);
    }
}

#if !NET11_0_OR_GREATER
internal sealed class JeninnetOptionsCapture<T>
    where T : class {
    private readonly Lock _gate = new();
    private readonly Dictionary<string, T> _values = [];

    public void Set(string? name, T options) {
        lock(_gate) {
            _values[name ?? string.Empty] = options;
        }
    }

    public bool TryGet(string? name, out T options) {
        lock(_gate) {
            return _values.TryGetValue(name ?? string.Empty, out options!);
        }
    }

    public void Remove(string? name) {
        lock(_gate) {
            _values.Remove(name ?? string.Empty);
        }
    }
}

internal interface IJeninnetAsyncOptionsStartupTarget {
    Type OptionsType { get; }

    string Name { get; }

    Task ValidateAsync(IServiceProvider services, CancellationToken cancellationToken);
}

internal sealed class JeninnetAsyncOptionsStartupTarget<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] T>(string name) : IJeninnetAsyncOptionsStartupTarget
    where T : class {
    public Type OptionsType => typeof(T);

    public string Name { get; } = name ?? string.Empty;

    public async Task ValidateAsync(IServiceProvider services, CancellationToken cancellationToken) {
        var capture = services.GetRequiredService<JeninnetOptionsCapture<T>>();
        var options = capture.TryGet(Name, out var captured)
            ? captured
            : services.GetRequiredService<IOptionsMonitor<T>>().Get(Name);
        var result = await JeninnetOptionsValidation
            .ValidateAsync(services, Name, options, cancellationToken)
            .ConfigureAwait(false);

        capture.Remove(Name);

        if(result.Failed) {
            throw new OptionsValidationException(Name, typeof(T), result.Failures);
        }
    }
}

internal sealed class JeninnetAsyncOptionsStartupTargets {
    private readonly List<IJeninnetAsyncOptionsStartupTarget> _targets = [];

    public IReadOnlyList<IJeninnetAsyncOptionsStartupTarget> Targets => _targets;

    public void Add(IJeninnetAsyncOptionsStartupTarget target) {
        ArgumentNullException.ThrowIfNull(target);

        if(_targets.Any(existing =>
            existing.OptionsType == target.OptionsType &&
            string.Equals(existing.Name, target.Name, StringComparison.Ordinal))) {
            return;
        }

        _targets.Add(target);
    }

    public static JeninnetAsyncOptionsStartupTargets GetOrAdd(IServiceCollection services) {
        var existing = services
            .FirstOrDefault(static descriptor => descriptor.ServiceType == typeof(JeninnetAsyncOptionsStartupTargets))
            ?.ImplementationInstance as JeninnetAsyncOptionsStartupTargets;

        if(existing is not null) {
            return existing;
        }

        var created = new JeninnetAsyncOptionsStartupTargets();
        services.AddSingleton(created);
        return created;
    }
}

#pragma warning disable SYSLIB0066 // net10.0 has no IAsyncStartupValidator; IStartupValidator is the only 10.x startup contract.
internal sealed class JeninnetAsyncOptionsStartupValidator(
    IServiceProvider services,
    JeninnetAsyncOptionsStartupTargets targets) : IStartupValidator {
    public void Validate() {
        foreach(var validator in services
            .GetServices<IStartupValidator>()
            .Where(static validator => validator is not JeninnetAsyncOptionsStartupValidator)) {
            validator.Validate();
        }

        foreach(var target in targets.Targets) {
            // The host contract is synchronous (IStartupValidator runs during host start), so the
            // async validator is observed here by design: startup must not complete before every
            // options validator finishes, and fire-and-forget would silently drop failures.
            target.ValidateAsync(services, CancellationToken.None).GetAwaiter().GetResult();
        }
    }
}
#pragma warning restore SYSLIB0066
#endif

internal static class JeninnetOptionsValidation {
    internal static ValidateOptionsResult Validate<T>(
        IServiceProvider services,
        string? name,
        T options)
        where T : class {
        ArgumentNullException.ThrowIfNull(options);

        using var scope = services.CreateScope();
        var validator = scope.ServiceProvider.GetService<IValidator<T>>();

        if(validator is null) {
            return ValidateOptionsResult.Fail(
                $"No IValidator<{typeof(T).Name}> is registered. " +
                "Register the validator before AddValidatedOptions<T>().");
        }

        ValidationResult result;

        try {
            result = validator.Validate(options);
        }
        catch(AsyncValidatorInvokedSynchronouslyException) {
            // The startup validator runs the synchronous pass first, then the asynchronous
            // validators. Skip the synchronous pass so an async-only validator is not turned
            // into a false startup failure on either target framework.
            return ValidateOptionsResult.Skip;
        }

        return FromResult(result, name);
    }

    internal static async Task<ValidateOptionsResult> ValidateAsync<T>(
        IServiceProvider services,
        string? name,
        T options,
        CancellationToken cancellationToken)
        where T : class {
        ArgumentNullException.ThrowIfNull(options);

        using var scope = services.CreateScope();
        var validator = scope.ServiceProvider.GetService<IValidator<T>>();

        if(validator is null) {
            return ValidateOptionsResult.Fail(
                $"No IValidator<{typeof(T).Name}> is registered. " +
                "Register the validator before AddValidatedOptions<T>().");
        }

        var result = await validator.ValidateAsync(options, cancellationToken).ConfigureAwait(false);

        return FromResult(result, name);
    }

    private static ValidateOptionsResult FromResult(ValidationResult result, string? name) {
        var failures = result.Errors
                             .Where(static error => error.Severity == ValidationErrorSeverity.Error)
                             .Select(error => JeninnetOptionsValidationFormatter.Format(error, name))
                             .ToArray();

        return failures.Length is 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}

internal static class JeninnetOptionsValidationFormatter {
    internal static string Format(ValidationError error, string? name) {
        var code = error.ErrorCode ?? error.MessageKey ?? "invalid";
        var message = error.Message ?? error.MessageKey ?? "The value is invalid.";
        var prefix = string.IsNullOrWhiteSpace(name) ? string.Empty : $"{name}: ";

        return $"{prefix}{error.MemberName} [{code}] {message}";
    }
}

#if NET11_0_OR_GREATER
/// <summary>
/// Runs the registered Jeninnet validator through the net11 asynchronous options validation path.
/// </summary>
/// <typeparam name="T">The options type.</typeparam>
/// <param name="services">The service provider used to resolve validators.</param>
internal sealed class JeninnetAsyncOptionsValidator<T>(IServiceProvider services) : IAsyncValidateOptions<T>
    where T : class {
    public ValidateOptionsResult Validate(string? name, T options) =>
        JeninnetOptionsValidation.Validate(services, name, options);

    public Task<ValidateOptionsResult> ValidateAsync(
        string? name,
        T options,
        CancellationToken cancellationToken = default) =>
        JeninnetOptionsValidation.ValidateAsync(services, name, options, cancellationToken);
}
#endif
