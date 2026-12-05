using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace TheGrass.Simulation.Tests.Arquitectura;

/// <summary>The attributes of null-state analysis: a mod compiles against the promises they make.</summary>
internal static class ModApiSurfacePromises
{
    private static readonly Type[] Analysed =
    [
        typeof(AllowNullAttribute),
        typeof(DisallowNullAttribute),
        typeof(DoesNotReturnAttribute),
        typeof(DoesNotReturnIfAttribute),
        typeof(MaybeNullAttribute),
        typeof(MaybeNullWhenAttribute),
        typeof(MemberNotNullAttribute),
        typeof(MemberNotNullWhenAttribute),
        typeof(NotNullAttribute),
        typeof(NotNullIfNotNullAttribute),
        typeof(NotNullWhenAttribute),
    ];

    /// <summary>The analysis attributes among the given ones, as written in source.</summary>
    public static IEnumerable<string> Of(IEnumerable<CustomAttributeData> attributes) =>
        attributes.Where(attribute => Analysed.Contains(attribute.AttributeType)).Select(Text);

    /// <summary>The prefix of a line element, in ordinal order, so that the order in source does not matter.</summary>
    public static string Prefix(IEnumerable<string> promises) =>
        string.Concat(promises.Order(StringComparer.Ordinal).Select(promise => promise + " "));

    private static string Text(CustomAttributeData attribute)
    {
        var name = attribute.AttributeType.Name[..^nameof(Attribute).Length];
        var arguments = attribute.ConstructorArguments.SelectMany(Values).Select(ModApiSurface.Literal).ToList();

        return arguments.Count == 0 ? $"[{name}]" : $"[{name}({string.Join(", ", arguments)})]";
    }

    // A "params" argument arrives as one list of arguments.
    private static IEnumerable<object?> Values(CustomAttributeTypedArgument argument) =>
        argument.Value is IEnumerable<CustomAttributeTypedArgument> several
            ? several.SelectMany(Values)
            : [argument.Value];
}
