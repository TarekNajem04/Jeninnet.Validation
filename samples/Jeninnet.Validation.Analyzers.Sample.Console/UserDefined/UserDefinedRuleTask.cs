//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
#nullable enable
namespace Jeninnet.Validation.Analyzers.Sample.Console.UserDefined;

using Jeninnet.Validation.Sample.UserDefined;

/// <summary>
/// Runs the generated validator for the two user-defined attribute rules.
/// </summary>
internal static class UserDefinedRuleTask {
    public static void Run(IServiceProvider services) {
        System.Console.WriteLine();
        System.Console.WriteLine("User-defined attribute rules");

        var validator = services.GetRequiredService<IValidator<Ticket>>();
        var ticket = new Ticket { Reference = "ABC-123", Department = "Sales" };

        Print("Default rule set", validator.Validate(ticket));
        Print("Internal rule set", validator.Validate(ticket, ["Internal"]));
    }

    private static void Print(string title, ValidationResult result) {
        System.Console.WriteLine($"  {title}: {(result.IsValid ? "valid" : "invalid")}");

        foreach(var error in result.Errors) {
            System.Console.WriteLine(
                $"    {error.MemberName}: {error.Message} [{error.MessageKey}, {error.ErrorCode ?? "no-code"}]");
        }
    }
}
