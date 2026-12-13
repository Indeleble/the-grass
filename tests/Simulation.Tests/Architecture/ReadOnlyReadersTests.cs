using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

// Story caminos 004 (TD-204): an evaluator cannot write through what it reads. The reading interfaces of the
// preview hold only queries, and no evaluator turns the world into a concrete class to reach its writers.
public sealed class ReadOnlyReadersTests
{
    private static readonly Assembly Simulation = typeof(IWorldReaders).Assembly;

    [Fact]
    public void WorldReaders_ExposeTheRoadNetworkReader()
    {
        var roads = typeof(IWorldReaders).GetProperty("Roads");

        Assert.NotNull(roads);
        Assert.Equal(typeof(IRoadNetworkReader), roads.PropertyType);
    }

    [Fact]
    public void ReadingInterfacesOfThePreview_HaveOnlyQueries()
    {
        Assert.Empty(ReaderRules.ReadingInterfaces(Simulation).SelectMany(ReaderRules.Writers));
    }

    [Theory]
    [InlineData(typeof(IReaderWithVoidMethod))]
    [InlineData(typeof(IReaderWithSetter))]
    [InlineData(typeof(IReaderWithWritingParent))]
    public void ReadingInterfaceThatCanWrite_IsReported(Type reader)
    {
        Assert.NotEmpty(ReaderRules.Writers(reader));
    }

    [Fact]
    public void ReadingInterfaceWithQueriesOnly_IsNotReported()
    {
        Assert.Empty(ReaderRules.Writers(typeof(IRoadRulesReader)));
    }

    // A method that only copies the state into a buffer of the caller is a query, although it returns nothing.
    [Fact]
    public void ReadingInterfaceThatCopiesIntoABufferOfTheCaller_IsNotReported()
    {
        Assert.Empty(ReaderRules.Writers(typeof(IReaderWithCopyOut)));
    }

    [Fact]
    public void EvaluatorsOfTheSimulation_DoNotCastTheWorldToAClass()
    {
        var evaluators = Simulation.GetTypes().Where(ReaderRules.IsEvaluator).ToList();

        Assert.NotEmpty(evaluators);
        Assert.Empty(evaluators.SelectMany(ReaderRules.CastsToClasses));
    }

    [Fact]
    public void EvaluatorThatCastsTheWorldToAClass_IsReported()
    {
        Assert.NotEmpty(ReaderRules.CastsToClasses(typeof(CastingEvaluator)));
    }

    [Fact]
    public void EvaluatorThatCastsTheWorldToAnInterface_IsNotReported()
    {
        Assert.Empty(ReaderRules.CastsToClasses(typeof(InterfaceCastingEvaluator)));
    }

    internal interface IReaderWithVoidMethod
    {
        void Clear();
    }

    internal interface IReaderWithCopyOut
    {
        void CopyTo(Span<int> destination);
    }

    internal interface IReaderWithSetter
    {
        int Count { get; set; }
    }

    internal interface IReaderWithWritingParent : IReaderWithVoidMethod
    {
        int Count { get; }
    }

    internal interface ICellReaders : IWorldReaders
    {
        bool IsBlocked(int cell);
    }

    internal sealed class ConcreteWorld : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException();

        public TheGrass.Simulation.World.Terrain.ITerrainReader Terrain => throw new NotSupportedException();

        public int Written { get; set; }
    }

    internal sealed class CastingEvaluator : IPlanEvaluator<int>
    {
        public void Evaluate(in int plan, IWorldReaders world, PlanEvaluation result) =>
            ((ConcreteWorld)world).Written = plan;
    }

    internal sealed class InterfaceCastingEvaluator : IPlanEvaluator<int>
    {
        public void Evaluate(in int plan, IWorldReaders world, PlanEvaluation result)
        {
            if (((ICellReaders)world).IsBlocked(plan))
            {
                result.AddPart(PlanPartClass.NotBuildable);
            }
        }
    }
}

