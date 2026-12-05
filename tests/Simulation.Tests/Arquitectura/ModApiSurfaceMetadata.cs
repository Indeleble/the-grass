using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace TheGrass.Simulation.Tests.Arquitectura;

/// <summary>
/// The nullability written on the declaration of an interface or of a type constraint. Reflection gives no access
/// to the attributes of those rows, so they are read from the metadata of the assembly.
/// </summary>
internal static class ModApiSurfaceMetadata
{
    /// <summary>
    /// The interfaces the type declares itself, each with its own annotations, or null where the context of the
    /// type applies.
    /// </summary>
    public static IReadOnlyDictionary<Type, NullableAnnotation[]?> Interfaces(Type type) =>
        Read(type.Module, metadata => metadata
            .GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.EntityHandle(type.MetadataToken))
            .GetInterfaceImplementations()
            .Select(metadata.GetInterfaceImplementation)
            .Select(row => (row.Interface, Annotations: Annotations(metadata, row.GetCustomAttributes())))
            .ToDictionary(row => Resolve(type, null, row.Interface), row => row.Annotations));

    /// <summary>The type constraints of a generic parameter that carry annotations of their own.</summary>
    public static IReadOnlyDictionary<Type, NullableAnnotation[]?> Constraints(Type genericParameter) =>
        Read(genericParameter.Module, metadata => metadata
            .GetGenericParameter((GenericParameterHandle)MetadataTokens.EntityHandle(genericParameter.MetadataToken))
            .GetConstraints()
            .Select(metadata.GetGenericParameterConstraint)
            .Select(row => (row.Type, Annotations: Annotations(metadata, row.GetCustomAttributes())))
            // Rows without annotations are never resolved: "unmanaged" writes one that reflection cannot resolve.
            .Where(row => row.Annotations is not null)
            .ToDictionary(
                row => Resolve(genericParameter.DeclaringType!, genericParameter.DeclaringMethod, row.Type),
                row => row.Annotations));

    private static T Read<T>(Module module, Func<MetadataReader, T> query)
    {
        using var image = new PEReader(File.OpenRead(module.Assembly.Location));

        return query(image.GetMetadataReader());
    }

    private static Type Resolve(Type type, MethodBase? method, EntityHandle handle) =>
        type.Module.ResolveType(
            MetadataTokens.GetToken(handle), type.GetGenericArguments(), method?.GetGenericArguments());

    private static NullableAnnotation[]? Annotations(MetadataReader metadata, CustomAttributeHandleCollection handles)
    {
        var attribute = handles.Select(metadata.GetCustomAttribute)
            .Where(candidate => AttributeName(metadata, candidate) == "NullableAttribute")
            .Select(candidate => (CustomAttribute?)candidate)
            .FirstOrDefault();

        return attribute is null ? null : Decode(metadata.GetBlobBytes(attribute.Value.Value));
    }

    // The compiler declares the attribute in the annotated assembly, or refers to it in another one.
    private static string AttributeName(MetadataReader metadata, CustomAttribute attribute)
    {
        var owner = attribute.Constructor.Kind == HandleKind.MethodDefinition
            ? metadata.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType()
            : metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;

        return metadata.GetString(owner.Kind == HandleKind.TypeDefinition
            ? metadata.GetTypeDefinition((TypeDefinitionHandle)owner).Name
            : metadata.GetTypeReference((TypeReferenceHandle)owner).Name);
    }

    // ECMA-335 II.23.3: a two-byte prolog, the argument (one byte, or a length and that many bytes) and a
    // two-byte count of named arguments.
    private static NullableAnnotation[] Decode(byte[] blob)
    {
        const int Prolog = 2;
        const int Length = 4;
        const int NamedCount = 2;
        var isSingle = blob.Length == Prolog + 1 + NamedCount;
        var values = isSingle ? blob.Skip(Prolog).Take(1) : blob.Skip(Prolog + Length).SkipLast(NamedCount);

        return [.. values.Select(value => (NullableAnnotation)value)];
    }
}
