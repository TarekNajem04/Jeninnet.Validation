//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>The deepest nested model: an ISO country code.</summary>
/// <param name="Code">The two-letter country code.</param>
internal sealed record Country(string Code);
