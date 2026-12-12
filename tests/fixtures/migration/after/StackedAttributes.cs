//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
using System.ComponentModel.DataAnnotations;

public class Dto {
    // TODO(Jeninnet): DataAnnotations [Required] became Jeninnet [NotNull]; use [NotEmpty] when empty strings must fail.
    [NotNull, MaximumLength(50), Email]
    public string? Email { get; set; }
}
