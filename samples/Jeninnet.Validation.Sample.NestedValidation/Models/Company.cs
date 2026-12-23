//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>The root of the four-level nesting demo.</summary>
/// <param name="Name">The company name.</param>
/// <param name="Departments">The departments of the company.</param>
internal sealed record Company(string Name, List<Department> Departments);
