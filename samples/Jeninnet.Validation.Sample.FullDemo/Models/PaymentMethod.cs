//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Models;

/// <summary>The base of the polymorphic payment hierarchy.</summary>
/// <param name="Reference">The payment reference.</param>
internal abstract record PaymentMethod(string Reference);
