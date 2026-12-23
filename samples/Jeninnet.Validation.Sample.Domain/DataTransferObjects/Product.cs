//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Sample.Domain.DataTransferObjects;

[Validate]
public sealed class Product {
    [NotEmpty]
    public Guid Id { get; init; }
    [NotNull]
    [NotEmpty]
    public string Name { get; init; } = string.Empty;
    [NotNull]
    [NotEmpty]
    [Length(3, 100)]
    public string? Code { get; init; }

    [Nested]
    public Supplier? Supplier { get; init; }
}
