using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.confirm</c>: a drawn area with the level asked for in each of its cells.</summary>
/// <remarks>Player, mod and validation mode send the same command (terraforming, rule 16).</remarks>
public readonly record struct ConfirmWorkOrderCommand(
    ImmutableArray<TargetCell> Area, ImmutableArray<WallLine> Walls = default) : ICommand<WorkOrders>
{
    // An order without walls can leave them out: the queue rejects an unset array.
    public ImmutableArray<WallLine> Walls { get; init; } = Walls.IsDefault ? [] : Walls;

    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.confirm",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in ConfirmWorkOrderCommand command)
    {
        if (command.Area.IsEmpty)
        {
            return "it has no cells";
        }

        var seen = new HashSet<CellIndex>(command.Area.Length);
        foreach (var (cell, _) in command.Area)
        {
            if (!seen.Add(cell))
            {
                return $"cell {cell.Value} is repeated";
            }
        }

        return null;
    }
}

/// <summary>The registration of <c>terraforming.confirm</c>, apart from the command because a command is only
/// data (ADR-0003 D1).</summary>
public static class ConfirmWorkOrder
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<ConfirmWorkOrderCommand, WorkOrders>(
            ConfirmWorkOrderCommand.Declaration, ConfirmWorkOrderCommand.CheckShape);
    }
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

    public static ReasonCode UnknownWallMaterial => new(7);
}
