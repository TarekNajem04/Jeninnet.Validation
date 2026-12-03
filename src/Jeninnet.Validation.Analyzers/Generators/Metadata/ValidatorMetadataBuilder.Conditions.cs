// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Generators.Metadata;

internal static partial class ValidatorMetadataBuilder {
    private static (string? when, string? unless) GetAsyncConditions(ISymbol symbol) {
        string? when = null;
        string? unless = null;

        foreach(var attr in symbol.GetAttributes()) {
            var name = attr.AttributeClass?.GetAttributeTypeName();
            if(name == AttributeNames.WHEN_ASYNC_CONDITION) {
                when = MetadataHelper.GetConstructorArgument<string>(attr, 0);
            }

            if(name == AttributeNames.UNLESS_ASYNC_CONDITION) {
                unless = MetadataHelper.GetConstructorArgument<string>(attr, 0);
            }
        }

        return (when, unless);
    }

    private static List<string>? GetRuleSets(ISymbol symbol) {
        var list = new List<string>();

        foreach(var attr in symbol.GetAttributes()) {
            var name = attr.AttributeClass?.GetAttributeTypeName();
            if(!AttributeNames.RULE_SET.Equals(name, StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            var setName = MetadataHelper.GetConstructorArgument<string>(attr, 0);
            if(!string.IsNullOrEmpty(setName)) {
                list.Add(setName!);
            }
        }

        return list.Count > 0 ? list : null;
    }

    private static bool IsConditionalAttribute(string? attributeTypeName) {
        if(attributeTypeName is null) {
            return false;
        }

        return attributeTypeName.Equals(AttributeNames.REQUIRED_IF, StringComparison.OrdinalIgnoreCase) ||
               attributeTypeName.Equals(AttributeNames.REQUIRED_UNLESS, StringComparison.OrdinalIgnoreCase) ||
               attributeTypeName.Equals(AttributeNames.CONDITIONAL_RANGE, StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryGetConditionalAttributeName(AttributeData attribute) {
        var name = attribute.AttributeClass?.GetAttributeTypeName();
        return IsConditionalAttribute(name) ? name : null;
    }

    private static string GetConditionalDisplayName(string attributeTypeName) {
        var lastDot = attributeTypeName.LastIndexOf('.');
        var name = lastDot >= 0 ? attributeTypeName.Substring(lastDot + 1) : attributeTypeName;
        return name.EndsWith(ATTRIBUTE_SUFFIX, StringComparison.Ordinal)
            ? name.Substring(0, name.Length - ATTRIBUTE_SUFFIX.Length)
            : name;
    }

    private static string? CombineConditions(
        string? first,
        bool firstHasContext,
        string? second,
        bool secondHasContext,
        out bool hasContext) {
        if(first is null) {
            hasContext = secondHasContext;
            return second;
        }

        if(second is null) {
            hasContext = firstHasContext;
            return first;
        }

        var firstBody = ExtractConditionBody(first, firstHasContext);
        var secondBody = ExtractConditionBody(second, secondHasContext);
        if(firstBody is null || secondBody is null) {
            hasContext = firstHasContext;
            return first;
        }

        hasContext = firstHasContext || secondHasContext;
        return (hasContext ? "(x, context) => " : "x => ") +
               $"({firstBody}) && ({secondBody})";
    }

    private static string? ExtractConditionBody(string expression, bool hasContext) {
        var prefix = hasContext ? "(x, context) => " : "x => ";
        return expression.StartsWith(prefix, StringComparison.Ordinal)
            ? expression.Substring(prefix.Length)
            : null;
    }

    private static (string? when, bool whenHasContext, string? unless, bool unlessHasContext) GetSyncConditions(
        ISymbol symbol,
        INamedTypeSymbol targetType,
        List<GeneratorDiagnostic> diagnostics) {
        var (whenExpression, whenHasContext) =
            GetConditionExpression(symbol, targetType, AttributeNames.WHEN_CONDITION, diagnostics, negate: false);
        var (unlessExpression, unlessHasContext) =
            GetConditionExpression(symbol, targetType, AttributeNames.UNLESS_CONDITION, diagnostics, negate: true);
        return (whenExpression, whenHasContext, unlessExpression, unlessHasContext);
    }

    private static (string? Expression, bool HasContext) GetConditionExpression(
        ISymbol symbol,
        INamedTypeSymbol targetType,
        string attributeName,
        List<GeneratorDiagnostic> diagnostics,
        bool negate) {
        var attribute = symbol.GetAttributes()
                              .LastOrDefault(candidate => string.Equals(
                                  candidate.AttributeClass?.GetAttributeTypeName(),
                                  attributeName,
                                  StringComparison.OrdinalIgnoreCase));

        if(attribute is null) {
            return (null, false);
        }

        var methodName = MetadataHelper.GetConstructorArgument<string>(attribute, 0);
        const string expected = "bool Method(T instance) or bool Method(T instance, ValidationContext<T> context)";

        if(string.IsNullOrWhiteSpace(methodName)) {
            ReportInvalidCondition(diagnostics, attribute, string.Empty, targetType, expected);
            return (null, false);
        }

        var method = FindMethod(targetType, methodName!);
        if(method is null || method.MethodKind is not MethodKind.Ordinary || !IsAccessible(method) ||
           method.ReturnType.SpecialType is not SpecialType.System_Boolean) {
            ReportInvalidCondition(diagnostics, attribute, methodName!, targetType, expected);
            return (null, false);
        }

        var parameters = method.Parameters;
        var receiver = method.IsStatic
            ? targetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : "x";

        if(parameters.Length is 1 && IsTargetType(parameters[0].Type, targetType)) {
            return ($"x => {(negate ? "!" : string.Empty)}{receiver}.{methodName}(x)", false);
        }

        if(parameters.Length is 2 &&
           IsTargetType(parameters[0].Type, targetType) &&
           IsValidationContext(parameters[1].Type, targetType)) {
            return ($"(x, context) => {(negate ? "!" : string.Empty)}{receiver}.{methodName}(x, context)", true);
        }

        ReportInvalidCondition(diagnostics, attribute, methodName!, targetType, expected);
        return (null, false);
    }

    private static ClassRuleOptions BuildClassRuleOptions(
        INamedTypeSymbol typeSymbol,
        List<GeneratorDiagnostic> diagnostics) {
        var (when, unless) = GetAsyncConditions(typeSymbol);
        var (syncWhen, syncWhenHasContext, syncUnless, syncUnlessHasContext) =
            GetSyncConditions(typeSymbol, typeSymbol, diagnostics);

        return new ClassRuleOptions(
            GetRuleSets(typeSymbol),
            when,
            unless,
            syncWhen,
            syncWhenHasContext,
            syncUnless,
            syncUnlessHasContext);
    }

    private sealed record ClassRuleOptions(
        IReadOnlyList<string>? RuleSets,
        string? WhenAsync,
        string? UnlessAsync,
        string? When,
        bool WhenHasContext,
        string? Unless,
        bool UnlessHasContext);

}
