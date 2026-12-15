using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="ExtractCellCommand"/>: lowers the cell exactly what the query said and hands the
/// material over, or does neither. The result value is how far the cell went down.</summary>
public sealed class ExtractCellHandler(CellExtractionQuery query, ITerrainEditor editor, IExtractionDelivery delivery)
    : ICommandHandler<ExtractCellCommand>
{
    public CommandResult Validate(in ExtractCellCommand command, in CommandContext context)
    {
        var answer = query.Ask(command.Cell, command.DepthUnits);
        var reason = answer.Reason;
        if (reason == ReasonCode.None && !delivery.CanDeliver(command.Cell))
        {
            reason = ExtractionRejections.NoRoomForMaterial;
        }

        if (reason == ReasonCode.None)
        {
            editor.CanApply(DigOf(command), out reason);
        }

        return new CommandResult(reason == ReasonCode.None, reason);
    }

    public long Apply(in ExtractCellCommand command, in CommandContext context)
    {
        delivery.Deliver(command.Cell, editor.Apply(DigOf(command)));
        return command.DepthUnits;
    }

    private static TerrainEdit DigOf(in ExtractCellCommand command) =>
        TerrainEdit.Excavation(new[] { new CellThickness(command.Cell, command.DepthUnits) });
}
