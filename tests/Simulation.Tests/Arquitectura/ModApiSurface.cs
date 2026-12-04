using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

/// <summary>Text form of a public API surface, one line per type and per member (ADR-0021 D6).</summary>
internal static class ModApiSurface
{
    private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance
        | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The surface of the given types in ordinal order. Every line starts with the type name.</summary>
    public static IReadOnlyList<string> Describe(IEnumerable<Type> types) =>
        types.SelectMany(DescribeType).Order(StringComparer.Ordinal).ToList();

    /// <summary>Fails unless both lists are equal line by line, listing what was removed (-) and added (+).</summary>
    public static void AssertMatches(IReadOnlyList<string> golden, IReadOnlyList<string> actual)
    {
        var differences = golden.Except(actual).Select(line => "- " + line)
            .Concat(actual.Except(golden).Select(line => "+ " + line))
            .ToList();

        Assert.True(
            differences.Count == 0,
            "The public surface differs from the golden list. Update the list and ModApiInfo.Version (ADR-0021 D6):\n"
            + string.Join('\n', differences));
        Assert.Equal(golden, actual);
    }

    private static IEnumerable<string> DescribeType(Type type)
    {
        yield return $"{type} type {TypeKind(type)}{Ancestors(type)}{GenericSuffix(type.GetGenericArguments())}";

        foreach (var member in type.GetMembers(DeclaredMembers))
        {
            var line = member switch
            {
                FieldInfo field => DescribeField(field),
                ConstructorInfo constructor => DescribeConstructor(constructor),
                PropertyInfo property => DescribeProperty(property),
                EventInfo declaredEvent => DescribeEvent(declaredEvent),
                MethodInfo method => DescribeMethod(method),
                // Nested types are exported types of their own.
                _ => null,
            };
            if (line is not null)
            {
                yield return $"{type} {line}";
            }
        }
    }

    private static string TypeKind(Type type)
    {
        if (type.IsEnum)
        {
            return "enum";
        }

        if (type.IsInterface)
        {
            return "interface";
        }

        if (type.IsValueType)
        {
            var isReadOnly = type.IsDefined(typeof(IsReadOnlyAttribute), false) ? "readonly " : string.Empty;
            return isReadOnly + (type.IsByRefLike ? "ref struct" : "struct");
        }

        if (type.IsAbstract)
        {
            return type.IsSealed ? "static class" : "abstract class";
        }

        return type.IsSealed ? "sealed class" : "class";
    }

    private static string Ancestors(Type type)
    {
        if (type.IsEnum)
        {
            return $" : {Enum.GetUnderlyingType(type)}";
        }

        var ancestors = type.GetInterfaces().Select(contract => contract.ToString()).Order(StringComparer.Ordinal).ToList();
        if (type.IsClass && type.BaseType is { } parent && parent != typeof(object))
        {
            ancestors.Insert(0, parent.ToString());
        }

        return ancestors.Count == 0 ? string.Empty : " : " + string.Join(", ", ancestors);
    }

    // Only the values of enum members are listed: for other constants the surface is the signature.
    private static string? DescribeField(FieldInfo field)
    {
        var isVisible = field.IsPublic || ((field.IsFamily || field.IsFamilyOrAssembly) && IsOpen(field));
        if (!isVisible || field.IsSpecialName)
        {
            return null;
        }

        var access = field.IsPublic ? string.Empty : "protected ";
        var storage = field switch
        {
            { IsLiteral: true } => "const ",
            { IsStatic: true, IsInitOnly: true } => "static readonly ",
            { IsStatic: true } => "static ",
            { IsInitOnly: true } => "readonly ",
            _ => string.Empty,
        };
        var value = field.DeclaringType!.IsEnum
            ? string.Create(CultureInfo.InvariantCulture, $" = {field.GetRawConstantValue()}")
            : string.Empty;

        return $"field {access}{storage}{field.FieldType} {field.Name}{value}";
    }

    private static string? DescribeConstructor(ConstructorInfo constructor) =>
        IsVisible(constructor) ? $"constructor {Modifiers(constructor)}({Parameters(constructor.GetParameters())})" : null;

