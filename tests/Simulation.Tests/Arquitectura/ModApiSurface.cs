using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using TheGrass.ModApi;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

/// <summary>Text form of a public API surface, one line per type and per member (ADR-0021 D6).</summary>
internal static class ModApiSurface
{
    private const string GoldenFileName = "modapi-superficie.txt";
    private const string VersionPrefix = "# version ";

    private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance
        | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    // The compiler puts these on constructors and types for the sake of older compilers: no author wrote them.
    private static readonly string[] CompilerGuards =
    [
        "Constructors of types with required members are not supported in this version of your compiler.",
        "Types with embedded references are not supported in this version of your compiler.",
    ];

    // The closed list of constants whose value is not recorded: both are raised on purpose and have their own rules.
    private static readonly string[] UnrecordedValues =
    [
        $"{typeof(ModApiInfo)}.{nameof(ModApiInfo.Version)}",
        $"{typeof(DetMath)}.{nameof(DetMath.Version)}",
    ];

    /// <summary>
    /// The surface of the given types, and of their protected nested types, in ordinal order. Every line starts
    /// with the type name.
    /// </summary>
    public static IReadOnlyList<string> Describe(IEnumerable<Type> types) =>
        types.SelectMany(type => ProtectedNested(type).Prepend(type))
            .SelectMany(DescribeType)
            .Order(StringComparer.Ordinal)
            .ToList();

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

    // Protected nested types are not exported types, yet a mod that derives from the outer type sees them.
    private static IEnumerable<Type> ProtectedNested(Type type) =>
        type.IsSealed
            ? []
            : type.GetNestedTypes(BindingFlags.NonPublic).Where(IsProtected).SelectMany(WithVisibleNested);

    private static IEnumerable<Type> WithVisibleNested(Type type) =>
        type.GetNestedTypes(BindingFlags.Public)
            .SelectMany(WithVisibleNested)
            .Concat(ProtectedNested(type))
            .Prepend(type);

    private static bool IsProtected(Type nested) => nested.IsNestedFamily || nested.IsNestedFamORAssem;

