using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="ConfirmWorkOrderCommand"/>; the result value is the id of the new order.
/// </summary>
public sealed class ConfirmWorkOrderHandler(WorkOrderValidation validation, WorkOrders orders)
    : ICommandHandler<ConfirmWorkOrderCommand>
{
    public CommandResult Validate(in ConfirmWorkOrderCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{validation}{orders}");

    public long Apply(in ConfirmWorkOrderCommand command, in CommandContext context) =>
        throw new NotImplementedException();
}
