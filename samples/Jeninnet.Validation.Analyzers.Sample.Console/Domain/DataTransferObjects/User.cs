//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Analyzers.Sample.Console.Domain.DataTransferObjects;

[Validate]
public sealed class User {
    [NotEmpty] public Guid Id { get; init; }
    [NotEmpty, Length(3, 50)]
    public string Username { get; init; } = string.Empty;
    [NotEmpty]
    [MinimumLength(8, "Password must be at least 8 characters.")]
    [MaximumLength(20, "Password must not exceed 20 characters.")]
    public string Password { get; init; } = string.Empty;
    [NotNull, NotEmpty, Email] public string? Email { get; init; }
    public bool IsActive { get; init; }
    [After("2025-12-28")]
    public DateTime CreatedAt { get; init; }
    [NotNull, NotEmpty]
    public string? Role { get; init; }

    [Enum]
    public UserRole RoleType { get; init; }
}
