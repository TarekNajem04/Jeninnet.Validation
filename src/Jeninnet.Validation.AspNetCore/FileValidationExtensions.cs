//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.AspNetCore;

/// <summary>
/// Registration helpers for file-parameter validation.
/// </summary>
public static class FileValidationExtensions {
    /// <summary>
    /// Registers or replaces the file-validation options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional option configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is null.</exception>
    public static IServiceCollection AddFileValidation(
        this IServiceCollection services,
        Action<FileValidationOptions>? configure = null) {
        ArgumentNullException.ThrowIfNull(services);

        var options = new FileValidationOptions();
        configure?.Invoke(options);
        services.Replace(ServiceDescriptor.Singleton(options));

        return services;
    }
}
