//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Analyzers.Sample.Console.Domain.DataTransferObjects;

[Validate]
public sealed class Address {
    [NotEmpty, Length(2, 100, "Street must be between 2 and 100 characters.")]
    public string Street { get; init; } = string.Empty;

    [NotEmpty, Length(2, 50)]
    public string City { get; init; } = string.Empty;

    [NotEmpty, Length(3, 10)]
    public string PostalCode { get; init; } = string.Empty;

    [NotEmpty, Length(2, 50)]
    public string Country { get; init; } = string.Empty;
}
