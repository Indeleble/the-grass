using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.extract_cell</c>: mining lowers a cell and takes what comes out. Never widens the
/// footprint with batters (terraforming, rule 8).</summary>
/// <param name="DepthUnits">How far the surface goes down, in units of elevation.</param>
public readonly record struct ExtractCellCommand(CellIndex Cell, int DepthUnits) : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.extract_cell",
        Version: 1,
        ApplyStage.Terrain,
        [CommandOrigin.System]);

    public static string? CheckShape(in ExtractCellCommand command) =>
        command.DepthUnits > 0 ? null : "it digs no depth";
}

/// <summary>The registration of <c>terraforming.extract_cell</c>.</summary>
public static class ExtractCell
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<ExtractCellCommand, WorkOrders>(
            ExtractCellCommand.Declaration, ExtractCellCommand.CheckShape);
    }
}

/// <summary>Why an extraction is refused; the physical reasons are those of <see cref="WorkOrderRejections"/>.
/// </summary>
public static class ExtractionRejections
{
    // Above those of WorkOrderRejections, which the query also answers with.
    public static ReasonCode UnderWater => new(11);

    public static ReasonCode NoDepth => new(12);

    public static ReasonCode NoRoomForMaterial => new(13);
}
