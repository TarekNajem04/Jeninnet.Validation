//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Tests.Rules.Nested;

// ---------------------------------------------------------------------------
// ForEachRule — indexed path propagation
// ---------------------------------------------------------------------------

/// <summary>
/// Order model whose tags and line items verify indexed path propagation through
/// <c>ForEach</c> rules (for example <c>Lines[0].Street</c>).
/// </summary>
internal sealed class Order {
    public List<string>? Tags { get; init; }
    public List<Address>? Lines { get; init; }
}
