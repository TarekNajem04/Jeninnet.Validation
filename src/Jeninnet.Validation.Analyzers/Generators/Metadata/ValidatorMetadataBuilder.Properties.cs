// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Generators.Metadata;

internal static partial class ValidatorMetadataBuilder {
    /// <summary>
    /// Builds the property descriptors for the target type, including properties declared on base
    /// classes and, when explicitly annotated with <c>[Validate]</c>, on implemented interfaces.
    /// </summary>
    /// <param name="typeSymbol">The target type whose properties are described.</param>
    /// <param name="diagnostics">The sink that receives metadata diagnostics.</param>
    /// <param name="classOptions">The class-level validation options.</param>
    private static IEnumerable<ValidatorPropertyDescriptor> BuildPropertyDescriptor(
        INamedTypeSymbol typeSymbol,
        List<GeneratorDiagnostic> diagnostics,
        ClassRuleOptions classOptions) {
        foreach(var entry in CollectPropertyEntries(typeSymbol)) {
            var descriptor = TryBuildPropertyDescriptor(entry, typeSymbol, classOptions, diagnostics);
            if(descriptor is not null) {
                yield return descriptor;
            }
        }
    }

    private static ValidatorPropertyDescriptor? TryBuildPropertyDescriptor(
        PropertyEntry entry,
        INamedTypeSymbol typeSymbol,
        ClassRuleOptions classOptions,
        List<GeneratorDiagnostic> diagnostics) {
        if(ShouldSkipProperty(entry, diagnostics)) {
            return null;
        }

        var propertyName = entry.Property.Name;
        var propertyDisplayName = GetPropertyDisplayName(entry);
        var rules = new List<RuleModel>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var conditionalTargets = new HashSet<string>(StringComparer.Ordinal);

        foreach(var source in entry.Sources) {
            var propertyRuleSets = GetRuleSets(source.Property);
            var (propWhen, propUnless) = GetAsyncConditions(source.Property);
            var (propSyncWhen, propSyncWhenContext, propSyncUnless, propSyncUnlessContext) =
                GetSyncConditions(source.Property, typeSymbol, diagnostics);

            foreach(var attribute in source.Attributes) {
                ReportDuplicateConditionalAttribute(attribute, propertyName, conditionalTargets, diagnostics);

                var rule = TryCreateRuleModelFromAttribute(
                    propertyName,
                    attribute,
                    source.Property,
                    typeSymbol,
                    diagnostics);
                if(rule is null) {
                    continue;
                }

                var (whenCondition, whenHasContext) =
                    ResolveWhenCondition(rule, propSyncWhen, propSyncWhenContext, classOptions);
                var (unlessCondition, unlessHasContext) =
                    ResolveUnlessCondition(rule, propSyncUnless, propSyncUnlessContext, classOptions);

                var hasAsyncCondition =
                    (propWhen ?? classOptions.WhenAsync) is not null ||
                    (propUnless ?? classOptions.UnlessAsync) is not null;
                var hasAdditionalCondition =
                    HasSyncCondition(
                        classOptions,
                        propSyncWhen,
                        propSyncWhenContext,
                        propSyncUnless,
                        propSyncUnlessContext) ||
                    HasRuleCondition(
                        whenCondition,
                        unlessCondition,
                        whenHasContext,
                        unlessHasContext,
                        hasAsyncCondition);

                rule = rule with {
                    PropertyTypeName = entry.Property.Type.GetFullTypeName(),
                    WhenAsyncCondition = propWhen ?? classOptions.WhenAsync,
                    UnlessAsyncCondition = propUnless ?? classOptions.UnlessAsync,
                    WhenCondition = whenCondition,
                    WhenConditionHasContext = whenHasContext,
                    UnlessCondition = unlessCondition,
                    UnlessConditionHasContext = unlessHasContext,
                    RuleSets = ResolveRuleSets(attribute, propertyRuleSets, classOptions),
                    Severity = MetadataHelper.GetNamedSeverity(attribute),
                    ErrorCode = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "ErrorCode")),
                    DisplayName = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "DisplayName"))
                                  ?? propertyDisplayName,
                    OverridePropertyName = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "OverridePropertyName")),
                    CustomState = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "CustomState")),
                    ClientCondition = hasAdditionalCondition ? null : rule.ClientCondition
                };

                if(seen.Add(GetRuleKey(rule))) {
                    rules.Add(rule);
                }
            }
        }

        return new ValidatorPropertyDescriptor(entry.Property, [.. rules.Select(Map)]);
    }

    private static bool ShouldSkipProperty(PropertyEntry entry, List<GeneratorDiagnostic> diagnostics) {
        if(!entry.Sources.Any(static source => HasSkipValidation(source.Property))) {
            return false;
        }

        ReportSkipValidationConflict(entry, diagnostics);
        return true;
    }

    private static bool HasSyncCondition(
        ClassRuleOptions classOptions,
        string? syncWhen,
        bool syncWhenHasContext,
        string? syncUnless,
        bool syncUnlessHasContext) =>
        syncWhen is not null || syncWhenHasContext ||
        syncUnless is not null || syncUnlessHasContext ||
        classOptions.When is not null || classOptions.WhenHasContext ||
        classOptions.Unless is not null || classOptions.UnlessHasContext;

    private static bool HasRuleCondition(
        string? whenCondition,
        string? unlessCondition,
        bool whenHasContext,
        bool unlessHasContext,
        bool hasAsyncCondition) =>
        hasAsyncCondition ||
        (whenCondition is not null && unlessCondition is not null) ||
        whenHasContext || unlessHasContext;

    private static void ReportSkipValidationConflict(PropertyEntry entry, List<GeneratorDiagnostic> diagnostics) {
        if(!entry.Sources.Any(static source => source.Attributes.Any(static attribute =>
            attribute.AttributeClass is { } attributeClass && IsValidationAttribute(attributeClass)))) {
            return;
        }

        diagnostics.Add(new GeneratorDiagnostic(
            DiagnosticDescriptors.SkipValidationConflict,
            entry.Property.Locations.FirstOrDefault(),
            [entry.Property.Name]));
    }

    private static void ReportDuplicateConditionalAttribute(
        AttributeData attribute,
        string propertyName,
        HashSet<string> conditionalTargets,
        List<GeneratorDiagnostic> diagnostics) {
        if(TryGetConditionalAttributeName(attribute) is not { } conditionalName) {
            return;
        }

        var target = Normalize(MetadataHelper.GetConstructorArgument<string>(attribute, 0));
        if(target is not null && !conditionalTargets.Add($"{conditionalName}|{target}")) {
            diagnostics.Add(new GeneratorDiagnostic(
                DiagnosticDescriptors.ConditionalAttributeDuplicate,
                attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation(),
                [GetConditionalDisplayName(conditionalName), propertyName, target]));
        }
    }

    private static (string? When, bool HasContext) ResolveWhenCondition(
        RuleModel rule,
        string? syncWhen,
        bool syncWhenHasContext,
        ClassRuleOptions classOptions) {
        var baseWhen = syncWhen ?? classOptions.When;
        var baseWhenHasContext = syncWhen is not null ? syncWhenHasContext : classOptions.WhenHasContext;
        var condition = CombineConditions(
            rule.WhenCondition,
            rule.WhenConditionHasContext,
            baseWhen,
            baseWhenHasContext,
            out var hasContext);

        return (condition, hasContext);
    }

    private static (string? Unless, bool HasContext) ResolveUnlessCondition(
        RuleModel rule,
        string? syncUnless,
        bool syncUnlessHasContext,
        ClassRuleOptions classOptions) {
        var baseUnless = syncUnless ?? classOptions.Unless;
        var baseUnlessHasContext = syncUnless is not null ? syncUnlessHasContext : classOptions.UnlessHasContext;
        var condition = CombineConditions(
            rule.UnlessCondition,
            rule.UnlessConditionHasContext,
            baseUnless,
            baseUnlessHasContext,
            out var hasContext);

        return (condition, hasContext);
    }

    private static IReadOnlyList<string>? ResolveRuleSets(
        AttributeData attribute,
        IReadOnlyList<string>? propertyRuleSets,
        ClassRuleOptions classOptions) {
        var ruleSet = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "RuleSet"));
        return ruleSet is not null ? [ruleSet] : propertyRuleSets ?? classOptions.RuleSets;
    }

    private static string? GetPropertyDisplayName(PropertyEntry entry) {
        foreach(var source in entry.Sources) {
            var displayName = GetPropertyDisplayName(source.Property);

            if(displayName is not null) {
                return displayName;
            }
        }

        return null;
    }

    private static string? GetPropertyDisplayName(IPropertySymbol property) {
        foreach(var attribute in property.GetAttributes()) {
            var attributeType = attribute.AttributeClass?.GetAttributeTypeName();

            if(attributeType == "System.ComponentModel.DataAnnotations.DisplayAttribute") {
                var name = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "Name"));

                if(name is not null) {
                    return name;
                }
            }

            if(attributeType == "System.ComponentModel.DisplayNameAttribute") {
                var name = Normalize(MetadataHelper.GetConstructorArgument<string>(attribute, 0));

                if(name is not null) {
                    return name;
                }
            }
        }

        return null;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static List<PropertyEntry> CollectPropertyEntries(INamedTypeSymbol typeSymbol) {
        var entries = new List<PropertyEntry>();
        var byName = new Dictionary<string, int>(StringComparer.Ordinal);

        if(typeSymbol.TypeKind is TypeKind.Interface) {
            foreach(var type in GetInterfaceHierarchy(typeSymbol)) {
                AddInterfaceProperties(type, entries, byName);
            }

            return entries;
        }

        foreach(var type in GetClassHierarchy(typeSymbol)) {
            AddClassProperties(type, entries, byName);
        }

        // Interface rules participate only when the interface is explicitly annotated with
        // [Validate]. This keeps the generator's opt-in policy and avoids inheriting arbitrary
        // framework contracts.
        foreach(var interfaceType in GetAnnotatedInterfaces(typeSymbol)) {
            foreach(var property in interfaceType.GetMembers().OfType<IPropertySymbol>()) {
                if(!byName.TryGetValue(property.Name, out var index)) {
                    continue;
                }

                var entry = entries[index];
                if(TypesMatch(property.Type, entry.Property.Type)) {
                    entry.Sources.Add(new PropertyRuleSource(property, property.GetAttributes()));
                }
            }
        }

        return entries;
    }

    private static void AddClassProperties(
        INamedTypeSymbol typeSymbol,
        List<PropertyEntry> entries,
        Dictionary<string, int> byName) {
        foreach(var property in typeSymbol.GetMembers().OfType<IPropertySymbol>()) {
            if(!byName.TryGetValue(property.Name, out var index)) {
                byName[property.Name] = entries.Count;
                entries.Add(new PropertyEntry(property));
                continue;
            }

            var entry = entries[index];

            if(property.IsOverride && IsOverrideOf(property, entry.Property) &&
               TypesMatch(property.Type, entry.Property.Type)) {
                entry.Property = property;
                entry.Sources.Add(new PropertyRuleSource(property, property.GetAttributes()));
                continue;
            }

            // A hidden ("new") property or a type-changing override replaces the base declaration;
            // the generated accessor can address only the most-derived member.
            entries[index] = new PropertyEntry(property);
        }
    }

    private static void AddInterfaceProperties(
        INamedTypeSymbol typeSymbol,
        List<PropertyEntry> entries,
        Dictionary<string, int> byName) {
        foreach(var property in typeSymbol.GetMembers().OfType<IPropertySymbol>()) {
            if(!byName.TryGetValue(property.Name, out var index)) {
                byName[property.Name] = entries.Count;
                entries.Add(new PropertyEntry(property));
                continue;
            }

            var entry = entries[index];

            if(TypesMatch(property.Type, entry.Property.Type)) {
                entry.Sources.Add(new PropertyRuleSource(property, property.GetAttributes()));
                continue;
            }

            entries[index] = new PropertyEntry(property);
        }
    }

    private static List<INamedTypeSymbol> GetClassHierarchy(INamedTypeSymbol typeSymbol) {
        var hierarchy = new Stack<INamedTypeSymbol>();

        for(var current = typeSymbol;
            current is not null && current.SpecialType is not SpecialType.System_Object;
            current = current.BaseType) {
            hierarchy.Push(current);
        }

        return [.. hierarchy];
    }

    private static List<INamedTypeSymbol> GetInterfaceHierarchy(INamedTypeSymbol typeSymbol) {
        var hierarchy = new List<INamedTypeSymbol>();
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        Visit(typeSymbol);
        return hierarchy;

        void Visit(INamedTypeSymbol current) {
            if(!visited.Add(current)) {
                return;
            }

            foreach(var interfaceType in current.Interfaces) {
                Visit(interfaceType);
            }

            hierarchy.Add(current);
        }
    }

    private static List<INamedTypeSymbol> GetAnnotatedInterfaces(INamedTypeSymbol typeSymbol) {
        var interfaces = new List<INamedTypeSymbol>();
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        foreach(var type in GetClassHierarchy(typeSymbol)) {
            foreach(var interfaceType in type.Interfaces) {
                Visit(interfaceType);
            }
        }

        return interfaces;

        void Visit(INamedTypeSymbol current) {
            if(!visited.Add(current)) {
                return;
            }

            foreach(var baseInterface in current.Interfaces) {
                Visit(baseInterface);
            }

            if(GetValidateAttribute(current) is not null) {
                interfaces.Add(current);
            }
        }
    }

    private static bool IsOverrideOf(IPropertySymbol candidate, IPropertySymbol baseProperty) {
        for(var current = candidate.OverriddenProperty; current is not null; current = current.OverriddenProperty) {
            if(SymbolEqualityComparer.Default.Equals(current, baseProperty)) {
                return true;
            }
        }

        return false;
    }

    private static bool TypesMatch(ITypeSymbol left, ITypeSymbol right) =>
        SymbolEqualityComparer.Default.Equals(left, right);

    private static string GetRuleKey(RuleModel rule) =>
        string.Join(
            "|",
            rule.Kind,
            rule.PropertyName,
            rule.Parameter1?.Name,
            rule.Parameter1?.Type,
            rule.Parameter2?.Name,
            rule.Parameter2?.Type,
            rule.Parameter3?.Name,
            rule.Parameter3?.Type,
            rule.Message,
            rule.TargetTypeName,
            rule.WhenAsyncCondition,
            rule.UnlessAsyncCondition,
            string.Join(",", rule.RuleSets ?? []),
            rule.Severity,
            rule.ErrorCode,
            rule.DisplayName,
            rule.OverridePropertyName,
            rule.CustomState,
            rule.WhenCondition,
            rule.WhenConditionHasContext,
            rule.UnlessCondition,
            rule.UnlessConditionHasContext,
            rule.CustomMethodExpression,
            rule.CustomReturnsResult,
            rule.CustomHasServiceProvider,
            rule.IsModelRule,
            rule.UserDefinedFactoryType,
            rule.UserDefinedArgumentsExpression,
            rule.ClientCondition?.Member,
            rule.ClientCondition?.Operator,
            rule.ClientCondition?.ValueJson,
            rule.ClientCondition?.ValueType,
            rule.ClientCondition?.Negated);

    private sealed class PropertyEntry(IPropertySymbol property) {
        public IPropertySymbol Property { get; set; } = property;

        public List<PropertyRuleSource> Sources { get; } = [new(property, property.GetAttributes())];
    }

    private sealed record PropertyRuleSource(IPropertySymbol Property, ImmutableArray<AttributeData> Attributes);
}
