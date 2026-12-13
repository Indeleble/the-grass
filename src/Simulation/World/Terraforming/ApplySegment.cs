using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.apply_segment</c>: a segment whose work is done changes the ground.</summary>
/// <remarks>The material is that of a fill; a cut ignores it.</remarks>
/// <param name="Substrate">Load-time number of the substrate laid by a fill.</param>
public readonly record struct ApplySegmentCommand(SegmentId Segment, byte Substrate, bool HasSoil)
    : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.apply_segment",
        Version: 1,
        ApplyStage.Terrain,
        [CommandOrigin.System]);

    public static string? CheckShape(in ApplySegmentCommand command) =>
        command.Segment.Value > 0 ? null : "it names no segment";
}

/// <summary>The registration of <c>terraforming.apply_segment</c>, apart from the command because a command is
/// only data (ADR-0003 D1).</summary>
public static class ApplySegment
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<ApplySegmentCommand, WorkOrders>(
            ApplySegmentCommand.Declaration, ApplySegmentCommand.CheckShape);
    }
}

/// <summary>Why an <see cref="ApplySegmentCommand"/> is rejected; the terrain has its own reasons too.</summary>
public static class SegmentRejections
{
    // Above those of TerrainEditReasons, which this command also answers with.
    public static ReasonCode NotPending => new(10);
}
