//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.ECommerce.Models;

public sealed record Address(
    string Street,
    string City,
    string ZipCode,
    string Country);
