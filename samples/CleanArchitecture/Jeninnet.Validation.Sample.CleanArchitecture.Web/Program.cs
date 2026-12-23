//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

var orderService = new OrderService(new CreateOrderValidator());
var failures = 0;

Console.WriteLine("=== CLEAN ARCHITECTURE SAMPLE ===");
Console.WriteLine("Validation runs at the application boundary; the domain stays framework-free.");
Console.WriteLine();

// Valid order
var validOrder = new CreateOrderRequest("John Doe", "john@example.com",
    [new OrderLineDto("Widget", 2, 9.99m), new OrderLineDto("Gadget", 1, 29.99m)]);

Console.WriteLine("Valid order:");
Check("is valid", orderService.ValidateOrder(validOrder).IsValid, true);

Console.WriteLine();
Console.WriteLine("Invalid order (CreateOrder throws):");

// Invalid order
var invalidOrder = new CreateOrderRequest("", "bad-email",
    [new OrderLineDto("", 0, -1m)]);

try {
    orderService.CreateOrder(invalidOrder);
    Fail("CreateOrder returned instead of throwing");
}
catch(ValidationException ex) {
    CheckErrors("error count", ex.Errors, 6);
}

// Product validation
var productValidator = new CreateProductValidator();
var validProduct = new CreateProductRequest("Laptop", "ELE-0010", 999.99m, 10);
var invalidProduct = new CreateProductRequest("", "bad", -5m, -1);

Console.WriteLine();
Console.WriteLine("Valid product:");
var validProductResult = await productValidator.ValidateAsync(validProduct);
Check("is valid", validProductResult.IsValid, true);

Console.WriteLine();
Console.WriteLine("Invalid product:");
var invalidProductResult = await productValidator.ValidateAsync(invalidProduct);
CheckErrors("error count", invalidProductResult.Errors, 5);

Console.WriteLine();
Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} check(s) failed.");

return failures == 0 ? 0 : 1;

void Check(string label, bool actual, bool expected) {
    var status = actual == expected ? "PASS" : "FAIL";

    if(actual != expected) {
        failures++;
    }

    Console.WriteLine($"  {status}  {label}: {actual} (expected: {expected})");
}

void CheckErrors(string label, IReadOnlyList<ValidationError> errors, int expected) {
    var status = errors.Count == expected ? "PASS" : "FAIL";

    if(errors.Count != expected) {
        failures++;
    }

    Console.WriteLine($"  {status}  {label}: {errors.Count} (expected: {expected})");

    foreach(var error in errors) {
        // No message provider is configured in this sample, so the rule key is the readable
        // identifier; the code and severity are shown when the rule sets them.
        var message = error.MessageKey ?? error.Message ?? error.MessageId.Id;
        Console.WriteLine($"        [{error.MemberName}] {message} (code: {error.ErrorCode ?? "-"}, severity: {error.Severity})");
    }
}

void Fail(string message) {
    failures++;
    Console.WriteLine($"  FAIL  {message}");
}
