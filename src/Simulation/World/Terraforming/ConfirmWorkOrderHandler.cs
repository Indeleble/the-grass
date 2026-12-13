using System.Linq;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="ConfirmWorkOrderCommand"/>; the result value is the id of the new order.
/// </summary>
public sealed class ConfirmWorkOrderHandler(WorkOrderValidation validation, WorkOrders orders)
    : ICommandHandler<ConfirmWorkOrderCommand>
{
    public CommandResult Validate(in ConfirmWorkOrderCommand command, in CommandContext context)
    {
        var evaluation = validation.Evaluate(command.Area.AsSpan(), command.Walls);
        return new CommandResult(evaluation.IsBuildable, evaluation.Reason);
    }

    // Evaluated again rather than kept from Validate: nothing changes between the two.
    public long Apply(in ConfirmWorkOrderCommand command, in CommandContext context)
    {
        var evaluation = validation.Evaluate(command.Area.AsSpan(), command.Walls);
        return orders.Create([.. evaluation.Segments], [.. evaluation.Footprint], [.. evaluation.Walls]).Value;
    }
}
