//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Sample.NestedValidation.Models;

/// <summary>A department with a collection of <see cref="Employee"/> values.</summary>
/// <param name="Name">The department name.</param>
/// <param name="Employees">The employees in the department.</param>
internal sealed record Department(string Name, List<Employee> Employees);
