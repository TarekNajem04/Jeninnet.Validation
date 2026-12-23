//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.ErrorHandling.Models;

public sealed record PaymentRequest(
    string CardNumber,
    string CardholderName,
    decimal Amount,
    string Currency);
