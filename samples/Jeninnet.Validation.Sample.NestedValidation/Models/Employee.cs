//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>An employee with a nested <see cref="Address"/>.</summary>
/// <param name="Name">The employee name.</param>
/// <param name="Address">The nested address.</param>
internal sealed record Employee(string Name, Address Address);
