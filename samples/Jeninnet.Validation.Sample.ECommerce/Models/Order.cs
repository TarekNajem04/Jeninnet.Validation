//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.ECommerce.Models;

public sealed record Order(
    string OrderNumber,
    Customer Customer,
    List<OrderLine> Lines,
    Payment Payment);
