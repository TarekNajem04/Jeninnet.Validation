//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Generators.Metadata;

internal static partial class ValidatorMetadataBuilder {
    private static List<SanitizeStepModel> BuildSanitizers(
        INamedTypeSymbol typeSymbol,
        List<GeneratorDiagnostic> diagnostics) {
        var classSanitize = typeSymbol.GetAttributes().FirstOrDefault(IsSanitizeAttribute);
        var steps = new List<SanitizeStepModel>();

        foreach(var property in CollectPropertyEntries(typeSymbol).Select(static entry => entry.Property)) {
            var attribute = property.GetAttributes().FirstOrDefault(IsSanitizeAttribute) ?? classSanitize;

            if(attribute is null) {
                continue;
            }

            var step = TryCreateSanitizeStep(property, attribute, diagnostics);

            if(step is not null) {
                steps.Add(step);
            }
        }

        return steps;
    }

    private static bool IsSanitizeAttribute(AttributeData attribute) {
        var name = attribute.AttributeClass?.GetAttributeTypeName();

        return string.Equals(name, AttributeNames.SANITIZE, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name, AttributeNames.SIMPLE_SANITIZE, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name, AttributeNames.SIMPLE_SANITIZE + ATTRIBUTE_SUFFIX, StringComparison.OrdinalIgnoreCase);
    }

    private static SanitizeStepModel? TryCreateSanitizeStep(
        IPropertySymbol property,
        AttributeData attribute,
        List<GeneratorDiagnostic> diagnostics) {
        var location = attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                       ?? property.Locations.FirstOrDefault();
        var trim = MetadataHelper.GetNamedArgument<bool>(attribute, "Trim");
        var normalizeWhitespace = MetadataHelper.GetNamedArgument<bool>(attribute, "NormalizeWhitespace");
        var removeControlChars = MetadataHelper.GetNamedArgument<bool>(attribute, "RemoveControlChars");
        var toUpper = MetadataHelper.GetNamedArgument<bool>(attribute, "ToUpper");
        var toLower = MetadataHelper.GetNamedArgument<bool>(attribute, "ToLower");
        var culture = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "Culture"));

        if(!trim && !normalizeWhitespace && !removeControlChars && !toUpper && !toLower && culture is null) {
            return null;
        }

        var isString = property.Type.IsStringOrNullableString();
        var isStringList = !isString && IsStringList(property.Type);

        if(!isString && !isStringList) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                $"it is of type '{property.Type.ToDisplayString()}', which sanitization does not support (string and IList<string> only)");
            return null;
        }

        var setter = property.SetMethod;

        if(setter is null) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                "it has no setter. Sanitization writes the cleaned value back in place");
            return null;
        }

        if(setter.IsInitOnly) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                "it has an init-only setter. Sanitization requires an assignable property");
            return null;
        }

        if(setter.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal)) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                "its setter is not accessible. Sanitization requires a public or internal setter");
            return null;
        }

        if(culture is not null) {
            try {
                _ = CultureInfo.GetCultureInfo(culture);
            }
            catch(CultureNotFoundException) {
                ReportSanitizeNotApplicable(
                    diagnostics,
                    location,
                    property.Name,
                    $"culture '{culture}' is not a valid culture name");
                return null;
            }
            catch(ArgumentException) {
                ReportSanitizeNotApplicable(
                    diagnostics,
                    location,
                    property.Name,
                    $"culture '{culture}' is not a valid culture name");
                return null;
            }
        }

        return new SanitizeStepModel(
            property.Name,
            property.Type.GetFullTypeName(),
            isStringList,
            trim,
            normalizeWhitespace,
            removeControlChars,
            toUpper,
            toLower,
            culture);
    }

    private static bool IsStringList(ITypeSymbol type) {
        if(type is IArrayTypeSymbol array) {
            return array.ElementType.IsStringOrNullableString();
        }

        return IsStringListInterface(type) ||
               type.AllInterfaces.Any(static candidate => IsStringListInterface(candidate));
    }

    private static bool IsStringListInterface(ITypeSymbol type) =>
        type is INamedTypeSymbol named &&
        string.Equals(named.Name, "IList", StringComparison.Ordinal) &&
        string.Equals(
            named.ContainingNamespace?.ToDisplayString(),
            "System.Collections.Generic",
            StringComparison.Ordinal) &&
        named.TypeArguments is { Length: 1 } &&
        named.TypeArguments[0].IsStringOrNullableString();

    private static void ReportSanitizeNotApplicable(
        List<GeneratorDiagnostic> diagnostics,
        Location? location,
        string propertyName,
        string reason) =>
        diagnostics.Add(new GeneratorDiagnostic(
            DiagnosticDescriptors.SanitizeNotApplicable,
            location,
            [propertyName, reason]));
}
