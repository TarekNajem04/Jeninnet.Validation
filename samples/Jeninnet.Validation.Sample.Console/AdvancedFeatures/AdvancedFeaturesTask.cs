//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Sample.Console.AdvancedFeatures;

internal static class AdvancedFeaturesTask {
    public static void Run() {
        var validator = new RegistrationValidator();

        System.Console.WriteLine("=== ADVANCED FEATURES (Phase 4-B & 4-C) ===");
        System.Console.WriteLine();

        // 1. ValidateAndThrow — throws when invalid
        var invalid = new Registration {
            Username = "",
            Email = "bad",
            Age = 15,
            MiddleName = "John",
            Tags = ["a", "b", "c"],
            Status = "Unknown",
            HomeAddress = new Address { Street = "", City = "" }
        };
        try {
            validator.ValidateAndThrow(invalid);
        }
        catch(ValidationException ex) {
            System.Console.WriteLine("ValidateAndThrow caught ValidationException with {0} error(s):", ex.Errors.Count);
            foreach(var error in ex.Errors) {
                System.Console.WriteLine("  [{0}] {1} (code: {2}, severity: {3})",
                    error.MemberName, error.Message, error.ErrorCode, error.Severity);
                if(error.CustomState is not null) {
                    System.Console.WriteLine("    CustomState: {0}", error.CustomState);
                }
            }
        }

        System.Console.WriteLine();

        // 2. Normal validation with options — no throw
        var result = validator.Validate(invalid);
        System.Console.WriteLine("Normal validation (no throw) — errors: {0}", result.Errors.Count);
        foreach(var error in result.Errors) {
            System.Console.WriteLine("  [{0}] {1} (code: {2}, severity: {3})",
                error.MemberName, error.Message, error.ErrorCode, error.Severity);
            if(error.CustomState is not null) {
                System.Console.WriteLine("    CustomState: {0}", error.CustomState);
            }
        }

        System.Console.WriteLine();
    }
}
