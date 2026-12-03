//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration;

/// <summary>
/// One deterministic rule suggestion produced by <see cref="SuggestEngine"/>.
/// </summary>
/// <param name="Property">The sample property name.</param>
/// <param name="Rule">The suggested Jeninnet rule expression, e.g. <c>NotEmpty()</c>.</param>
/// <param name="Reason">Why the rule was suggested.</param>
/// <param name="Evidence">Observed sample evidence.</param>
/// <param name="ReviewRequired">Always <c>true</c>; suggestions are never auto-applied.</param>
internal sealed record SuggestSuggestion(
    string Property,
    string Rule,
    string Reason,
    string Evidence,
    bool ReviewRequired = true);
