//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

Console.WriteLine("=== NESTED VALIDATION SHOWCASE ===");
Console.WriteLine();

// --- Level 1: Simple SetValidator ---
Console.WriteLine("--- 1. SetValidator ---");
RunSetValidatorDemo();

Console.WriteLine();

// --- Level 2: ChildRules (3 levels) ---
Console.WriteLine("--- 2. ChildRules (3 levels) ---");
RunChildRulesDemo();

Console.WriteLine();

// --- Level 3: Mixed SetValidator + ForEach ---
Console.WriteLine("--- 3. Mixed nesting (SetValidator + ForEach) ---");
RunMixedNestingDemo();

Console.WriteLine();

// --- Level 4: Deep nesting ---
Console.WriteLine("--- 4. Deep nesting (Company > Departments > Employees > Address > Country) ---");
RunDeepNestingDemo();

Console.WriteLine("Done.");

static void RunSetValidatorDemo() {
    var validator = new CustomerValidator();
    var valid = new Customer("Alice", new Address("Main St", "Amsterdam", new Country("NL")));
    var invalid = new Customer("", new Address("", "", new Country("")));

    var validResult = validator.Validate(valid);
    Console.WriteLine($"Valid: {validResult.IsValid} (expected: True)");
    var invalidResult = validator.Validate(invalid);
    Console.WriteLine($"Invalid errors: {invalidResult.Errors.Count} (expected: 5)");
    foreach(var error in invalidResult.Errors) {
        Console.WriteLine($"  [{error.MemberName}] {error.Message}");
    }
}

static void RunChildRulesDemo() {
    var validator = new OrderValidator();
    var invalid = new Order("ORD-001",
        new Customer("", new Address("", "", new Country(""))),
        [
            new OrderLine("", -1, -5m),
        ]);

    var invalidResult = validator.Validate(invalid);
    Console.WriteLine($"Errors: {invalidResult.Errors.Count} (expected: 6)");
    foreach(var error in invalidResult.Errors) {
        Console.WriteLine($"  [{error.MemberName}] {error.Message}");
    }
}

static void RunMixedNestingDemo() {
    var validator = new InvoiceValidator();
    var invalid = new Invoice("", "USD",
    [
        new InvoiceLine("", 0, -1m),
        new InvoiceLine("Widget", 1, 10m),
        new InvoiceLine("", 2, -5m),
    ]);

    var invalidResult = validator.Validate(invalid);
    Console.WriteLine($"Errors: {invalidResult.Errors.Count} (expected: 6)");
    foreach(var error in invalidResult.Errors) {
        Console.WriteLine($"  [{error.MemberName}] {error.Message}");
    }
}

static void RunDeepNestingDemo() {
    var validator = new CompanyValidator();
    var invalid = new Company("ACME",
    [
        new Department("Engineering",
        [
            new Employee("Bob", new Address("", "Utrecht", new Country("NL"))),
            new Employee("", new Address("Side St", "", new Country(""))),
        ]),
    ]);

    var invalidResult = validator.Validate(invalid);
    Console.WriteLine($"Errors: {invalidResult.Errors.Count} (expected: 5)");
    foreach(var error in invalidResult.Errors) {
        Console.WriteLine($"  [{error.MemberName}] {error.Message}");
    }
}
