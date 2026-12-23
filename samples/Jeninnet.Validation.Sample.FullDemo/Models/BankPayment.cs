//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Models;

/// <summary>A bank payment with an IBAN.</summary>
/// <param name="Reference">The payment reference.</param>
/// <param name="Iban">The bank account IBAN.</param>
internal sealed record BankPayment(string Reference, string Iban) : PaymentMethod(Reference);