    private static IEnumerable<string> DescribeType(Type type)
    {
        var access = IsProtected(type) ? "protected " : string.Empty;
        yield return $"{type} type {Obsolete(type)}{access}{TypeKind(type)}{Ancestors(type)}"
            + GenericSuffix(type.GetGenericArguments());

        foreach (var member in type.GetMembers(DeclaredMembers))
        {
            var line = member switch
            {
                FieldInfo field => DescribeField(field),
                ConstructorInfo constructor => DescribeConstructor(constructor),
                PropertyInfo property => DescribeProperty(property),
                EventInfo declaredEvent => DescribeEvent(declaredEvent),
                MethodInfo method => DescribeMethod(method),
                // Nested types are described as types of their own.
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
            var isReadOnly = IsReadOnly(type) ? "readonly " : string.Empty;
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

    private static string? DescribeField(FieldInfo field)
    {
        var isVisible = field.IsPublic || ((field.IsFamily || field.IsFamilyOrAssembly) && IsOpen(field));
        if (!isVisible || field.IsSpecialName)
        {
            return null;
        }

        var access = field.IsPublic ? string.Empty : "protected ";
        // A decimal constant is stored as a static readonly field that carries its value in an attribute.
        var decimalConstant = field.GetCustomAttribute<DecimalConstantAttribute>();
        var storage = field switch
        {
            _ when field.IsLiteral || decimalConstant is not null => "const ",
            { IsStatic: true, IsInitOnly: true } => "static readonly ",
            { IsStatic: true } => "static ",
            { IsInitOnly: true } => "readonly ",
            _ => string.Empty,
        };
        var type = field.FieldType;
        var reference = type.IsByRef ? Reference(IsReadOnly(field)) : string.Empty;
        var name = SurfaceTypeName.Of(
            type.IsByRef ? type.GetElementType()! : type, field.GetCustomAttributesData(), field.DeclaringType!);

        return $"field {Obsolete(field)}{access}{Required(field)}{storage}{reference}{name} {field.Name}"
            + ConstantValue(field, decimalConstant);
    }

    // Mods compile the value of a constant into their own assembly, so the value is part of the surface.
    private static string ConstantValue(FieldInfo field, DecimalConstantAttribute? decimalConstant)
    {
        var isConstant = field.IsLiteral || decimalConstant is not null;
        if (!isConstant || UnrecordedValues.Contains($"{field.DeclaringType}.{field.Name}"))
        {
            return string.Empty;
        }

        return " = " + Literal(field.IsLiteral ? field.GetRawConstantValue() : decimalConstant!.Value);
    }

    private static string? DescribeConstructor(ConstructorInfo constructor)
    {
        if (!IsVisible(constructor))
        {
            return null;
        }

        var setsRequired = constructor.IsDefined(typeof(SetsRequiredMembersAttribute), false)
            ? "sets-required "
            : string.Empty;

        return $"constructor {Obsolete(constructor)}{Modifiers(constructor)}{setsRequired}"
            + $"({Parameters(constructor.GetParameters())})";
    }

    // Operators are the only special-name methods that no property or event line already covers.
    private static string? DescribeMethod(MethodInfo method)
    {
        if (!IsVisible(method) || (method.IsSpecialName && !method.Name.StartsWith("op_", StringComparison.Ordinal)))
        {
            return null;
        }

        return $"method {Obsolete(method)}{Modifiers(method)}{Result(method.ReturnParameter)} {method.Name}"
            + $"{GenericSuffix(method.GetGenericArguments())}({Parameters(method.GetParameters())})";
    }

    private static string Result(ParameterInfo result)
    {
        var type = result.ParameterType;
        var reference = type.IsByRef ? Reference(IsReadOnly(result)) : string.Empty;

        return reference + TypeName(result);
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
        var type = property.PropertyType;
        var reference = type.IsByRef ? Reference(IsReadOnly(property.GetGetMethod(true)!.ReturnParameter)) : string.Empty;
        var name = SurfaceTypeName.Of(
            type.IsByRef ? type.GetElementType()! : type, property.GetCustomAttributesData(), property.DeclaringType!);
        // The parameters of an accessor, unlike those of the property, lead to the annotations that apply to them.
        var indices = accessors[0].GetParameters().Take(property.GetIndexParameters().Length).ToList();
        var index = indices.Count == 0 ? string.Empty : $"[{Parameters(indices)}]";

        return $"property {Obsolete(property)}{Required(property)}{reference}{name} {property.Name}{index}"
            + $" {{ {string.Join(' ', texts)} }}";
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
        if (!IsVisible(add))
        {
            return null;
        }

        var name = SurfaceTypeName.Of(
            declaredEvent.EventHandlerType!, declaredEvent.GetCustomAttributesData(), declaredEvent.DeclaringType!);

        return $"event {Obsolete(declaredEvent)}{Modifiers(add)}{name} {declaredEvent.Name}";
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
            { IsStatic: true, IsAbstract: true } => "static abstract ",
            { IsStatic: true, IsVirtual: true } => "static virtual ",
            { IsStatic: true, IsConstructor: false } => "static ",
            { IsAbstract: true } => "abstract ",
            // A final virtual method is a sealed interface implementation: nothing to override.
            { IsVirtual: true, IsFinal: false } => "virtual ",
            _ => string.Empty,
        };
        // Only members of mutable structs carry the attribute: they promise not to change the value.
        var readOnly = IsReadOnly(method) ? "readonly " : string.Empty;

        return access + kind + readOnly;
    }

    private static bool IsReadOnly(ICustomAttributeProvider element) =>
        element.IsDefined(typeof(IsReadOnlyAttribute), false);

    private static string Reference(bool isReadOnly) => isReadOnly ? "ref readonly " : "ref ";

    private static string Required(MemberInfo member) =>
        member.IsDefined(typeof(RequiredMemberAttribute), false) ? "required " : string.Empty;

    private static string Obsolete(MemberInfo member)
    {
        var obsolete = member.GetCustomAttribute<ObsoleteAttribute>(false);
        if (obsolete is null || CompilerGuards.Contains(obsolete.Message))
        {
            return string.Empty;
        }

        return obsolete.IsError ? "obsolete-error " : "obsolete ";
    }

    private static string Parameters(IEnumerable<ParameterInfo> parameters) =>
        string.Join(", ", parameters.Select(Parameter));

    private static string Parameter(ParameterInfo parameter) =>
        $"{Passing(parameter)}{TypeName(parameter)} {parameter.Name}{DefaultSuffix(parameter)}";

    // The type of a parameter or of a return value, without the mark of being passed by reference.
    private static string TypeName(ParameterInfo parameter)
    {
        var type = parameter.ParameterType;

        return SurfaceTypeName.Of(
            type.IsByRef ? type.GetElementType()! : type, parameter.GetCustomAttributesData(), parameter.Member);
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

        // A "ref readonly" parameter is also marked as input: it has to be told apart first.
        if (parameter.IsDefined(typeof(RequiresLocationAttribute), false))
        {
            return Reference(true);
        }

        return parameter.IsIn ? "in " : Reference(false);
    }

    private static string DefaultSuffix(ParameterInfo parameter) =>
        parameter.HasDefaultValue ? " = " + Literal(parameter.DefaultValue) : string.Empty;

    // Text is quoted, so that "" differs from no value, and escaped, so that it never breaks the line.
    private static string Literal(object? value) => value switch
    {
        null => "default",
        string text => $"\"{Escape(text)}\"",
        char character => $"'{Escape(character.ToString())}'",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };

    private static string Escape(string text) => text
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("\"", "\\\"", StringComparison.Ordinal)
        .Replace("\r", "\\r", StringComparison.Ordinal)
        .Replace("\n", "\\n", StringComparison.Ordinal);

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

        var annotation = SurfaceTypeName.AnnotationOf(argument);
        if (attributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint))
        {
            constraints.Add(annotation == NullableAnnotation.Nullable ? "class?" : "class");
        }
        else if (!isStruct && annotation == NullableAnnotation.NotNull)
        {
            constraints.Add("notnull");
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

/// <summary>The values the compiler writes in its nullability metadata.</summary>
internal enum NullableAnnotation : byte
{
    Oblivious = 0,
    NotNull = 1,
    Nullable = 2,
}

/// <summary>A type name as <see cref="Type.ToString"/> writes it, with "?" after every nullable reference.</summary>
internal static class SurfaceTypeName
{
    private const string AnnotationAttribute = "System.Runtime.CompilerServices.NullableAttribute";
    private const string ContextAttribute = "System.Runtime.CompilerServices.NullableContextAttribute";

    /// <summary>
    /// The name of the type of an element, given the attributes of the element and the member that encloses it.
    /// </summary>
    public static string Of(Type type, IEnumerable<CustomAttributeData> attributes, MemberInfo context) =>
        Write(type, new Annotations(Read(attributes, context)));

    /// <summary>The annotation of a generic parameter itself, which tells its nullability constraint.</summary>
    public static NullableAnnotation AnnotationOf(Type genericParameter)
    {
        var context = (MemberInfo?)genericParameter.DeclaringMethod ?? genericParameter.DeclaringType!;

        return Read(genericParameter.GetCustomAttributesData(), context)[0];
    }

    // The compiler leaves an annotation out where it equals the context of the nearest enclosing member.
    private static NullableAnnotation[] Read(IEnumerable<CustomAttributeData> attributes, MemberInfo context)
    {
        var found = Find(attributes, AnnotationAttribute);
        for (var current = context; found is null && current is not null; current = current.DeclaringType)
        {
            found = Find(current.GetCustomAttributesData(), ContextAttribute);
        }

        return found ?? [NullableAnnotation.Oblivious];
    }

    private static NullableAnnotation[]? Find(IEnumerable<CustomAttributeData> attributes, string name)
    {
        var attribute = attributes.FirstOrDefault(data => data.AttributeType.FullName == name);

        return attribute?.ConstructorArguments[0].Value switch
        {
            byte single => [(NullableAnnotation)single],
            IEnumerable<CustomAttributeTypedArgument> several =>
                [.. several.Select(argument => (NullableAnnotation)(byte)argument.Value!)],
            _ => null,
        };
    }

    // The annotations follow the type in pre-order. Non-generic value types take none, and neither does the
    // Nullable<T> wrapper, whose name already says what it is.
    private static string Write(Type type, Annotations annotations)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return $"{type.GetGenericTypeDefinition().FullName}[{Write(underlying, annotations)}]";
        }

        if (type is { IsValueType: true, IsGenericType: false, IsGenericParameter: false })
        {
            return type.ToString();
        }

        var mark = annotations.Next() == NullableAnnotation.Nullable ? "?" : string.Empty;
        if (type.IsArray)
        {
            var element = type.GetElementType()!;
            var brackets = type.ToString()[element.ToString().Length..];
            return Write(element, annotations) + brackets + mark;
        }

        if (!type.IsGenericType)
        {
            return type + mark;
        }

        var arguments = string.Join(',', type.GetGenericArguments().Select(argument => Write(argument, annotations)));
        return $"{type.GetGenericTypeDefinition().FullName}[{arguments}]{mark}";
    }

    // A single annotation stands for every position of the type.
    private sealed class Annotations(NullableAnnotation[] values)
    {
        private int _next;

        public NullableAnnotation Next() => values.Length == 1 ? values[0] : values[_next++];
    }
}
