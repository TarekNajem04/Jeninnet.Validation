using System.ComponentModel.DataAnnotations;

public class Dto {
    // TODO(Jeninnet): DataAnnotations [Required] became Jeninnet [NotNull]; use [NotEmpty] when empty strings must fail.
    [NotNull, MaximumLength(50), Email]
    public string? Email { get; set; }
}