    // Operators are the only special-name methods that no property or event line already covers.
    private static string? DescribeMethod(MethodInfo method)
    {
        if (!IsVisible(method) || (method.IsSpecialName && !method.Name.StartsWith("op_", StringComparison.Ordinal)))
        {
            return null;
        }

        return $"method {Modifiers(method)}{method.ReturnType} {method.Name}"
            + $"{GenericSuffix(method.GetGenericArguments())}({Parameters(method.GetParameters())})";
    }

    private static string? DescribeProperty(PropertyInfo property)
    {
        var accessors = property.GetAccessors(true).Where(IsVisible).ToList();
        if (accessors.Count == 0)
        {
            return null;
        }

        var texts = accessors
            .Select(accessor => $"{Modifiers(accessor)}{AccessorKeyword(accessor)};")
            .Order(StringComparer.Ordinal);
        var indices = property.GetIndexParameters();
        var index = indices.Length == 0 ? string.Empty : $"[{Parameters(indices)}]";

        return $"property {property.PropertyType} {property.Name}{index} {{ {string.Join(' ', texts)} }}";
    }

    private static string AccessorKeyword(MethodInfo accessor)
    {
        if (accessor.ReturnType != typeof(void))
        {
            return "get";
        }

        return accessor.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) ? "init" : "set";
    }

    private static string? DescribeEvent(EventInfo declaredEvent)
    {
        var add = declaredEvent.GetAddMethod(true)!;

        return IsVisible(add) ? $"event {Modifiers(add)}{declaredEvent.EventHandlerType} {declaredEvent.Name}" : null;
    }

    // A protected member is part of the surface only where a mod can derive from the type.
    private static bool IsOpen(MemberInfo member) => !member.DeclaringType!.IsSealed;

    private static bool IsVisible(MethodBase method) =>
        method.IsPublic || ((method.IsFamily || method.IsFamilyOrAssembly) && IsOpen(method));

    private static string Modifiers(MethodBase method)
    {
        var access = method.IsPublic ? string.Empty : "protected ";
        var kind = method switch
        {
            { IsStatic: true, IsConstructor: false } => "static ",
            { IsAbstract: true } => "abstract ",
            // A final virtual method is a sealed interface implementation: nothing to override.
            { IsVirtual: true, IsFinal: false } => "virtual ",
            _ => string.Empty,
        };

        return access + kind;
    }

    private static string Parameters(IEnumerable<ParameterInfo> parameters) =>
        string.Join(", ", parameters.Select(Parameter));

    private static string Parameter(ParameterInfo parameter)
    {
        var type = parameter.ParameterType;
        var passing = parameter.IsDefined(typeof(ParamArrayAttribute), false) ? "params " : string.Empty;
        if (type.IsByRef)
        {
            passing = parameter.IsOut ? "out " : parameter.IsIn ? "in " : "ref ";
            type = type.GetElementType()!;
        }

        var fallback = parameter.HasDefaultValue
            ? " = " + (Convert.ToString(parameter.DefaultValue, CultureInfo.InvariantCulture) is { Length: > 0 } text
                ? text
                : "default")
            : string.Empty;

        return $"{passing}{type} {parameter.Name}{fallback}";
    }

    private static string GenericSuffix(Type[] arguments)
    {
        var constrained = arguments.Where(argument => argument.IsGenericParameter).Select(GenericParameter).ToList();

        return constrained.Count == 0 ? string.Empty : $"<{string.Join(", ", constrained)}>";
    }

    private static string GenericParameter(Type argument)
    {
        var attributes = argument.GenericParameterAttributes;
        var isStruct = attributes.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint);
        var constraints = new List<string>();
        if (isStruct)
        {
            constraints.Add("struct");
        }

        if (attributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint))
        {
            constraints.Add("class");
        }

        // A struct constraint already implies both the default constructor and System.ValueType.
        constraints.AddRange(argument.GetGenericParameterConstraints()
            .Where(constraint => !(isStruct && constraint == typeof(ValueType)))
            .Select(constraint => constraint.ToString())
            .Order(StringComparer.Ordinal));
        if (!isStruct && attributes.HasFlag(GenericParameterAttributes.DefaultConstructorConstraint))
        {
            constraints.Add("new()");
        }

        var variance = attributes.HasFlag(GenericParameterAttributes.Covariant) ? "out "
            : attributes.HasFlag(GenericParameterAttributes.Contravariant) ? "in "
            : string.Empty;

        return constraints.Count == 0
            ? variance + argument.Name
            : $"{variance}{argument.Name} : {string.Join(", ", constraints)}";
    }
}
