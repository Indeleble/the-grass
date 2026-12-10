using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Commands;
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
