using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary><c>ditches.build</c>: the traced ditches of a plan, all built or none (rule 27 of the trace tools;
/// ADR-0020 D2). The result value is the id of the first new ditch; the others follow it in the order of the traces.
/// </summary>
/// <param name="Traces">At least one, in drawing order: each is checked with the faces of the earlier ones taken.
/// </param>
public readonly record struct BuildDitchCommand(ImmutableArray<DitchTraceOrder> Traces) : ICommand<Ditches>
{
    public static CommandDeclaration Declaration { get; } = new(
        "ditches.build",
        Version: 3,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in BuildDitchCommand command) => BuildDitches.FlawOf(command);
}

/// <summary>One traced ditch of the order and the faces the player saw it take.</summary>
/// <param name="Points">Of the canonical stroke of what was drawn. A fixed height is refused.</param>
/// <param name="Primitives">Of the same stroke, one between each two points.</param>
/// <param name="TypeId">The load integer of its type in the table of ditch types.</param>
/// <param name="Profile">The width and depth the player chose, and which of its ends are mouths.</param>
/// <param name="Slope">Fall of the bed per metre of ditch.</param>
/// <param name="Pins">Fixed beds; only one on the first face, the intake, until the rest come after the MVP.</param>
/// <param name="Faces">The faces from the start of the stroke. Their lengths do not travel.</param>
public readonly record struct DitchTraceOrder(
    ImmutableArray<StrokePoint> Points,
    ImmutableArray<Primitive> Primitives,
    int TypeId,
    DitchProfile Profile,
    Ratio Slope,
    ImmutableArray<PinnedBed> Pins,
    ImmutableArray<FaceIndex> Faces);

/// <summary>The registration of <c>ditches.build</c> and the passage between a stroke and its command, apart
/// from the command because a command is only data (ADR-0003 D1).</summary>
public static class BuildDitches
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<BuildDitchCommand, Ditches>(BuildDitchCommand.Declaration, BuildDitchCommand.CheckShape);
    }

    public static DitchTraceOrder TraceOf(
        Stroke stroke, int typeId, DitchProfile profile, Ratio slope, ImmutableArray<PinnedBed> pins,
        ImmutableArray<FaceIndex> faces)
    {
        ArgumentNullException.ThrowIfNull(stroke);

        return new([.. stroke.Points], [.. stroke.Primitives], typeId, profile, slope, pins, faces);
    }

    public static BuildDitchCommand CommandOf(params DitchTraceOrder[] traces) => new([.. traces]);

    /// <summary>The stroke a well-formed trace carries.</summary>
    public static Stroke StrokeOf(in DitchTraceOrder trace) =>
        new(trace.Points.AsSpan(), trace.Primitives.AsSpan());

    internal static string? FlawOf(in BuildDitchCommand command)
    {
        if (command.Traces.IsDefaultOrEmpty)
        {
            return "it has no trace";
        }

        for (var i = 0; i < command.Traces.Length; i++)
        {
            if (FlawOf(command.Traces[i]) is { } flaw)
            {
                return $"trace {i}: {flaw}";
            }
        }

        return null;
    }

    private static string? FlawOf(in DitchTraceOrder trace)
    {
        // The registry only sees the arrays of the command itself, not those within a trace.
        if (trace.Points.IsDefault || trace.Primitives.IsDefault || trace.Pins.IsDefault || trace.Faces.IsDefault)
        {
            return "an array of it is unset";
        }

        if (trace.TypeId < 0)
        {
            return "its type is out of range";
        }

        try
        {
            _ = StrokeOf(trace);
        }
        catch (ArgumentException error)
        {
            return error.Message;
        }

        return null;
    }
}
