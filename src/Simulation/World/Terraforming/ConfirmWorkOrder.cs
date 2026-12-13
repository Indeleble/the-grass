using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.confirm</c>: a drawn area with the level asked for in each of its cells.</summary>
/// <remarks>Player, mod and validation mode send the same command (terraforming, rule 16).</remarks>
public readonly record struct ConfirmWorkOrderCommand(ImmutableArray<TargetCell> Area) : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration => throw new NotImplementedException();

    public static string? CheckShape(in ConfirmWorkOrderCommand command) => throw new NotImplementedException();

    public static void Register(CommandTypeRegistry types) => throw new NotImplementedException();
}

/// <summary>Why a <see cref="ConfirmWorkOrderCommand"/> is rejected.</summary>
public static class WorkOrderRejections
{
    public static ReasonCode NotOnMap => new(1);

    public static ReasonCode BuildingInFootprint => new(2);

    public static ReasonCode HydraulicWork => new(3);

    public static ReasonCode OverlapsWorkOrder => new(4);

    public static ReasonCode BatterDoesNotLand => new(5);

    public static ReasonCode SlopeTooSteep => new(6);
}
