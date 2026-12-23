//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Analyzers.Sample.Console.Domain.DataTransferObjects;

[Validate]
public sealed class Supplier {
    [NotEmpty] public Guid Id { get; init; }
    [NotEmpty, NotNull] public string Name { get; init; } = string.Empty;
    [NotEmpty, Length(2, 100), Equal("Microsoft")] public string CompanyName { get; init; } = string.Empty;
    [NotNull, NotEmpty, Length(2, 100)]
    public string? ContactPerson { get; init; }
    [NotNull, NotEmpty, Email] public string? Email { get; init; }

    [NotNull, NotEmpty, Url]
    public string? Website { get; init; }

    [NotNull, NotEmpty, IPAddress]
    public string? LastLoginIP { get; init; }

    [GreaterThan(18)] public int Age { get; init; }
    [GreaterThan(18)]
    public int AgeOptional { get; init; }
    [GreaterThan(18)] public AgeValueRecordStruct AgeValue_RS { get; init; }
    [NotNull, GreaterThan(18)] public AgeValueRecordStruct? AgeValue_RS_Optional { get; init; }
    [GreaterThan(18)] public AgeValueRecordClass AgeValue_RC { get; init; } = null!;
    [NotNull, GreaterThan(18)] public AgeValueRecordClass? AgeValue_RC_Optional { get; init; }

    [NotNull, NotEmpty, NotEqual(value: "068025")]
    public string? PhoneNumber { get; init; }

    public string? VatNumber { get; init; }

    [InclusiveBetween(0, 5)]
    public decimal Rating { get; init; }

    [NotNull, Nested]
    public Address? Address { get; init; }

    [GreaterThan(10)]
    // [LessThan(5)]
    public int Number { get; init; }
}
