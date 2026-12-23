//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Analyzers.Sample.Console.Domain.DataTransferObjects;

[Validate]
public sealed class Customer {
    [NotEmpty] public Guid Id { get; init; }
    [NotEmpty, Length(2, 50)] public string FirstName { get; init; } = string.Empty;
    [NotEmpty, Length(2, 50)] public string LastName { get; init; } = string.Empty;
    [NotNull, After("2025-12-28")]
    public DateTime? DateOfBirth { get; init; }
    [NotEmpty, Email] public string Email { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    [InclusiveBetween(18, 35)] public int Age { get; init; }
    [NotNull, Nested]
    public Address? BillingAddress { get; init; }
    [NotNull, Nested]
    public Address? ShippingAddress { get; init; }
}
