//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>An invoice with a currency and a collection of lines.</summary>
/// <param name="Number">The invoice number.</param>
/// <param name="Currency">The three-letter currency code.</param>
/// <param name="Lines">The invoice lines.</param>
internal sealed record Invoice(string Number, string Currency, List<InvoiceLine> Lines);
