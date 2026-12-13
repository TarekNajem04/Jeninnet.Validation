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
        var hasCopy = false;
        var hasInPlace = false;

        foreach(var property in CollectPropertyEntries(typeSymbol).Select(static entry => entry.Property)) {
            var result = TryCreatePropertySanitizeStep(property, classSanitize, typeSymbol, diagnostics);

            if(result is not { } created) {
                continue;
            }

            steps.Add(created.Step);

            if(created.IsCopy) {
                hasCopy = true;
            } else {
                hasInPlace = true;
            }
        }

        if(hasCopy && hasInPlace) {
            diagnostics.Add(new GeneratorDiagnostic(
                DiagnosticDescriptors.SanitizeNotApplicable,
                typeSymbol.Locations.FirstOrDefault(),
                [typeSymbol.Name, "all [Sanitize] attributes on a model must use the same mode (InPlace or Copy)"]));
        }

        return steps;
    }

    private static (SanitizeStepModel Step, bool IsCopy)? TryCreatePropertySanitizeStep(
        IPropertySymbol property,
        AttributeData? classSanitize,
        INamedTypeSymbol typeSymbol,
        List<GeneratorDiagnostic> diagnostics) {
        var attribute = property.GetAttributes().FirstOrDefault(IsSanitizeAttribute) ??
                        (classSanitize is not null && IsSanitizableType(property.Type) ? classSanitize : null);

        if(attribute is null) {
            return null;
        }

        var isCopy = IsCopyMode(attribute);

        if(isCopy && !typeSymbol.IsRecord) {
            ReportSanitizeNotApplicable(
                diagnostics,
                attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? property.Locations.FirstOrDefault(),
                property.Name,
                "copy sanitization requires a record or record struct; use Mode = SanitizeMode.InPlace for a mutable class");
            return null;
        }

        var step = TryCreateSanitizeStep(property, attribute, isCopy, diagnostics);

        return step is null ? null : (step, isCopy);
    }

    private static bool ValidateSanitizeSetter(
        IPropertySymbol property,
        bool isCopy,
        Location? location,
        List<GeneratorDiagnostic> diagnostics) {
        var setter = property.SetMethod;

        if(setter is null) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                isCopy
                    ? "it has no init or set accessor. Copy sanitization requires a settable member"
                    : "it has no setter. Sanitization writes the cleaned value back in place");
            return false;
        }

        if(!isCopy && setter.IsInitOnly) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                "it has an init-only setter. Use Mode = SanitizeMode.Copy for a record, or an assignable property");
            return false;
        }

        if(setter.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal)) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                "its setter is not accessible. Sanitization requires a public or internal setter");
            return false;
        }

        return true;
    }

    private static bool IsCopyMode(AttributeData attribute) => string.Equals(
            MetadataHelper.GetNamedEnumMemberName(attribute, "Mode", "InPlace"),
            "Copy",
            StringComparison.Ordinal);

    private static bool IsSanitizableType(ITypeSymbol type) =>
        type.IsStringOrNullableString() || IsStringList(type);

    private static bool IsSanitizeAttribute(AttributeData attribute) {
        var name = attribute.AttributeClass?.GetAttributeTypeName();

        return string.Equals(name, AttributeNames.SANITIZE, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name, AttributeNames.SIMPLE_SANITIZE, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name, AttributeNames.SIMPLE_SANITIZE + ATTRIBUTE_SUFFIX, StringComparison.OrdinalIgnoreCase);
    }

    private static SanitizeStepModel? TryCreateSanitizeStep(
        IPropertySymbol property,
        AttributeData attribute,
        bool isCopy,
        List<GeneratorDiagnostic> diagnostics) {
        var location = attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                       ?? property.Locations.FirstOrDefault();
        var trim = MetadataHelper.GetNamedArgument<bool>(attribute, "Trim");
        var normalizeWhitespace = MetadataHelper.GetNamedArgument<bool>(attribute, "NormalizeWhitespace");
        var removeControlChars = MetadataHelper.GetNamedArgument<bool>(attribute, "RemoveControlChars");
        var toUpper = MetadataHelper.GetNamedArgument<bool>(attribute, "ToUpper");
        var toLower = MetadataHelper.GetNamedArgument<bool>(attribute, "ToLower");
        var culture = Normalize(MetadataHelper.GetNamedArgument<string>(attribute, "Culture"));

        // Culture is only meaningful with a casing flag. A bare or culture-only attribute is a
        // documented no-op, but an unknown culture is still a configuration error.
        if(!trim && !normalizeWhitespace && !removeControlChars && !toUpper && !toLower) {
            if(culture is not null && !IsValidCulture(culture)) {
                ReportSanitizeNotApplicable(
                    diagnostics,
                    location,
                    property.Name,
                    $"culture '{culture}' is not a valid culture name");
            }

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

        if(!ValidateSanitizeSetter(property, isCopy, location, diagnostics)) {
            return null;
        }

        if(culture is not null && !IsValidCulture(culture)) {
            ReportSanitizeNotApplicable(
                diagnostics,
                location,
                property.Name,
                $"culture '{culture}' is not a valid culture name");
            return null;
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
            culture,
            IsCopy: isCopy);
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

    private static bool IsValidCulture(string culture) {
        try {
            _ = CultureInfo.GetCultureInfo(culture);
            return true;
        }
        catch(CultureNotFoundException) {
            return false;
        }
        catch(ArgumentException) {
            return false;
        }
    }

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
