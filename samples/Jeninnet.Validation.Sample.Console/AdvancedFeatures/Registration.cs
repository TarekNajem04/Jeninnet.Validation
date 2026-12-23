//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.Console.AdvancedFeatures;

internal sealed class Registration {
    public string? Username { get; set; }
    public string? Email { get; set; }
    public int Age { get; set; }
    public string? MiddleName { get; set; }
    public List<string>? Tags { get; set; }
    public string? Status { get; set; }
    public Address? HomeAddress { get; set; }
}
