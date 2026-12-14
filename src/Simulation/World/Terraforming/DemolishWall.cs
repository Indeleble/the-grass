using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.demolish_wall</c>: an order that takes down a finished wall, whole or some of its
/// sections that follow one another (terraforming, rule 9).</summary>
/// <param name="Cells">The cells of the sections to take down, in any order; none for all of them.</param>
public readonly record struct DemolishWallCommand(WallId Wall, ImmutableArray<CellIndex> Cells = default)
    : ICommand<WorkOrders>
{
    // A whole wall can leave them out: the queue rejects an unset array.
    public ImmutableArray<CellIndex> Cells { get; init; } = Cells.IsDefault ? [] : Cells;

    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.demolish_wall",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in DemolishWallCommand command)
    {
        if (command.Wall.Value <= 0)
        {
            return "it has no wall";
        }

        return command.Cells.Distinct().Count() == command.Cells.Length ? null : "a cell is repeated";
    }
}

/// <summary>The registration of <c>terraforming.demolish_wall</c>, apart from the command because a command is
/// only data (ADR-0003 D1).</summary>
public static class DemolishWall
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<DemolishWallCommand, WorkOrders>(
            DemolishWallCommand.Declaration, DemolishWallCommand.CheckShape);
    }
}

/// <summary>Why a <see cref="DemolishWallCommand"/> is rejected, besides the <see cref="WorkOrderRejections"/>
/// of any order; numbered apart from them.</summary>
public static class DemolishWallRejections
{
    public static ReasonCode NoSuchWall => new(101);

    public static ReasonCode WallOrderUnfinished => new(102);

    /// <summary>A cell asked for has no section standing.</summary>
    public static ReasonCode NoSuchSection => new(103);

    public static ReasonCode SectionsNotContiguous => new(104);
}
