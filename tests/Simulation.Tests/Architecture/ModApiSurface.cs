using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using TheGrass.ModApi;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>Text form of a public API surface, one line per type and per member (ADR-0021 D6).</summary>
internal static class ModApiSurface
{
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
            + SurfaceTypeName.GenericSuffix(type.GetGenericArguments());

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

        var declared = ModApiSurfaceMetadata.Interfaces(type);
        // An interface that only comes with the base class is annotated where that class declares it.
        var ancestors = type.GetInterfaces()
            .Select(contract => declared.TryGetValue(contract, out var annotations)
                ? SurfaceTypeName.OfAncestor(contract, annotations, type)
                : contract.ToString())
            .Order(StringComparer.Ordinal)
            .ToList();
        if (type.IsClass && type.BaseType is { } parent && parent != typeof(object))
        {
            ancestors.Insert(0, SurfaceTypeName.OfAncestor(parent, type.GetCustomAttributesData(), type));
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

        return $"field {Obsolete(field)}{Promises(field.GetCustomAttributesData())}{access}{Required(field)}"
            + $"{storage}{reference}{name} {field.Name}{ConstantValue(field, decimalConstant)}";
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

        return $"method {Obsolete(method)}{Promises(method.GetCustomAttributesData())}{Modifiers(method)}"
            + $"{Promises(method.ReturnParameter.GetCustomAttributesData())}{Result(method.ReturnParameter)} "
            + $"{method.Name}{SurfaceTypeName.GenericSuffix(method.GetGenericArguments())}"
            + $"({Parameters(method.GetParameters())})";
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

        var onProperty = ModApiSurfacePromises.Of(property.GetCustomAttributesData()).ToList();
        var texts = accessors
            .Select(accessor => (Accessor: accessor, Text: $"{Modifiers(accessor)}{AccessorKeyword(accessor)};"))
            .OrderBy(entry => entry.Text, StringComparer.Ordinal)
            .Select(entry => AccessorPromises(entry.Accessor, onProperty) + entry.Text)
            .ToList();
        var type = property.PropertyType;
        var reference = type.IsByRef ? Reference(IsReadOnly(property.GetGetMethod(true)!.ReturnParameter)) : string.Empty;
        var name = SurfaceTypeName.Of(
            type.IsByRef ? type.GetElementType()! : type, property.GetCustomAttributesData(), property.DeclaringType!);
        // The parameters of an accessor, unlike those of the property, lead to the annotations that apply to them.
        var indices = accessors[0].GetParameters().Take(property.GetIndexParameters().Length).ToList();
        var index = indices.Count == 0 ? string.Empty : $"[{Parameters(indices)}]";

        return $"property {Obsolete(property)}{ModApiSurfacePromises.Prefix(onProperty)}{Required(property)}"
            + $"{reference}{name} {property.Name}{index} {{ {string.Join(' ', texts)} }}";
    }

    // The promises about the value of a property are recorded where it comes out or goes in. Others are repeated
    // there by the compiler: those are written once, on the property.
    private static string AccessorPromises(MethodInfo accessor, IEnumerable<string> onProperty)
    {
        var value = accessor.ReturnType == typeof(void) ? accessor.GetParameters()[^1] : accessor.ReturnParameter;
        var attributes = accessor.GetCustomAttributesData().Concat(value.GetCustomAttributesData());

        return ModApiSurfacePromises.Prefix(ModApiSurfacePromises.Of(attributes).Except(onProperty));
    }

    private static string Promises(IEnumerable<CustomAttributeData> attributes) =>
        ModApiSurfacePromises.Prefix(ModApiSurfacePromises.Of(attributes));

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
        $"{Promises(parameter.GetCustomAttributesData())}{Receiver(parameter)}{Passing(parameter)}"
            + $"{TypeName(parameter)} {parameter.Name}{DefaultSuffix(parameter)}";

    private static string Receiver(ParameterInfo parameter) =>
        parameter.Position == 0 && parameter.Member.IsDefined(typeof(ExtensionAttribute), false)
            ? "this "
            : string.Empty;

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
    internal static string Literal(object? value) => value switch
    {
        null => "default",
        string text => $"\"{Escape(text)}\"",
        char character => $"'{Escape(character.ToString())}'",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };

