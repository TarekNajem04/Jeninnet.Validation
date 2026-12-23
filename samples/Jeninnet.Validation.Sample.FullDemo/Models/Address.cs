//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Models;

/// <summary>A postal address.</summary>
/// <param name="Street">The street line.</param>
/// <param name="City">The city.</param>
/// <param name="Country">The country.</param>
internal sealed record Address(string Street, string City, string Country);
