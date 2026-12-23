//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Models;

/// <summary>A card payment with the last four digits.</summary>
/// <param name="Reference">The payment reference.</param>
/// <param name="Last4">The last four card digits.</param>
internal sealed record CardPayment(string Reference, string Last4) : PaymentMethod(Reference);
