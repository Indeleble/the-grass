using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary><c>ditches.build</c>: a traced ditch and the faces the player saw it take (ADR-0020 D2). The result
/// value is the id of the new ditch.</summary>
/// <param name="Points">Of the canonical stroke of what was drawn. A fixed height is refused, like a fixed bed.</param>
/// <param name="Primitives">Of the same stroke, one between each two points.</param>
/// <param name="TypeId">The load integer of its type in the table of ditch types.</param>
/// <param name="Profile">The width and depth the player chose, and which of its ends are mouths.</param>
/// <param name="Slope">Fall of the bed per metre of ditch.</param>
/// <param name="Pins">Fixed beds; only one on the first face, the intake, until the rest come after the MVP.</param>
/// <param name="Faces">The faces from the start of the stroke. Their lengths do not travel.</param>
public readonly record struct BuildDitchCommand(
    ImmutableArray<StrokePoint> Points,
    ImmutableArray<Primitive> Primitives,
    int TypeId,
    DitchProfile Profile,
    Ratio Slope,
    ImmutableArray<PinnedBed> Pins,
    ImmutableArray<FaceIndex> Faces) : ICommand<Ditches>
{
    public static CommandDeclaration Declaration { get; } = new(
        "ditches.build",
        Version: 2,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in BuildDitchCommand command) => BuildDitches.FlawOf(command);
}

/// <summary>The registration of <c>ditches.build</c> and the passage between a stroke and its command, apart
/// from the command because a command is only data (ADR-0003 D1).</summary>
public static class BuildDitches
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<BuildDitchCommand, Ditches>(BuildDitchCommand.Declaration, BuildDitchCommand.CheckShape);
    }

    public static BuildDitchCommand CommandOf(
        Stroke stroke, int typeId, DitchProfile profile, Ratio slope, ImmutableArray<PinnedBed> pins,
        ImmutableArray<FaceIndex> faces)
    {
        ArgumentNullException.ThrowIfNull(stroke);

        return new([.. stroke.Points], [.. stroke.Primitives], typeId, profile, slope, pins, faces);
    }

    /// <summary>The stroke a well-formed command carries.</summary>
    public static Stroke StrokeOf(in BuildDitchCommand command) =>
        new(command.Points.AsSpan(), command.Primitives.AsSpan());

    internal static string? FlawOf(in BuildDitchCommand command)
    {
        if (command.TypeId < 0)
        {
            return "its type is out of range";
        }

        try
        {
            _ = StrokeOf(command);
        }
        catch (ArgumentException error)
        {
            return error.Message;
        }

        return null;
    }
}
