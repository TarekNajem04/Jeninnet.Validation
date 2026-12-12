//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Core;

/// <summary>
/// Internal, allocation-free carrier for per-call selection filters.
/// </summary>
/// <param name="IncludeProperties">
/// The member paths to include, or <see langword="null"/> for all members. Paths may name a leaf
/// (<c>Address.City</c>), a collection index (<c>Lines[2].Quantity</c>), a dictionary key
/// (<c>Orders["A-100"].Total</c>), or a wildcard (<c>Lines[].Quantity</c>).
/// </param>
/// <param name="ExcludeProperties">
/// The member paths to exclude, using the same syntax as <paramref name="IncludeProperties"/>.
/// </param>
/// <param name="ExcludeRuleSets">The rule-set names to exclude.</param>
/// <param name="ServiceProvider">The service provider used by selectors that need services.</param>
/// <param name="IncludeAllRuleSets">Whether rules from every rule set are included.</param>
/// <param name="Selector">The custom validator selector, when one is supplied.</param>
internal readonly record struct ValidationFilter(
    IReadOnlyCollection<string>? IncludeProperties = null,
    IReadOnlyCollection<string>? ExcludeProperties = null,
    IReadOnlyCollection<string>? ExcludeRuleSets = null,
    IServiceProvider? ServiceProvider = null,
    bool IncludeAllRuleSets = false,
    IValidatorSelector? Selector = null);
