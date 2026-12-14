using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="DemolishWallCommand"/>; the result value is the id of the new order.</summary>
public sealed class DemolishWallHandler(WallDemolition demolition, WorkOrders orders)
    : ICommandHandler<DemolishWallCommand>
{
    public CommandResult Validate(in DemolishWallCommand command, in CommandContext context)
    {
        var evaluation = demolition.Evaluate(command.Wall, command.Cells);
        return new CommandResult(evaluation.IsBuildable, evaluation.Reason);
    }

    // Evaluated again rather than kept from Validate: nothing changes between the two.
    public long Apply(in DemolishWallCommand command, in CommandContext context)
    {
        var evaluation = demolition.Evaluate(command.Wall, command.Cells);
        return orders.Create([.. evaluation.Segments], [.. evaluation.Footprint]).Value;
    }
}
