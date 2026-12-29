using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary><c>ditches.build</c>: a traced ditch and the faces the player saw it take (ADR-0020 D2). The result
/// value is the id of the new ditch.</summary>
/// <param name="Stroke">The canonical form of what was drawn.</param>
/// <param name="TypeId">The load integer of its type in the table of ditch types.</param>
/// <param name="Slope">Fall of the bed per metre of ditch.</param>
/// <param name="Pins">Fixed beds; none are taken until they come after the MVP.</param>
/// <param name="Faces">The faces from the start of the stroke. Their lengths do not travel.</param>
public readonly record struct BuildDitchCommand(
    Stroke Stroke, int TypeId, Ratio Slope, ImmutableArray<PinnedBed> Pins, ImmutableArray<FaceIndex> Faces)
    : ICommand<Ditches>
{
    public static CommandDeclaration Declaration { get; } = new(
        "ditches.build",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in BuildDitchCommand command) =>
        command.Stroke is null ? "it has no stroke"
        : command.TypeId < 0 ? "its type is out of range"
        : null;
}

/// <summary>The registration of <c>ditches.build</c>.</summary>
public static class BuildDitches
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<BuildDitchCommand, Ditches>(BuildDitchCommand.Declaration, BuildDitchCommand.CheckShape);
    }
}
