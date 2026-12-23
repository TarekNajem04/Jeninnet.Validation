//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Abstractions;

/// <summary>
/// Supplies lifecycle hooks with the root instance, the shared per-walk data bag, and the
/// caller-provided service provider.
/// </summary>
/// <param name="root">The root instance of the validation walk.</param>
/// <param name="rootData">The shared per-walk data bag, when available.</param>
/// <param name="serviceProvider">The caller-provided service provider, when available.</param>
public readonly struct ValidationHookContext(
    object? root,
    IValidationRootData? rootData,
    IServiceProvider? serviceProvider) {
    /// <summary>
    /// Gets the root instance of the validation walk.
    /// </summary>
    public object? Root { get; } = root;

    /// <summary>
    /// Gets the shared per-walk data bag, when available.
    /// </summary>
    public IValidationRootData? RootData { get; } = rootData;

    /// <summary>
    /// Gets the caller-provided service provider, when available.
    /// </summary>
    public IServiceProvider? ServiceProvider { get; } = serviceProvider;

    /// <summary>
    /// Resolves a service of the specified type from the caller-provided provider without
    /// an ambient fallback.
    /// </summary>
    /// <param name="serviceType">The service type.</param>
    /// <returns>The service instance, or <see langword="null"/> when no provider is available or
    /// the service is not registered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="serviceType"/> is null.</exception>
    public object? GetService(Type serviceType) {
        ArgumentNullException.ThrowIfNull(serviceType);

        return ServiceProvider?.GetService(serviceType);
    }

    /// <summary>
    /// Resolves a service of type <typeparamref name="T"/> from the caller-provided provider
    /// without an ambient fallback.
    /// </summary>
    /// <typeparam name="T">The service type.</typeparam>
    /// <returns>The service instance, or <see langword="default"/> when no provider is available or
    /// the service is not registered.</returns>
    public T? GetService<T>() => ServiceProvider is null ? default : (T?)ServiceProvider.GetService(typeof(T));
}
