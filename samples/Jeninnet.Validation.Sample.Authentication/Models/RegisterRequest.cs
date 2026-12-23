//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.Authentication.Models;

public sealed record RegisterRequest(
    string Username,
    string Email,
    string Password,
    string ConfirmPassword,
    int Age);
