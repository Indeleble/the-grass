using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace TheGrass.Simulation.Tests.Arquitectura;

// A generic that hashes its own type parameter is harmless until a text is bound to it. Generics of the
// scanned assembly are opened, and those of the assemblies named, following the generics that they call.
internal static class GenericTextHashes
{
    public static IEnumerable<string> AskedBy(MethodIl code, IReadOnlyList<Assembly> opened)
    {
        var modules = opened.Select(assembly => assembly.ManifestModule).Append(code.Method.Module).ToHashSet();

        return from called in GenericCallsIn(code, modules)
               from parameter in ParametersHashedBy(DefinitionOf(called), modules)
               let api = TextHolders.ApiFor(BoundTo(called, parameter))
               where api is not null
               select api;
    }

    private static IEnumerable<MethodBase> GenericCallsIn(MethodIl code, HashSet<Module> modules) =>
        from instruction in code.Instructions
        where instruction.Code.OperandType == OperandType.InlineMethod
        let called = code.ResolveMethod(instruction)
        where modules.Contains(called.Module)
            && (called.IsGenericMethod || called.DeclaringType is { IsGenericType: true })
        select called;

    // Generics call each other, and themselves, so what each one hashes is spread until nothing grows.
    private static HashSet<Type> ParametersHashedBy(MethodBase definition, HashSet<Module> modules)
    {
        var hashed = new Dictionary<MethodBase, HashSet<Type>>();
        var calls = new List<(MethodBase Caller, MethodBase Called)>();
        var pending = new Stack<MethodBase>([definition]);
        while (pending.TryPop(out var method))
        {
            if (hashed.ContainsKey(method))
            {
                continue;
            }

            var code = method.GetMethodBody() is { } body ? new MethodIl(method, body) : null;
            hashed[method] = code is null ? [] : ParametersHashedIn(code).ToHashSet();
            foreach (var called in code is null ? [] : GenericCallsIn(code, modules))
            {
                calls.Add((method, called));
                pending.Push(DefinitionOf(called));
            }
        }

        Spread(hashed, calls);

        return hashed[definition];
    }

    private static void Spread(
        Dictionary<MethodBase, HashSet<Type>> hashed, List<(MethodBase Caller, MethodBase Called)> calls)
    {
        bool grew;
        do
        {
            grew = false;
            foreach (var (caller, called) in calls)
            {
                var reached = hashed[DefinitionOf(called)]
                    .SelectMany(parameter => TextHolders.TypeParametersHashedWith(BoundTo(called, parameter)))
                    .ToList();
                foreach (var parameter in reached)
                {
                    grew |= hashed[caller].Add(parameter);
                }
            }
        }
        while (grew);
    }

    // The hashes written in the body itself. T.GetHashCode() compiles to a constrained or boxed call on
    // System.Object, a value given to the non-generic comparer is boxed just before, and a generic
    // comparer names the type that it hashes.
    private static IEnumerable<Type> ParametersHashedIn(MethodIl code)
    {
        // The one that the compiler writes for a record is reported where somebody asks for it.
        if (TextHashCalls.IsHashCodeWrittenByTheCompiler(code.Method))
        {
            return [];
        }

        var ofValues =
            from pair in code.Instructions.Zip(code.Instructions.Skip(1))
            where (pair.First.OpCode is ILOpCode.Constrained or ILOpCode.Box && code.IsObjectHashCall(pair.Second))
                || (pair.First.OpCode == ILOpCode.Box && code.IsPlainComparerHashCall(pair.Second))
            select code.ResolveType(pair.First);

        var ofComparers =
            from instruction in code.Instructions
            where instruction.Code.OperandType == OperandType.InlineMethod
            let compared = ComparerHashes.ComparedType(code.ResolveMethod(instruction))
            where compared is not null
            select compared;

        return ofValues.Concat(ofComparers).SelectMany(TextHolders.TypeParametersHashedWith);
    }

    private static MethodBase DefinitionOf(MethodBase called) => called.Module.ResolveMethod(called.MetadataToken)!;

    private static Type BoundTo(MethodBase called, Type parameter)
    {
        var arguments = parameter.DeclaringMethod is null
            ? called.DeclaringType!.GetGenericArguments()
            : called.GetGenericArguments();

        return arguments[parameter.GenericParameterPosition];
    }
}

// The hashes asked of EqualityComparer<T> and IEqualityComparer<T>: the reference alone names the type.
internal static class ComparerHashes
{
    // Calls and delegates alike: both name the method as their operand.
    public static IEnumerable<string> AskedBy(MethodIl code) => code.Instructions
        .Where(instruction => instruction.Code.OperandType == OperandType.InlineMethod)
        .Select(instruction => ApiFor(code.ResolveMethod(instruction)))
        .OfType<string>();

    // The type that this method hashes, if it is the GetHashCode of a generic comparer.
    public static Type? ComparedType(MethodBase called)
    {
        if (called is not { Name: nameof(GetHashCode), DeclaringType: { IsGenericType: true } comparer })
        {
            return null;
        }

        var definition = comparer.GetGenericTypeDefinition();
        var isComparer = definition == typeof(EqualityComparer<>) || definition == typeof(IEqualityComparer<>);

        return isComparer && called.GetParameters().Length == 1 ? comparer.GetGenericArguments()[0] : null;
    }

    private static string? ApiFor(MethodBase called)
    {
        var compared = ComparedType(called);
        if (compared == typeof(string))
        {
            return called.DeclaringType!.IsInterface
                ? TextHashCalls.TextInterfaceHashCode
                : TextHashCalls.TextEqualityHashCode;
        }

        return TextHolders.Holds(compared) ? TextHashCalls.TextHolderHashCode : null;
    }
}
