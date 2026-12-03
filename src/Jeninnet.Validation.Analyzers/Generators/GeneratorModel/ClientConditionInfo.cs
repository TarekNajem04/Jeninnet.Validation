//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Generators.GeneratorModel;

/// <summary>
/// A declarative constant comparison that the browser evaluator can interpret without executing
/// C#. This is generator-internal metadata; it is never exposed as public API.
/// </summary>
/// <param name="Member">The direct model member compared by the condition.</param>
/// <param name="Operator">The fixed comparison operator name.</param>
/// <param name="ValueJson">The JSON scalar constant.</param>
/// <param name="ValueType">The JSON value category.</param>
/// <param name="Negated">Whether the comparison result is negated.</param>
internal sealed record ClientConditionInfo(
    string Member,
    string Operator,
    string ValueJson,
    string ValueType,
    bool Negated
);
