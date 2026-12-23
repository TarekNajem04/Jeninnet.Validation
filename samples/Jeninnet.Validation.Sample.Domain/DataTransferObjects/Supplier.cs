//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Sample.Domain.DataTransferObjects;

[Validate]
public sealed class Supplier {
    [NotEmpty] public Guid Id { get; init; }
    [NotEmpty, NotNull] public string Name { get; init; } = string.Empty;
    [NotEmpty, Length(2, 100), Equal("Microsoft")] public string CompanyName { get; init; } = string.Empty;
    [NotEmpty, Length(2, 100)]
    public string? ContactPerson { get; init; }
    [Email] public string? Email { get; init; }

    [Url]
    public string? Website { get; init; }

    [IPAddress]
    public string? LastLoginIP { get; init; }

    [GreaterThan(18)] public int Age { get; init; }
    [NotNull, GreaterThan(18)]
    public int? AgeOptional { get; init; }
    [GreaterThan(18)] public AgeValueRecordStruct AgeValue_RS { get; init; }
    [NotNull, GreaterThan(18)] public AgeValueRecordStruct? AgeValue_RS_Optional { get; init; }
    [GreaterThan(18)] public AgeValueRecordClass AgeValue_RC { get; init; } = null!;
    [NotNull, GreaterThan(18)] public AgeValueRecordClass? AgeValue_RC_Optional { get; init; }

    [NotEqual(value: "068025")]
    public string? PhoneNumber { get; init; }

    public string? VatNumber { get; init; }

    [NotNull, InclusiveBetween(0, 5)]
    public decimal? Rating { get; init; }

    [Nested]
    public Address? Address { get; init; }

    [GreaterThan(10)]
    // [LessThan(5)]
    public int Number { get; init; }
}
