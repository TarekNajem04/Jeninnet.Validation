//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

using Jeninnet.Validation;
using Jeninnet.Validation.Abstractions;
using Jeninnet.Validation.Catalog;
using Microsoft.Extensions.DependencyInjection;
using JeninnetValidationRulePack.Models;

// Touch a pack type before AddValidation() so the generated module initializer has run.
_ = typeof(ReferenceRequest);

using var provider = new ServiceCollection().AddValidation().BuildServiceProvider();
var validator = provider.GetRequiredService<IValidator<ReferenceRequest>>();
var result = validator.Validate(new ReferenceRequest { Reference = "JIN-42" });

if(!result.IsValid) {
    throw new InvalidOperationException("The generated rule-pack validator did not resolve from the catalog.");
}

Console.WriteLine("Rule-pack consumer resolved the generated validator without manual registration.");
