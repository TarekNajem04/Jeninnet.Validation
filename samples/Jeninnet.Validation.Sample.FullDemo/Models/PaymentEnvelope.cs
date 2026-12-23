//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.FullDemo.Models;

/// <summary>Wraps a payment so inheritance dispatch can be demonstrated.</summary>
/// <param name="Payment">The concrete payment, or <see langword="null"/>.</param>
internal sealed record PaymentEnvelope(PaymentMethod? Payment);
