//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
using System.ComponentModel.DataAnnotations;

public class Dto {
    [Required, StringLength(50), EmailAddress]
    public string? Email { get; set; }
}
