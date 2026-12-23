//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.AotSmoke.Models;

/// <summary>
/// Serialization projection used to prove a source-generated JSON round-trip.
/// </summary>
/// <param name="Member">The member name.</param>
/// <param name="Message">The error message.</param>
internal sealed record ErrorProjection(string Member, string? Message);
