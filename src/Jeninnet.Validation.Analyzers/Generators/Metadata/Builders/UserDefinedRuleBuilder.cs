//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Generators.Metadata.Builders;

/// <summary>
/// Builds a rule model for a user-defined validation attribute that declares a compile-time factory.
/// </summary>
internal static class UserDefinedRuleBuilder {
    public static RuleModel? TryCreate(
        string propertyName,
        AttributeData attribute,
        INamedTypeSymbol attributeClass,
        AttributeData factoryMarker,
        IPropertySymbol propertySymbol,
        List<GeneratorDiagnostic> diagnostics,
        bool derivesFromValidationAttribute) {
        var location = attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                       ?? attributeClass.Locations.FirstOrDefault();
        var attributeName = attributeClass.GetFullTypeName();

        if(!derivesFromValidationAttribute) {
            diagnostics.Add(new GeneratorDiagnostic(
                DiagnosticDescriptors.InvalidUserDefinedRuleAttribute,
                location,
                [attributeName, propertyName, "the attribute must derive from Jeninnet.Validation.Attributes.ValidationAttribute"]));
            return null;
        }

        var factoryType = factoryMarker.ConstructorArguments.Length > 0
            ? factoryMarker.ConstructorArguments[0].Value as INamedTypeSymbol
            : null;

        if(!IsValidFactory(factoryType)) {
            diagnostics.Add(new GeneratorDiagnostic(
                DiagnosticDescriptors.InvalidUserDefinedRuleFactory,
                location,
                [factoryType?.GetFullTypeName() ?? "<missing>", attributeName]));
            return null;
        }

        if(!TryBuildArguments(attribute, location, propertyName, attributeName, diagnostics, out var argumentsExpression)) {
            return null;
        }

        return new RuleModel(
            RuleKind.UserDefined,
            propertyName,
            propertySymbol.Type.GetFullTypeName(),
            Message: GetMessage(attribute),
            UserDefinedFactoryType: factoryType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            UserDefinedArgumentsExpression: argumentsExpression);
    }

    private static bool IsValidFactory(INamedTypeSymbol? factory) {
        if(factory is null ||
           factory.TypeKind is not TypeKind.Class ||
           factory.IsAbstract ||
           factory.IsGenericType ||
           !IsPubliclyAccessible(factory)) {
            return false;
        }

        if(!factory.AllInterfaces.Any(static candidate =>
               string.Equals(
                   candidate.GetAttributeTypeName(),
                   ContractNames.RULE_FACTORY_INTERFACE,
                   StringComparison.Ordinal))) {
            return false;
        }

        if(!factory.InstanceConstructors.Any(static constructor =>
               constructor.Parameters.Length is 0 &&
               constructor.DeclaredAccessibility is Accessibility.Public)) {
            return false;
        }

        return factory.GetMembers("CreateRule")
                      .OfType<IMethodSymbol>()
                      .Any(static method =>
                          method.DeclaredAccessibility is Accessibility.Public &&
                          !method.IsStatic &&
                          !method.IsGenericMethod &&
                          method.Parameters.Length is 1 &&
                          string.Equals(
                              method.Parameters[0].Type.GetAttributeTypeName(),
                              ContractNames.RULE_CONTEXT,
                              StringComparison.Ordinal) &&
                          string.Equals(
                              method.ReturnType.GetAttributeTypeName(),
                              ContractNames.RULE_DEFINITION,
                              StringComparison.Ordinal));
    }

    private static bool IsPubliclyAccessible(INamedTypeSymbol type) {
        for(INamedTypeSymbol? current = type; current is not null; current = current.ContainingType) {
            if(current.DeclaredAccessibility is not Accessibility.Public) {
                return false;
            }
        }

        return true;
    }

    private static bool TryBuildArguments(
        AttributeData attribute,
        Location? location,
        string propertyName,
        string attributeName,
        List<GeneratorDiagnostic> diagnostics,
        out string argumentsExpression) {
        var expressions = new List<string>();
        var constructor = attribute.AttributeConstructor;

        for(var index = 0; index < attribute.ConstructorArguments.Length; index++) {
            var name = constructor is not null && index < constructor.Parameters.Length
                ? constructor.Parameters[index].Name
                : $"arg{index}";

            if(!TryFormatArgument(attribute.ConstructorArguments[index], out var expression)) {
                return ReportUnsupportedArgument(
                    location,
                    propertyName,
                    attributeName,
                    name,
                    diagnostics,
                    out argumentsExpression);
            }

            expressions.Add($"new ValidationAttributeArgument({Quote(name)}, {index}, {expression})");
        }

        foreach(var namedArgument in attribute.NamedArguments) {
            if(!TryFormatArgument(namedArgument.Value, out var expression)) {
                return ReportUnsupportedArgument(
                    location,
                    propertyName,
                    attributeName,
                    namedArgument.Key,
                    diagnostics,
                    out argumentsExpression);
            }

            expressions.Add($"new ValidationAttributeArgument({Quote(namedArgument.Key)}, -1, {expression})");
        }

        argumentsExpression = $"new ValidationAttributeArgument[] {{ {string.Join(", ", expressions)} }}";
        return true;
    }

    private static bool TryFormatArgument(TypedConstant argument, out string expression) {
        if(argument.Kind is TypedConstantKind.Array or TypedConstantKind.Type or TypedConstantKind.Error) {
            expression = string.Empty;
            return false;
        }

        var value = MetadataHelper.FormatConstant(argument.Value);
        if(value is null) {
            expression = "null";
            return true;
        }

        var typeName = argument.Type?.GetFullTypeName() ?? "object";
        expression = argument.Kind is TypedConstantKind.Enum
            ? $"({typeName})({value})"
            : RuleExpressionEmitter.FormatParam(value, typeName);
        return true;
    }

    private static bool ReportUnsupportedArgument(
        Location? location,
        string propertyName,
        string attributeName,
        string argumentName,
        List<GeneratorDiagnostic> diagnostics,
        out string argumentsExpression) {
        diagnostics.Add(new GeneratorDiagnostic(
            DiagnosticDescriptors.InvalidUserDefinedRuleAttribute,
            location,
            [attributeName, propertyName, $"argument '{argumentName}' is not a supported compile-time constant"]));
        argumentsExpression = string.Empty;
        return false;
    }

    private static string? GetMessage(AttributeData attribute) {
        foreach(var named in attribute.NamedArguments) {
            if(string.Equals(named.Key, "Message", StringComparison.OrdinalIgnoreCase) &&
               named.Value.Value is string namedMessage) {
                return namedMessage;
            }
        }

        var constructor = attribute.AttributeConstructor;
        if(constructor is null) {
            return null;
        }

        for(var index = 0; index < constructor.Parameters.Length && index < attribute.ConstructorArguments.Length; index++) {
            if(string.Equals(constructor.Parameters[index].Name, "message", StringComparison.OrdinalIgnoreCase) &&
               attribute.ConstructorArguments[index].Value is string constructorMessage) {
                return constructorMessage;
            }
        }

        return null;
    }

    private static string Quote(string value) => $"@\"{value.Replace("\"", "\"\"")}\"";
}
