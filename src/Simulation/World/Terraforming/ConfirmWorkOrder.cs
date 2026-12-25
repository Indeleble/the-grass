using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.confirm</c>: a drawn area with the level asked for in each of its cells, and the
/// retaining walls drawn with it.</summary>
/// <param name="Fingerprint">Of what the player saw (<see cref="WorkOrderFingerprint"/>). Missing when the
/// command does not come from a preview, as that of a mod: only the state is checked then.</param>
/// <remarks>Player, mod and validation mode send the same command (terraforming, rule 16).</remarks>
public readonly record struct ConfirmWorkOrderCommand(
    ImmutableArray<TargetCell> Area,
    ImmutableArray<WallLine> Walls = default,
    ImmutableArray<WorkOrderPart> Batch = default,
    PlanFingerprint Fingerprint = default) : ICommand<WorkOrders>
{
    // An order without walls can leave them out: the queue rejects an unset array.
    public ImmutableArray<WallLine> Walls { get; init; } = Walls.IsDefault ? [] : Walls;

    /// <summary>The orders confirmed together with this one, which is the first of the batch.</summary>
    public ImmutableArray<WorkOrderPart> Batch { get; init; } = Batch.IsDefault ? [] : Batch;

    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.confirm",
        Version: 7,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in ConfirmWorkOrderCommand command)
    {
        var first = ConfirmWorkOrder.CheckPart(command.Area, command.Walls);
        if (first is not null)
        {
            return first;
        }

        foreach (var (area, walls) in command.Batch)
        {
            var part = ConfirmWorkOrder.CheckPart(area, walls);
            if (part is not null)
            {
                return part;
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

    internal static string? CheckPart(ImmutableArray<TargetCell> area, ImmutableArray<WallLine> walls)
    {
        if (area.IsDefaultOrEmpty && walls.IsDefaultOrEmpty)
        {
            return "it has no cells";
        }

        var seen = new HashSet<CellIndex>(area.IsDefault ? 0 : area.Length);
        foreach (var (cell, _) in area.IsDefault ? [] : area)
        {
            if (!seen.Add(cell))
            {
                return $"cell {cell.Value} is repeated";
            }
        }

        return CheckWalls(walls.IsDefault ? [] : walls);
    }

    // A cell holds one wall.
    internal static string? CheckWalls(ImmutableArray<WallLine> walls)
    {
        var seen = new HashSet<CellIndex>();
        foreach (var (cells, facing, _, height, flatCrown, lengthMm) in walls)
        {
            if (cells.IsDefaultOrEmpty)
            {
                return "a wall has no cells";
            }

            if (!Enum.IsDefined(facing))
            {
                return $"{(int)facing} is not a facing of a wall";
            }

            if (height <= 0)
            {
                return "a wall has no height";
            }

            if (height is not null && flatCrown is not null)
            {
                return "a wall asks for both a height and a flat crown";
            }

            // Its cells share out the line in whole millimetres, and none can be left without a face.
            if (lengthMm < cells.Length)
            {
                return "a wall is shorter than a millimetre per cell";
            }

            foreach (var cell in cells)
            {
                if (!seen.Add(cell))
                {
                    return $"cell {cell.Value} is in a wall twice";
                }
            }
        }

        return null;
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

    public static ReasonCode WallWithoutSupport => new(8);

    /// <summary><c>wall_too_high</c>: a wall asks for more than its material holds.</summary>
    public static ReasonCode WallTooHigh => new(9);

    /// <summary><c>cell_already_walled</c>: a cell of a wall already has a finished one.</summary>
    public static ReasonCode CellAlreadyWalled => new(10);

    /// <summary><c>wall_too_low</c>: a wall asks for a height of zero or less.</summary>
    public static ReasonCode WallTooLow => new(11);

    /// <summary>The text id of the glossary for a reason; null for a code that is not one of these.</summary>
    public static string? IdOf(ReasonCode reason) => reason switch
    {
        _ when reason == NotOnMap => "not_on_map",
        _ when reason == BuildingInFootprint => "building_in_footprint",
        _ when reason == HydraulicWork => "hydraulic_work",
        _ when reason == OverlapsWorkOrder => "overlaps_work_order",
        _ when reason == BatterDoesNotLand => "batter_does_not_land",
        _ when reason == SlopeTooSteep => "slope_too_steep",
        _ when reason == UnknownWallMaterial => "unknown_wall_material",
        _ when reason == WallWithoutSupport => "wall_without_support",
        _ when reason == WallTooHigh => "wall_too_high",
        _ when reason == CellAlreadyWalled => "cell_already_walled",
        _ when reason == WallTooLow => "wall_too_low",
        _ => null,
    };
}
