using System.ComponentModel.DataAnnotations;

public class Dto {
    [Required, StringLength(50), EmailAddress]
    public string? Email { get; set; }
}
