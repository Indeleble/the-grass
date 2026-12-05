using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

/// <summary>Text form of a public API surface, one line per type and per member (ADR-0021 D6).</summary>
internal static class ModApiSurface
{
    private const string GoldenFileName = "modapi-superficie.txt";
    private const string VersionPrefix = "# version ";

    private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance
        | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The surface of the given types in ordinal order. Every line starts with the type name.</summary>
    public static IReadOnlyList<string> Describe(IEnumerable<Type> types) =>
        types.SelectMany(DescribeType).Order(StringComparer.Ordinal).ToList();

    /// <summary>
    /// Fails unless the golden file records the given version and its lines equal the surface line by line,
    /// listing what was removed (-) and added (+).
    /// </summary>
    public static void AssertMatches(IReadOnlyList<string> goldenFile, IReadOnlyList<string> actual, string version)
    {
        var recorded = RecordedVersion(goldenFile);
        var golden = goldenFile.Skip(1).ToList();
        var differences = golden.Except(actual).Select(line => "- " + line)
            .Concat(actual.Except(golden).Select(line => "+ " + line))
            .ToList();

        if (differences.Count > 0)
        {
            var advice = recorded == version
                ? $"The public surface changed but ModApiInfo.Version is still {version}. Raise it and update"
                    + " the golden list and its version line (ADR-0021 D6):"
                : $"The public surface changed. Update the golden list and its version line to {version} (ADR-0021 D6):";
            Assert.Fail(advice + "\n" + string.Join('\n', differences));
        }

        Assert.True(
            recorded == version,
            $"The golden list records version {recorded} but ModApiInfo.Version is {version}."
            + " Update its version line (ADR-0021 D6).");
        Assert.Equal(golden, actual);
    }

    /// <summary>Path of the golden list in the source tree that contains the given directory.</summary>
    public static string FindGoldenList(string startDirectory)
    {
        // The golden list is read from the source tree, so that the reviewed file is the one compared. It is
        // searched upwards from the build output: caller file paths are rewritten by deterministic builds.
        var found = SelfAndAncestors(new DirectoryInfo(startDirectory))
            .Select(root => Path.Combine(root.FullName, "tests", "Simulation.Tests", "Arquitectura", GoldenFileName))
            .FirstOrDefault(File.Exists);

        Assert.True(found is not null, $"No {GoldenFileName} in the source tree above {startDirectory}");
        return found;
    }

    private static IEnumerable<DirectoryInfo> SelfAndAncestors(DirectoryInfo directory)
    {
        for (var current = directory; current is not null; current = current.Parent)
        {
            yield return current;
        }
    }

    private static string RecordedVersion(IReadOnlyList<string> goldenFile)
    {
        Assert.True(
            goldenFile.Count > 0 && goldenFile[0].StartsWith(VersionPrefix, StringComparison.Ordinal),
            $"The golden list must start with the line \"{VersionPrefix}<ModApiInfo.Version>\" (ADR-0021 D6).");

        return goldenFile[0][VersionPrefix.Length..];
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
        var valueType = type.IsByRef ? type.GetElementType()! : type;

        return $"{Passing(parameter)}{valueType} {parameter.Name}{DefaultSuffix(parameter)}";
    }

    private static string Passing(ParameterInfo parameter)
    {
        if (!parameter.ParameterType.IsByRef)
        {
            return parameter.IsDefined(typeof(ParamArrayAttribute), false) ? "params " : string.Empty;
        }

        if (parameter.IsOut)
        {
            return "out ";
        }

        return parameter.IsIn ? "in " : "ref ";
    }

    private static string DefaultSuffix(ParameterInfo parameter)
    {
        if (!parameter.HasDefaultValue)
        {
            return string.Empty;
        }

        var text = Convert.ToString(parameter.DefaultValue, CultureInfo.InvariantCulture);

        return " = " + (string.IsNullOrEmpty(text) ? "default" : text);
    }

    private static string GenericSuffix(Type[] arguments)
    {
        var constrained = arguments.Where(argument => argument.IsGenericParameter).Select(GenericParameter).ToList();

        return constrained.Count == 0 ? string.Empty : $"<{string.Join(", ", constrained)}>";
    }

    private static string GenericParameter(Type argument)
    {
        var declaration = Variance(argument.GenericParameterAttributes) + argument.Name;
        var constraints = Constraints(argument);

        return constraints.Count == 0 ? declaration : $"{declaration} : {string.Join(", ", constraints)}";
    }

    private static string Variance(GenericParameterAttributes attributes)
    {
        if (attributes.HasFlag(GenericParameterAttributes.Covariant))
        {
            return "out ";
        }

        return attributes.HasFlag(GenericParameterAttributes.Contravariant) ? "in " : string.Empty;
    }

    private static List<string> Constraints(Type argument)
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

        return constraints;
    }
}
