//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Rules.Nested;

// ---------------------------------------------------------------------------
// DateTime tests
// ---------------------------------------------------------------------------

/// <summary>
/// Subscription model with start and end dates used by the date-time rule tests.
/// </summary>
internal sealed class Subscription {
    public DateTime StartDate { get; init; }
    public DateTime? EndDate { get; init; }
}
