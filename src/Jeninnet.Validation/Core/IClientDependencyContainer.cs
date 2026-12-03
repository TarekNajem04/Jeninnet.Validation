//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Core;

/// <summary>
/// Internal marker for dependent rule containers whose statically declared parent and dependents
/// can be translated into the browser dependency payload.
/// </summary>
internal interface IClientDependencyContainer {
    /// <summary>
    /// Gets a value indicating whether the container is a synchronous dependency declaration that
    /// the browser can evaluate.
    /// </summary>
    bool IsClientCapable { get; }
}
