//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Generators.Metadata;

/// <summary>
/// Builds validator metadata models from Roslyn symbols.
/// This is used by the source generator to produce compiled validators.
/// </summary>
internal static partial class ValidatorMetadataBuilder {
    private const string ATTRIBUTE_SUFFIX = "Attribute";

    /// <summary>
    /// Attempts to build a <see cref="ValidatorDescriptor"/> for the specified type symbol.
    /// Returns <see langword="null"/> if the type is not annotated with <c>[Validate]</c>.
    /// </summary>
    /// <param name="typeSymbol">The type symbol to build metadata for.</param>
    public static ValidatorDescriptor? TryBuildValidatorDescriptor(INamedTypeSymbol typeSymbol) {
        var validateAttribute = GetValidateAttribute(typeSymbol);

        if(validateAttribute is null) {
            return null;
        }

        var targetTypeName = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var targetNamespace = MetadataHelper.GetConstructorArgument<string>(validateAttribute, 0);
        var generateModelExtensions =
            !MetadataHelper.TryGetNamedArgument<bool>(validateAttribute, "GenerateModelExtensions", out var configured) ||
            configured;
        var diagnostics = new List<GeneratorDiagnostic>();

        if(HasSkipValidation(typeSymbol)) {
            return new ValidatorDescriptor(
                targetNamespace,
                targetTypeName,
                [],
                Diagnostics: diagnostics) {
                ShouldEmit = false
            };
        }

        if(typeSymbol.IsGenericType) {
            diagnostics.Add(new GeneratorDiagnostic(
                DiagnosticDescriptors.UnsupportedGenericModel,
                typeSymbol.Locations.FirstOrDefault(),
                [typeSymbol.ToDisplayString(), "generic models are not supported; use a non-generic model or a fluent validator"]));

            return new ValidatorDescriptor(
                targetNamespace,
                targetTypeName,
                [],
                Diagnostics: diagnostics) {
                ShouldEmit = false
            };
        }

        if(typeSymbol.ContainingNamespace.IsGlobalNamespace) {
            diagnostics.Add(new GeneratorDiagnostic(
                DiagnosticDescriptors.UnsupportedGenericModel,
                typeSymbol.Locations.FirstOrDefault(),
                [typeSymbol.ToDisplayString(), "the model must declare a namespace; move it into a namespace or use a fluent validator"]));

            return new ValidatorDescriptor(
                targetNamespace,
                targetTypeName,
                [],
                Diagnostics: diagnostics) {
                ShouldEmit = false
            };
        }

        var staticProperty = typeSymbol.GetMembers()
            .OfType<IPropertySymbol>()
            .FirstOrDefault(static property =>
                property.IsStatic &&
                property.GetAttributes().Any(static attribute =>
                    attribute.AttributeClass is { } attributeClass && IsValidationAttribute(attributeClass)));

        if(staticProperty is not null) {
            diagnostics.Add(new GeneratorDiagnostic(
                DiagnosticDescriptors.UnsupportedGenericModel,
                staticProperty.Locations.FirstOrDefault(),
                [typeSymbol.ToDisplayString(), $"static property '{staticProperty.Name}' cannot be validated; use an instance property"]));

            return new ValidatorDescriptor(
                targetNamespace,
                targetTypeName,
                [],
                Diagnostics: diagnostics) {
                ShouldEmit = false
            };
        }

        var classOptions = BuildClassRuleOptions(typeSymbol, diagnostics);
        var propertyDescriptors = BuildPropertyDescriptor(typeSymbol, diagnostics, classOptions).ToArray();
        var modelRules = BuildModelRules(typeSymbol, diagnostics, classOptions).Select(Map).ToArray();
        var (preValidate, preValidateHasErrors, preValidateUsesHookContext, onFailure, onFailureUsesHookContext) =
            BuildLifecycleHooks(typeSymbol, diagnostics);
        var sanitizers = BuildSanitizers(typeSymbol, diagnostics);

        return new ValidatorDescriptor(
            targetNamespace,
            targetTypeName,
            propertyDescriptors,
            modelRules,
            PreValidateExpression: preValidate,
            PreValidateHasErrors: preValidateHasErrors,
            PreValidateUsesHookContext: preValidateUsesHookContext,
            OnFailureExpression: onFailure,
            OnFailureUsesHookContext: onFailureUsesHookContext,
            Diagnostics: diagnostics,
            Sanitizers: sanitizers,
            GenerateModelExtensions: generateModelExtensions,
            IsRecord: typeSymbol.IsRecord,
            IsValueType: typeSymbol.IsValueType);
    }

    private static AttributeData? GetValidateAttribute(INamedTypeSymbol typeSymbol) =>
        typeSymbol.GetAttributes()
                  .FirstOrDefault(attribute => {
                      var attributeClass = attribute.AttributeClass;
                      if(attributeClass is null) {
                          return false;
                      }

                      var name = attributeClass.GetAttributeTypeName();
                      return name.Equals(AttributeNames.VALIDATE, StringComparison.OrdinalIgnoreCase) ||
                             name.Equals(AttributeNames.SIMPLE_VALIDATE, StringComparison.OrdinalIgnoreCase) ||
                             name.Equals(AttributeNames.SIMPLE_VALIDATE + ATTRIBUTE_SUFFIX, StringComparison.OrdinalIgnoreCase);
                  });

}
