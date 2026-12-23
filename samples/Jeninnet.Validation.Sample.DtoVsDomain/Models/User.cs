//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.DtoVsDomain.Models;

public sealed record User(
    string Id,
    string Username,
    string Email,
    string PasswordHash,
    int Age,
    DateTime CreatedAt);