internal static class ReaderRules
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private const string PreviewNamespace = "TheGrass.Simulation.Preview";

    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => code.Value);

    private static readonly HashSet<short> Casts =
        [OpCodes.Castclass.Value, OpCodes.Isinst.Value, OpCodes.Unbox.Value, OpCodes.Unbox_Any.Value];

    public static bool IsEvaluator(Type type) =>
        !type.IsInterface && type.GetInterfaces()
            .Any(parent => parent.IsGenericType && parent.GetGenericTypeDefinition() == typeof(IPlanEvaluator<>));

    // IWorldReaders, every interface it reaches through its properties, and the readers declared in Preview.
    public static IReadOnlyList<Type> ReadingInterfaces(Assembly assembly)
    {
        var found = new SortedDictionary<string, Type>(StringComparer.Ordinal);
        var pending = new Stack<Type>(assembly.GetTypes().Where(IsPreviewReader).Append(typeof(IWorldReaders)));
        while (pending.TryPop(out var type))
        {
            if (!found.TryAdd(type.FullName!, type))
            {
                continue;
            }

            foreach (var property in WithParents(type).SelectMany(parent => parent.GetProperties()))
            {
                if (property.PropertyType.IsInterface)
                {
                    pending.Push(property.PropertyType);
                }
            }
        }

        return [.. found.Values];
    }

    public static IEnumerable<string> Writers(Type reader) =>
        from type in WithParents(reader)
        from member in type.GetMembers(Declared)
        where member switch
        {
            MethodInfo method => !method.IsSpecialName && method.ReturnType == typeof(void) && !CopiesOut(method),
            PropertyInfo property => property.CanWrite,
            EventInfo => true,
            _ => false,
        }
        select $"{type.Name}.{member.Name}";

    private static bool CopiesOut(MethodInfo method) => method.GetParameters().Any(parameter =>
        parameter.ParameterType.IsGenericType && parameter.ParameterType.GetGenericTypeDefinition() == typeof(Span<>));

    public static IEnumerable<string> CastsToClasses(Type evaluator) =>
        from type in Nested(evaluator)
        from method in type.GetMembers(Declared).OfType<MethodBase>()
        let body = method.GetMethodBody()
        where body is not null
        from target in CastTargets(method, body.GetILAsByteArray()!)
        where !target.IsInterface
        select $"{evaluator.Name}.{method.Name} casts to {target.Name}";

    private static bool IsPreviewReader(Type type) =>
        type.IsInterface && type.Namespace == PreviewNamespace
        && (type.Name.EndsWith("Reader", StringComparison.Ordinal)
            || type.Name.EndsWith("Readers", StringComparison.Ordinal));

    private static IEnumerable<Type> WithParents(Type type) => type.GetInterfaces().Prepend(type);

    // Lambdas and iterators of an evaluator live in types the compiler nests in it.
    private static IEnumerable<Type> Nested(Type type) =>
        type.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).SelectMany(Nested).Prepend(type);

    private static IEnumerable<Type> CastTargets(MethodBase method, byte[] il)
    {
        var offset = 0;
        while (offset < il.Length)
        {
            var code = ReadOpCode(il, ref offset);
            if (Casts.Contains(code.Value))
            {
                yield return method.Module.ResolveType(
                    BitConverter.ToInt32(il, offset),
                    method.DeclaringType?.GetGenericArguments(),
                    method.IsGenericMethod ? method.GetGenericArguments() : null);
            }

            offset += OperandSize(code, il, offset);
        }
    }

    private static OpCode ReadOpCode(byte[] il, ref int offset)
    {
        short value = il[offset++];
        if (value == 0xFE)
        {
            value = (short)(0xFE00 | il[offset++]);
        }

        return OpCodesByValue[value];
    }

    private static int OperandSize(OpCode code, byte[] il, int offset) => code.OperandType switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, offset)),
        _ => 4,
    };
}