    private static string Escape(string text) => string.Concat(text.Select(Escape));

    private static string Escape(char character) => character switch
    {
        '\\' => "\\\\",
        '"' => "\\\"",
        '\r' => "\\r",
        '\n' => "\\n",
        _ when char.IsControl(character) => string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}"),
        _ => character.ToString(),
    };
}

/// <summary>The values the compiler writes in its nullability metadata.</summary>
internal enum NullableAnnotation : byte
{
    Oblivious = 0,
    NotNull = 1,
    Nullable = 2,
}

/// <summary>
/// Type names as <see cref="Type.ToString"/> writes them, with "?" after every nullable reference, and the
/// declarations of generic parameters.
/// </summary>
internal static class SurfaceTypeName
{
    private const string AnnotationAttribute = "System.Runtime.CompilerServices.NullableAttribute";
    private const string ContextAttribute = "System.Runtime.CompilerServices.NullableContextAttribute";

    /// <summary>
    /// The name of the type of an element, given the attributes of the element and the member that encloses it.
    /// </summary>
    public static string Of(Type type, IEnumerable<CustomAttributeData> attributes, MemberInfo context) =>
        Write(type, new Annotations(Read(attributes, context)));

    /// <summary>The name of a base class, whose annotations are among the attributes of the deriving type.</summary>
    public static string OfAncestor(Type ancestor, IEnumerable<CustomAttributeData> attributes, Type heir) =>
        WithoutOwnMark(Of(ancestor, attributes, heir));

    /// <summary>The name of a declared interface, given the annotations of its declaration, if it has any.</summary>
    public static string OfAncestor(Type ancestor, NullableAnnotation[]? annotations, Type heir) =>
        WithoutOwnMark(OfDeclared(ancestor, annotations, heir));

    // Nothing derives from a nullable type: a mark on the ancestor itself only echoes the context of the heir.
    private static string WithoutOwnMark(string name) => name.TrimEnd('?');

    private static string OfDeclared(Type type, NullableAnnotation[]? annotations, MemberInfo context) =>
        Write(type, new Annotations(annotations ?? ContextOf(context)));

    /// <summary>The list of generic parameters among the arguments, with variance and constraints.</summary>
    public static string GenericSuffix(Type[] arguments)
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
            // "unmanaged" is a stricter "struct", told apart only by an attribute of the parameter.
            constraints.Add(argument.IsDefined(typeof(IsUnmanagedAttribute), false) ? "unmanaged" : "struct");
        }

        var annotation = AnnotationOf(argument);
        if (attributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint))
        {
            constraints.Add(annotation == NullableAnnotation.Nullable ? "class?" : "class");
        }
        else if (!isStruct && annotation == NullableAnnotation.NotNull)
        {
            constraints.Add("notnull");
        }

        // A struct constraint already implies both the default constructor and System.ValueType.
        var annotated = ModApiSurfaceMetadata.Constraints(argument);
        constraints.AddRange(argument.GetGenericParameterConstraints()
            .Where(constraint => !(isStruct && constraint == typeof(ValueType)))
            .Select(constraint => OfDeclared(constraint, annotated.GetValueOrDefault(constraint), ContextMember(argument)))
            .Order(StringComparer.Ordinal));
        if (!isStruct && attributes.HasFlag(GenericParameterAttributes.DefaultConstructorConstraint))
        {
            constraints.Add("new()");
        }

        return constraints;
    }

    // The annotation of a generic parameter itself tells its nullability constraint.
    private static NullableAnnotation AnnotationOf(Type genericParameter) =>
        Read(genericParameter.GetCustomAttributesData(), ContextMember(genericParameter))[0];

    private static MemberInfo ContextMember(Type genericParameter) =>
        (MemberInfo?)genericParameter.DeclaringMethod ?? genericParameter.DeclaringType!;

    // The compiler leaves an annotation out where it equals the context of the nearest enclosing member.
    private static NullableAnnotation[] Read(IEnumerable<CustomAttributeData> attributes, MemberInfo context) =>
        Find(attributes, AnnotationAttribute) ?? ContextOf(context);

    private static NullableAnnotation[] ContextOf(MemberInfo member)
    {
        NullableAnnotation[]? found = null;
        for (var current = member; found is null && current is not null; current = current.DeclaringType)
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
