//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;

// Binary surface extractor: dumps the public/protected contract of every managed
// assembly inside a nupkg as deterministic "kind<TAB>key<TAB>line" rows per TFM.
public static class BinarySurface
{
    public static string[] DumpPackage(string nupkgPath)
    {
        var perTfm = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);

        using (var zip = ZipFile.OpenRead(nupkgPath))
        {
            foreach (var entry in zip.Entries)
            {
                var tfm = ClassifyEntry(entry.FullName);

                if (tfm == null)
                {
                    continue;
                }

                using (var ms = new MemoryStream())
                {
                    entry.Open().CopyTo(ms);
                    ms.Position = 0;

                    foreach (var row in DumpAssembly(ms))
                    {
                        if (!perTfm.TryGetValue(tfm, out var list))
                        {
                            list = new List<string>();
                            perTfm[tfm] = list;
                        }

                        list.Add(row);
                    }
                }
            }
        }

        var result = new List<string>();

        foreach (var kv in perTfm)
        {
            kv.Value.Sort(StringComparer.Ordinal);

            foreach (var row in kv.Value)
            {
                result.Add(kv.Key + "\t" + row);
            }
        }

        return result.ToArray();
    }

    private static string ClassifyEntry(string fullName)
    {
        if (!fullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) &&
            !fullName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var parts = fullName.Split('/');

        if (parts.Length >= 2 && (parts[0] == "lib" || parts[0] == "ref"))
        {
            return parts[1];
        }

        if (parts.Length >= 3 && parts[0] == "analyzers" && parts[1] == "dotnet" && parts[2] == "cs")
        {
            return "netstandard2.0";
        }

        return null;
    }

    private static string[] DumpAssembly(Stream stream)
    {
        var rows = new List<string>();

        using (var pe = new PEReader(stream))
        {
            var reader = pe.GetMetadataReader();
            var provider = new SurfaceProvider(reader);

            foreach (var typeHandle in reader.TypeDefinitions)
            {
                var type = reader.GetTypeDefinition(typeHandle);

                if (!IsVisibleType(reader, type))
                {
                    continue;
                }

                var name = TypeName(reader, typeHandle);
                var access = TypeAccess(type);
                var flags = new List<string>();

                if ((type.Attributes & TypeAttributes.Abstract) != 0 && (type.Attributes & TypeAttributes.Interface) == 0)
                {
                    flags.Add("abstract");
                }

                if ((type.Attributes & TypeAttributes.Sealed) != 0 && (type.Attributes & TypeAttributes.Interface) == 0)
                {
                    flags.Add("sealed");
                }

                if ((type.Attributes & TypeAttributes.ClassSemanticsMask) == TypeAttributes.ClassSemanticsMask)
                {
                    flags.Add("interface");
                }

                var typeLine = "T " + access + " " + name;

                if (flags.Count > 0)
                {
                    typeLine += " " + string.Join(" ", flags);
                }

                typeLine += RenderConstraints(reader, provider, type.GetGenericParameters(), "`");
                rows.Add(MakeRow("T", name, typeLine));

                if (!type.BaseType.IsNil)
                {
                    var baseName = TypeName(reader, type.BaseType);
                    rows.Add(MakeRow("B", "B:" + name, "B " + name + " -> " + baseName));
                }

                foreach (var interfaceHandle in type.GetInterfaceImplementations())
                {
                    var implementation = reader.GetInterfaceImplementation(interfaceHandle);
                    var interfaceName = TypeName(reader, implementation.Interface);
                    rows.Add(MakeRow("I", "I:" + name, "I " + name + " -> " + interfaceName));
                }

                foreach (var fieldHandle in type.GetFields())
                {
                    var field = reader.GetFieldDefinition(fieldHandle);
                    var fieldAccess = MemberAccess(field.Attributes);

                    if (fieldAccess == null)
                    {
                        continue;
                    }

                    var fieldFlags = new List<string>();

                    if ((field.Attributes & FieldAttributes.Static) != 0) fieldFlags.Add("static");
                    if ((field.Attributes & FieldAttributes.InitOnly) != 0) fieldFlags.Add("readonly");
                    if ((field.Attributes & FieldAttributes.Literal) != 0) fieldFlags.Add("const");

                    var fieldLine = "F " + fieldAccess + " " +
                        field.DecodeSignature(provider, null) + " " + name + "::" + reader.GetString(field.Name);

                    if (fieldFlags.Count > 0)
                    {
                        fieldLine += " " + string.Join(" ", fieldFlags);
                    }

                    rows.Add(MakeRow("F", "F:" + name + "::" + reader.GetString(field.Name), fieldLine));
                }

                foreach (var methodHandle in type.GetMethods())
                {
                    var method = reader.GetMethodDefinition(methodHandle);
                    var methodAccess = MemberAccess(method.Attributes);

                    if (methodAccess == null)
                    {
                        continue;
                    }

                    var signature = method.DecodeSignature(provider, reader);
                    var methodName = reader.GetString(method.Name);
                    var genericCount = signature.GenericParameterCount > 0
                        ? "``" + signature.GenericParameterCount
                        : string.Empty;
                    var parameters = string.Join(", ", signature.ParameterTypes);
                    var methodFlags = new List<string>();

                    if ((method.Attributes & MethodAttributes.Static) != 0) methodFlags.Add("static");
                    if ((method.Attributes & MethodAttributes.Abstract) != 0) methodFlags.Add("abstract");
                    if ((method.Attributes & MethodAttributes.Virtual) != 0) methodFlags.Add("virtual");
                    if ((method.Attributes & MethodAttributes.Final) != 0) methodFlags.Add("final");
                    if ((method.Attributes & MethodAttributes.NewSlot) != 0) methodFlags.Add("newslot");

                    var methodLine = "M " + signature.ReturnType + " " + name + "::" + methodName +
                        genericCount + "(" + parameters + ") " + methodAccess;

                    if (methodFlags.Count > 0)
                    {
                        methodLine += " " + string.Join(" ", methodFlags);
                    }

                    methodLine += RenderConstraints(reader, provider, method.GetGenericParameters(), "``");
                    rows.Add(MakeRow("M", "M:" + name + "::" + methodName + genericCount, methodLine));
                }

                foreach (var propertyHandle in type.GetProperties())
                {
                    var property = reader.GetPropertyDefinition(propertyHandle);
                    var accessors = property.GetAccessors();
                    MethodDefinition? getter = null;
                    MethodDefinition? setter = null;

                    if (!accessors.Getter.IsNil)
                    {
                        getter = reader.GetMethodDefinition(accessors.Getter);
                    }

                    if (!accessors.Setter.IsNil)
                    {
                        setter = reader.GetMethodDefinition(accessors.Setter);
                    }

                    var getterAccess = getter == null ? null : MemberAccess(getter.Value.Attributes);
                    var setterAccess = setter == null ? null : MemberAccess(setter.Value.Attributes);

                    if (getterAccess == null && setterAccess == null)
                    {
                        continue;
                    }

                    string propertyType = null;
                    var indexParameters = new List<string>();

                    if (getter != null)
                    {
                        var getterSignature = getter.Value.DecodeSignature(provider, reader);
                        propertyType = getterSignature.ReturnType;
                        indexParameters.AddRange(getterSignature.ParameterTypes);
                    }
                    else
                    {
                        var setterSignature = setter.Value.DecodeSignature(provider, reader);
                        propertyType = setterSignature.ParameterTypes[setterSignature.ParameterTypes.Length - 1];

                        for (var i = 0; i < setterSignature.ParameterTypes.Length - 1; i++)
                        {
                            indexParameters.Add(setterSignature.ParameterTypes[i]);
                        }
                    }

                    var propertyName = reader.GetString(property.Name);
                    var propertyLine = "P " + propertyType + " " + name + "::" + propertyName +
                        "(" + string.Join(", ", indexParameters) + ")";
                    rows.Add(MakeRow("P", "P:" + name + "::" + propertyName, propertyLine));
                }

                foreach (var eventHandle in type.GetEvents())
                {
                    var eventDefinition = reader.GetEventDefinition(eventHandle);
                    var eventAccessors = eventDefinition.GetAccessors();
                    MethodDefinition? adder = null;

                    if (!eventAccessors.Adder.IsNil)
                    {
                        adder = reader.GetMethodDefinition(eventAccessors.Adder);
                    }

                    if (adder == null || MemberAccess(adder.Value.Attributes) == null)
                    {
                        continue;
                    }

                    var adderSignature = adder.Value.DecodeSignature(provider, reader);
                    var eventName = reader.GetString(eventDefinition.Name);
                    var eventLine = "E " + adderSignature.ParameterTypes[0] + " " + name + "::" + eventName;
                    rows.Add(MakeRow("E", "E:" + name + "::" + eventName, eventLine));
                }
            }
        }

        return rows.ToArray();
    }

    private static string MakeRow(string kind, string key, string line)
    {
        return kind + "\t" + key + "\t" + line;
    }

    private static bool IsVisibleType(MetadataReader reader, TypeDefinition type)
    {
        var visibility = type.Attributes & TypeAttributes.VisibilityMask;

        if (visibility == TypeAttributes.NestedPublic ||
            visibility == TypeAttributes.NestedFamily ||
            visibility == TypeAttributes.NestedFamORAssem)
        {
            var declaring = type.GetDeclaringType();

            return declaring.IsNil
                ? false
                : IsVisibleType(reader, reader.GetTypeDefinition(declaring));
        }

        return visibility == TypeAttributes.Public;
    }

    private static string TypeAccess(TypeDefinition type)
    {
        var visibility = type.Attributes & TypeAttributes.VisibilityMask;

        switch (visibility)
        {
            case TypeAttributes.Public: return "public";
            case TypeAttributes.NestedPublic: return "public";
            case TypeAttributes.NestedFamily: return "protected";
            case TypeAttributes.NestedFamORAssem: return "protected-internal";
            default: return "internal";
        }
    }

    private static string MemberAccess(MethodAttributes attributes)
    {
        switch (attributes & MethodAttributes.MemberAccessMask)
        {
            case MethodAttributes.Public: return "public";
            case MethodAttributes.Family: return "protected";
            case MethodAttributes.FamORAssem: return "protected-internal";
            default: return null;
        }
    }

    private static string MemberAccess(FieldAttributes attributes)
    {
        switch (attributes & FieldAttributes.FieldAccessMask)
        {
            case FieldAttributes.Public: return "public";
            case FieldAttributes.Family: return "protected";
            case FieldAttributes.FamORAssem: return "protected-internal";
            default: return null;
        }
    }

    private static string TypeName(MetadataReader reader, EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.TypeDefinition:
            {
                var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
                var ownName = reader.GetString(type.Name);
                var prefix = string.Empty;

                if (type.GetDeclaringType().IsNil)
                {
                    var ns = reader.GetString(type.Namespace);
                    prefix = ns.Length > 0 ? ns + "." : string.Empty;
                }
                else
                {
                    prefix = TypeName(reader, type.GetDeclaringType()) + ".";
                }

                return prefix + ownName;
            }

            case HandleKind.TypeReference:
            {
                var reference = reader.GetTypeReference((TypeReferenceHandle)handle);
                var ownName = reader.GetString(reference.Name);
                var prefix = string.Empty;

                if (reference.ResolutionScope.Kind == HandleKind.TypeReference)
                {
                    prefix = TypeName(reader, reference.ResolutionScope) + ".";
                }
                else
                {
                    var ns = reader.GetString(reference.Namespace);
                    prefix = ns.Length > 0 ? ns + "." : string.Empty;
                }

                return prefix + ownName;
            }

            case HandleKind.TypeSpecification:
            {
                var specification = reader.GetTypeSpecification((TypeSpecificationHandle)handle);
                return specification.DecodeSignature(new SurfaceProvider(reader), reader);
            }

            default:
                return "<" + handle.Kind + ">";
        }
    }

    private static string RenderConstraints(
        MetadataReader reader,
        SurfaceProvider provider,
        IEnumerable<GenericParameterHandle> parameterHandles,
        string prefix)
    {
        var parameters = parameterHandles.ToList();

        if (parameters.Count == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();

        for (var index = 0; index < parameters.Count; index++)
        {
            var parameter = reader.GetGenericParameter(parameters[index]);
            var parts = new List<string>();

            if ((parameter.Attributes & GenericParameterAttributes.ReferenceTypeConstraint) != 0)
            {
                parts.Add("class");
            }

            if ((parameter.Attributes & GenericParameterAttributes.NotNullableValueTypeConstraint) != 0)
            {
                parts.Add("struct");
            }

            var constraints = new List<string>();

            foreach (var constraintHandle in provider.ConstraintsOf(parameters[index]))
            {
                constraints.Add(TypeName(reader, constraintHandle));
            }

            constraints.Sort(StringComparer.Ordinal);
            parts.AddRange(constraints);

            if ((parameter.Attributes & GenericParameterAttributes.DefaultConstructorConstraint) != 0)
            {
                parts.Add("new()");
            }

            builder.Append(" | where ").Append(prefix).Append(index).Append(": ").Append(string.Join(", ", parts));
        }

        return builder.ToString();
    }

    private sealed class SurfaceProvider : ISignatureTypeProvider<string, MetadataReader>
    {
        private readonly MetadataReader _reader;

        public SurfaceProvider(MetadataReader reader)
        {
            _reader = reader;
        }

        public IEnumerable<EntityHandle> ConstraintsOf(GenericParameterHandle handle)
        {
            var result = new List<EntityHandle>();

            foreach (var constraintHandle in _reader.GetGenericParameter(handle).GetConstraints())
            {
                result.Add(_reader.GetGenericParameterConstraint(constraintHandle).Type);
            }

            return result;
        }

        public string GetArrayType(string elementType, ArrayShape shape)
        {
            if (shape.Rank <= 1)
            {
                return elementType + "[]";
            }

            return elementType + "[" + new string(',', shape.Rank - 1) + "]";
        }

        public string GetByReferenceType(string elementType) => elementType + "&";

        public string GetFunctionPointerType(MethodSignature<string> signature)
        {
            return "fnptr[" + signature.ReturnType + "(" + string.Join(", ", signature.ParameterTypes) + ")]";
        }

        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments)
        {
            return genericType + "<" + string.Join(", ", typeArguments) + ">";
        }

        public string GetGenericMethodParameter(MetadataReader genericContext, int index)
        {
            return "``" + index;
        }

        public string GetGenericTypeParameter(MetadataReader genericContext, int index)
        {
            return "`" + index;
        }

        public string GetModifiedType(string unmodifiedType, string modifier, bool isRequired)
        {
            return isRequired
                ? unmodifiedType + " modreq(" + modifier + ")"
                : unmodifiedType + " modopt(" + modifier + ")";
        }

        public string GetPinnedType(string elementType) => elementType;

        public string GetPointerType(string elementType) => elementType + "*";

        public string GetPrimitiveType(PrimitiveTypeCode typeCode)
        {
            switch (typeCode)
            {
                case PrimitiveTypeCode.Boolean: return "System.Boolean";
                case PrimitiveTypeCode.Byte: return "System.Byte";
                case PrimitiveTypeCode.Char: return "System.Char";
                case PrimitiveTypeCode.Double: return "System.Double";
                case PrimitiveTypeCode.Int16: return "System.Int16";
                case PrimitiveTypeCode.Int32: return "System.Int32";
                case PrimitiveTypeCode.Int64: return "System.Int64";
                case PrimitiveTypeCode.IntPtr: return "System.IntPtr";
                case PrimitiveTypeCode.Object: return "System.Object";
                case PrimitiveTypeCode.SByte: return "System.SByte";
                case PrimitiveTypeCode.Single: return "System.Single";
                case PrimitiveTypeCode.String: return "System.String";
                case PrimitiveTypeCode.TypedReference: return "System.TypedReference";
                case PrimitiveTypeCode.UInt16: return "System.UInt16";
                case PrimitiveTypeCode.UInt32: return "System.UInt32";
                case PrimitiveTypeCode.UInt64: return "System.UInt64";
                case PrimitiveTypeCode.UIntPtr: return "System.UIntPtr";
                case PrimitiveTypeCode.Void: return "System.Void";
                default: return "<primitive:" + typeCode + ">";
            }
        }

        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
        {
            return TypeName(reader, handle);
        }

        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
        {
            return TypeName(reader, handle);
        }

        public string GetTypeFromSpecification(MetadataReader reader, MetadataReader genericContext, TypeSpecificationHandle handle, byte rawTypeKind)
        {
            var specification = reader.GetTypeSpecification(handle);
            return specification.DecodeSignature(this, genericContext);
        }

        public string GetSZArrayType(string elementType) => elementType + "[]";
    }
}
