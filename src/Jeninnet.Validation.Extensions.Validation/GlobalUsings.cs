//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

global using System;
global using System.Collections.Generic;
global using System.ComponentModel.DataAnnotations;
global using System.Diagnostics.CodeAnalysis;
global using System.Linq;
global using System.Reflection;
global using System.Threading;
global using System.Threading.Tasks;
global using Jeninnet.Validation;
global using Jeninnet.Validation.Abstractions;
global using Jeninnet.Validation.DataAnnotations;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Options;
global using Microsoft.Extensions.Validation;
global using JeninnetValidationResult = Jeninnet.Validation.ValidationResult;

#if NET11_0_OR_GREATER
global using ValidatableTypeInfo = Microsoft.Extensions.Validation.IValidatableTypeInfo;
#else
global using ValidatableTypeInfo = Microsoft.Extensions.Validation.IValidatableInfo;
#endif
