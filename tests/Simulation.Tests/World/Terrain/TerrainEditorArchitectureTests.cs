using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Tests.Architecture;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// Only command handlers are given write access to the terrain (ADR-0003 D6, ADR-0008 D8).
public class TerrainEditorArchitectureTests
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static;

    [Fact]
    public void ITerrainEditor_IsAnOwnerWriteAccess()
    {
        Assert.True(typeof(IOwnerWriteAccess).IsAssignableFrom(typeof(ITerrainEditor)));
    }

    [Fact]
    public void Simulation_OnlyHandsTheTerrainEditorToCommandHandlers()
    {
        Assert.Empty(HoldersOfTheEditor(typeof(ITerrainEditor).Assembly.GetTypes()));
    }

    // The test above passes while nobody asks for the editor, so the search is checked on its own.
    [Fact]
    public void TheSearch_FindsAHolderThatIsNotAHandler()
    {
        Type[] types = [typeof(Offender), typeof(LazyOffender), typeof(DigHandler)];

        Assert.Equal([typeof(Offender), typeof(LazyOffender)], HoldersOfTheEditor(types));
    }

    // Holding the grid itself must not be a way round the editor, which checks every edit first.
    [Fact]
    public void Simulation_OnlyTheTerrainEditorChangesTheLayersOfTheGrid()
    {
        Assert.Empty(CallersOfTheMutators(typeof(TerrainGrid).Assembly.GetTypes()));
    }

    [Fact]
    public void TheSearch_FindsAChangeThatDoesNotGoThroughTheEditor()
    {
        Type[] types = [typeof(Meddler), typeof(DigHandler)];

        Assert.Equal([typeof(Meddler)], CallersOfTheMutators(types));
    }

    // The grid has no internal setter today, so a stand-in with one checks that the search would see it.
    [Fact]
    public void TheSearch_FindsAChangeThroughAnInternalSetter()
    {
        Type[] types = [typeof(SetterMeddler), typeof(GetterReader)];

        Assert.Equal([typeof(SetterMeddler)], CallersOfTheMutators(types, typeof(FakeGrid)));
    }

    private static List<Type> CallersOfTheMutators(IEnumerable<Type> types, Type? grid = null)
    {
        var guarded = grid ?? typeof(TerrainGrid);

        return types.Where(type => Outermost(type) != typeof(TerrainEditor) && Outermost(type) != guarded
            && CallsAMutator(type, guarded)).ToList();
    }

    private static bool CallsAMutator(Type type, Type guarded) =>
        type.GetConstructors(Declared)
            .Cast<MethodBase>()
            .Concat(type.GetMethods(Declared))
            .Any(method => CalledBy(method).Any(called => IsAMutator(called, guarded)));

    private static IEnumerable<MethodBase> CalledBy(MethodBase method) =>
        IlReader.Read(method.GetMethodBody()?.GetILAsByteArray() ?? [])
            .Where(instruction => instruction.Code.OperandType == OperandType.InlineMethod)
            .Select(instruction => method.Module.ResolveMethod(
                instruction.Argument,
                method.DeclaringType!.GetGenericArguments(),
                method.IsGenericMethod ? method.GetGenericArguments() : null)!);

    // Every internal method of the grid but the getters and the queries, so that a new change is watched
    // without listing it.
    private static bool IsAMutator(MethodBase called, Type guarded) =>
        called.DeclaringType == guarded
        && called is MethodInfo { IsAssembly: true }
        && !(called.IsSpecialName && called.Name.StartsWith("get_", StringComparison.Ordinal))
        && called.Name is not (nameof(TerrainGrid.Separates) or nameof(TerrainGrid.CellsOf));

    private sealed class Meddler(TerrainGrid grid)
    {
        public void Meddle() => grid.SetRises([]);
    }

    private sealed class FakeGrid
    {
        internal int Level { get; set; }
    }

    private sealed class SetterMeddler(FakeGrid grid)
    {
        public void Meddle() => grid.Level = 1;
    }

    private sealed class GetterReader(FakeGrid grid)
    {
        public int Read() => grid.Level;
    }

    private static List<Type> HoldersOfTheEditor(IEnumerable<Type> types) =>
        types.Where(type => !MayHoldIt(Outermost(type)) && TypesNamedBy(type).Any(NamesTheEditor)).ToList();

    // Lambdas and iterators of a handler are classes of their own, generated inside it.
    private static Type Outermost(Type type) =>
        type.DeclaringType is { } outer && type.IsDefined(typeof(CompilerGeneratedAttribute))
            ? Outermost(outer)
            : type;

    private static bool MayHoldIt(Type type) =>
        typeof(ITerrainEditor).IsAssignableFrom(type)
        || type.GetInterfaces().Any(implemented => implemented.IsGenericType
            && implemented.GetGenericTypeDefinition() == typeof(ICommandHandler<>));

    private static IEnumerable<Type> TypesNamedBy(Type type)
    {
        var parameters = type.GetConstructors(Declared)
            .Cast<MethodBase>()
            .Concat(type.GetMethods(Declared))
            .SelectMany(method => method.GetParameters())
            .Select(parameter => parameter.ParameterType);

        return parameters
            .Concat(type.GetMethods(Declared).Select(method => method.ReturnType))
            .Concat(type.GetFields(Declared).Select(field => field.FieldType))
            .Concat(type.GetProperties(Declared).Select(property => property.PropertyType));
    }

    private static bool NamesTheEditor(Type type) =>
        typeof(ITerrainEditor).IsAssignableFrom(type)
        || (type.HasElementType && NamesTheEditor(type.GetElementType()!))
        || (type.IsGenericType && type.GetGenericArguments().Any(NamesTheEditor));

    private sealed class FakeFields;

    private readonly record struct Dig : ICommand<FakeFields>;

    private sealed class Offender(ITerrainEditor editor)
    {
        public bool Can(in TerrainEdit edit) => editor.CanApply(edit, out _);
    }

    private sealed class LazyOffender
    {
        public Lazy<ITerrainEditor>? Editor { get; init; }
    }

    private sealed class DigHandler(ITerrainEditor editor) : ICommandHandler<Dig>
    {
        public CommandResult Validate(in Dig command, in CommandContext context)
        {
            var isValid = editor.CanApply(default, out var reason);

            return new CommandResult(isValid, reason);
        }

        public long Apply(in Dig command, in CommandContext context) => editor.Apply(default).Length;
    }
}
