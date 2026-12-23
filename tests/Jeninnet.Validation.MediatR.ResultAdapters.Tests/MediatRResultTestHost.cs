//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.MediatR.ResultAdapters.Tests;

/// <summary>
/// Builds the shared service provider for the MediatR result-adapter tests: logging,
/// MediatR handler registration, and the validation pipeline are wired in one place so
/// every test exercises the same host.
/// </summary>
internal static class MediatRResultTestHost {
    /// <summary>
    /// Creates a service provider with MediatR and the validation pipeline registered.
    /// </summary>
    /// <param name="configure">Optional additional service configuration applied after the defaults.</param>
    /// <param name="configureOptions">Optional validation pipeline options.</param>
    /// <returns>The built service provider; the caller owns its lifetime.</returns>
    internal static ServiceProvider Create(
        Action<IServiceCollection>? configure = null,
        Action<MediatRValidationOptions>? configureOptions = null) {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssemblyContaining(typeof(MediatRResultTestHost)));
        services.AddValidationPipeline(configureOptions);
        configure?.Invoke(services);

        return services.BuildServiceProvider();
    }
}
