//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

global using System;
global using System.Collections.Generic;
global using System.Collections.Immutable;
global using System.Diagnostics;
global using System.Globalization;
global using System.Reflection;
global using System.Text;
global using System.Text.Json;
global using System.Threading;
global using System.Threading.Tasks;
global using Jeninnet.Assertions;
global using Jeninnet.Assertions.MSTest;
global using Jeninnet.Validation;
global using Jeninnet.Validation.Abstractions;
global using Jeninnet.Validation.Analyzers;
global using Jeninnet.Validation.Analyzers.Tests.Infrastructure;
global using Jeninnet.Validation.Attributes;
global using Jeninnet.Validation.CodeFixes;
global using Jeninnet.Validation.Core;
global using Jeninnet.Validation.DataAnnotations;
global using Jeninnet.Validation.Diagnostics;
global using Jeninnet.Validation.Fluent;
global using Jeninnet.Validation.Generators;
global using Jeninnet.Validation.Generators.Emitter;
global using Jeninnet.Validation.Generators.GeneratorModel;
global using Jeninnet.Validation.Generators.Metadata;
global using Jeninnet.Validation.Metadata;
global using Jeninnet.Validation.Rules;
global using Jeninnet.Validation.Sanitization;
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CodeActions;
global using Microsoft.CodeAnalysis.CodeFixes;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.CodeAnalysis.Diagnostics;
global using Microsoft.CodeAnalysis.Text;
global using Microsoft.VisualStudio.TestTools.UnitTesting;
