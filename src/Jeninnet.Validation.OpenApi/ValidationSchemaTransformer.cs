//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.OpenApi;

/// <summary>
/// Applies validator descriptor constraints to OpenAPI schemas.
/// </summary>
/// <remarks>
/// ASP.NET Core invokes the transformer with the containing model for the component schema
/// (<see cref="OpenApiSchemaTransformerContext.JsonPropertyInfo"/> is <see langword="null"/>) and
/// with the property type's <see cref="JsonTypeInfo"/> plus the model's <see cref="JsonPropertyInfo"/>
/// for member schemas. Member constraints are therefore resolved through the declaring model's
/// descriptor and serializer metadata, not through the property type.
/// </remarks>
/// <param name="registry">The descriptor registry.</param>
public sealed class ValidationSchemaTransformer(ValidationSchemaRegistry registry) : IOpenApiSchemaTransformer {
    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        if(context.JsonPropertyInfo is null) {
            if(registry.TryGet(context.JsonTypeInfo.Type, out var descriptor) && descriptor is not null) {
                ApplyRequiredMembers(schema, descriptor, context.JsonTypeInfo);
            }

            return Task.CompletedTask;
        }

        // ASP.NET Core supplies the property type's JsonTypeInfo together with the containing
        // model's JsonPropertyInfo. Resolve the model descriptor and member names from the
        // declaring type so per-member constraints are not looked up against string/int/List<T>.
        if(context.JsonPropertyInfo.DeclaringType is not { } modelType) {
            return Task.CompletedTask;
        }

        if(!registry.TryGet(modelType, out var modelDescriptor) || modelDescriptor is null) {
            return Task.CompletedTask;
        }

        if(!context.JsonTypeInfo.Options.TryGetTypeInfo(modelType, out var modelTypeInfo)) {
            return Task.CompletedTask;
        }

        var memberName = context.JsonPropertyInfo.Name;
        var member = FindMember(modelDescriptor, modelTypeInfo, memberName);

        if(member is not null) {
            ValidationSchemaApplier.Apply(
                ValidationSchemaMapper.MapMember(member),
                schema,
                context.JsonTypeInfo.Options);
        }

        return Task.CompletedTask;
    }

    private static IValidationMemberDescriptor? FindMember(
        IValidationDescriptor descriptor,
        JsonTypeInfo typeInfo,
        string serializedName) {
        foreach(var member in descriptor.Members) {
            var resolvedName = JsonMemberNameMap.Resolve(typeInfo, member.Name);

            if(string.Equals(resolvedName, serializedName, StringComparison.Ordinal) ||
               string.Equals(member.Name, serializedName, StringComparison.Ordinal) ||
               string.Equals(resolvedName, serializedName, StringComparison.OrdinalIgnoreCase)) {
                return member;
            }
        }

        return null;
    }

    private static void ApplyRequiredMembers(
        OpenApiSchema schema,
        IValidationDescriptor descriptor,
        JsonTypeInfo typeInfo) {
        var required = descriptor.Members
            .Where(static member => ValidationSchemaMapper.MapMember(member).IsRequired)
            .Select(member => JsonMemberNameMap.Resolve(typeInfo, member.Name))
            .Where(static name => name is not null)
            .Select(static name => name!)
            .ToHashSet(StringComparer.Ordinal);

        if(required.Count is 0) {
            return;
        }

        schema.Required ??= new HashSet<string>(StringComparer.Ordinal);

        foreach(var name in required) {
            schema.Required.Add(name);
        }
    }
}
