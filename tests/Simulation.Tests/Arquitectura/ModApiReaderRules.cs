using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TheGrass.ModApi;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>The shape of the ModApi readers and the ban on touching entity storage (ADR-0021 D7, ADR-0006).</summary>
internal static partial class ModApiReaderRules
{
    private const BindingFlags PublicMembers = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;

    // A method that returns this only asks: the change happens when the host applies the command.
    private const string CommandReceipt = "CommandTicket";

    // The values of D7. Floating point is left out on purpose: the simulation state is exact.
    private static readonly Type[] PlainValues =
    [
        typeof(bool), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(string),
    ];

    private static readonly string[] StorageWords = ["Column", "Columns", "Row", "Rows", "Table", "Tables"];

    private static readonly string[] AttachVerbs = ["Attach", "Detach"];

    private static readonly string[] LifecycleVerbs =
        ["Add", "Create", "Delete", "Destroy", "Despawn", "Insert", "Kill", "Remove", "Spawn"];

    public static IReadOnlyList<Type> Readers(IEnumerable<Type> types) =>
        types.Where(type => type.IsInterface && ReaderName().IsMatch(type.Name)).ToList();

    /// <summary>One line per broken rule, as "Reader.Member: reason". Inherited members count as the reader's.</summary>
    public static IReadOnlyList<string> ReaderViolations(Type reader) =>
        reader.GetInterfaces().Prepend(reader)
            .SelectMany(contract => contract.GetMembers(PublicMembers))
            .SelectMany(member => Problems(member, reader.Assembly)
                .Select(problem => $"{reader.Name}.{member.Name}: {problem}"))
            .ToList();

    /// <summary>One line per storage name or direct lifecycle member, as "Type.Member: reason".</summary>
    public static IReadOnlyList<string> LifecycleViolations(Type type)
    {
        var violations = new List<string>();
        if (NamesStorage(type.Name))
        {
            violations.Add($"{type.Name}: exposes entity storage");
        }

        foreach (var member in type.GetMembers(PublicMembers | BindingFlags.DeclaredOnly))
        {
            if (NamesStorage(member.Name))
            {
                violations.Add($"{type.Name}.{member.Name}: exposes entity storage");
            }
            else if (type.IsInterface && member is MethodInfo method && ChangesEntities(method))
            {
                violations.Add($"{type.Name}.{member.Name}: creating, destroying and attaching go through commands");
            }
        }

        return violations;
    }

    private static bool NamesStorage(string name) => Words(name).Any(StorageWords.Contains);

    // Only interfaces are looked at: they are the services the game hands to a mod. A value type cannot reach it.
    private static bool ChangesEntities(MethodInfo method)
    {
        var verb = Words(method.Name).FirstOrDefault() ?? string.Empty;

        return AttachVerbs.Contains(verb)
            || (LifecycleVerbs.Contains(verb) && method.ReturnType.Name != CommandReceipt);
    }

    private static IEnumerable<string> Words(string name) => Word().Matches(name).Select(match => match.Value);

    private static IEnumerable<string> Problems(MemberInfo member, Assembly owner) => member switch
    {
        PropertyInfo property => PropertyProblems(property, owner),
        // Accessors are judged with their property or event.
        MethodInfo { IsSpecialName: false } method => MethodProblems(method, owner),
        EventInfo => ["a reader has no events: announcements are subscribed in the setup"],
        _ => [],
    };

    private static IEnumerable<string> PropertyProblems(PropertyInfo property, Assembly owner)
    {
        if (property.SetMethod is not null)
        {
            yield return "has a setter";
        }

        if (ResultProblem(property.PropertyType, owner) is { } problem)
        {
            yield return problem;
        }
    }

    private static IEnumerable<string> MethodProblems(MethodInfo method, Assembly owner)
    {
        var results = method.GetParameters()
            .Where(parameter => parameter.ParameterType.IsByRef && !parameter.IsIn)
            .Select(parameter => parameter.ParameterType.GetElementType()!)
            .Prepend(method.ReturnType);

        return results.Select(result => ResultProblem(result, owner)).OfType<string>();
    }

    private static string? ResultProblem(Type result, Assembly owner) =>
        IsValue(result, owner, []) ? null : $"hands out '{result.Name}', which is not a value";

    // "seen" stops the walk when a value leads back to its own type.
    private static bool IsValue(Type type, Assembly owner, HashSet<Type> seen)
    {
        if (PlainValues.Contains(type))
        {
            return true;
        }

        if (Wrapped(type) is { } inner)
        {
            return IsValue(inner, owner, seen);
        }

        return IsOwnStruct(type, owner) && (type.IsEnum || !seen.Add(type) || ContentsAreValues(type, owner, seen));
    }

    // What an optional value or an immutable snapshot holds; null for any other type.
    private static Type? Wrapped(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return underlying;
        }

        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ImmutableArray<>)
            ? type.GetGenericArguments()[0]
            : null;
    }

    private static bool IsOwnStruct(Type type, Assembly owner) =>
        type.IsValueType && !type.IsByRefLike && !type.IsGenericParameter
            && (type.Assembly == owner || type.Assembly == typeof(ModApiInfo).Assembly);

    private static bool ContentsAreValues(Type type, Assembly owner, HashSet<Type> seen)
    {
        const BindingFlags Contents = BindingFlags.Instance | BindingFlags.Public;

        return type.GetProperties(Contents).Select(property => property.PropertyType)
            .Concat(type.GetFields(Contents).Select(field => field.FieldType))
            .All(content => IsValue(content, owner, seen));
    }

    [GeneratedRegex("^I[A-Z].*Reader(`[0-9]+)?$")]
    private static partial Regex ReaderName();

    [GeneratedRegex("[A-Z][a-z0-9]*|[a-z0-9]+")]
    private static partial Regex Word();
}
