//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>A postal address that contains a <see cref="Country"/>.</summary>
/// <param name="Street">The street line.</param>
/// <param name="City">The city.</param>
/// <param name="Country">The nested country.</param>
internal sealed record Address(string Street, string City, Country Country);
