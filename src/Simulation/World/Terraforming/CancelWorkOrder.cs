using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.cancel</c>: gives up a work order; what is finished stays (terraforming, rule 12).
/// </summary>
public readonly record struct CancelWorkOrderCommand(WorkOrderId Order) : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.cancel",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in CancelWorkOrderCommand command) =>
        command.Order.Value > 0 ? null : "it names no work order";
}

/// <summary>The registration of <c>terraforming.cancel</c>.</summary>
public static class CancelWorkOrder
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<CancelWorkOrderCommand, WorkOrders>(
            CancelWorkOrderCommand.Declaration, CancelWorkOrderCommand.CheckShape);
    }
}

/// <summary>Why a <see cref="CancelWorkOrderCommand"/> is rejected.</summary>
public static class CancelWorkOrderRejections
{
    /// <summary>There is no such order, it is over, or it is blocked.</summary>
    public static ReasonCode NotCancellable => new(1);
}
