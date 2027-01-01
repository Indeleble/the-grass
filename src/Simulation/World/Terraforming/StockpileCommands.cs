using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.place_stockpile</c>; the result value is the id of the stockpile.</summary>
public readonly record struct PlaceStockpileCommand(ImmutableArray<CellIndex> Cells) : ICommand<Stockpiles>
{
    public static CommandDeclaration Declaration { get; } =
        StockpileCommands.Declare("terraforming.place_stockpile", StockpileCommands.ByThePlayer);
}

/// <summary><c>terraforming.prepare_stockpile</c>: its preparation work is done.</summary>
public readonly record struct PrepareStockpileCommand(StockpileId Stockpile) : ICommand<Stockpiles>
{
    public static CommandDeclaration Declaration { get; } =
        StockpileCommands.Declare("terraforming.prepare_stockpile", StockpileCommands.ByTheSystems);
}

/// <summary><c>terraforming.stockpile_receive</c>: a free amount of a site arrives at a stockpile.</summary>
public readonly record struct StockpileReceiveCommand(
    SiteId From, StockpileId To, LotVariant Variant, long Quantity) : ICommand<Stockpiles>
{
    public static CommandDeclaration Declaration { get; } =
        StockpileCommands.Declare("terraforming.stockpile_receive", StockpileCommands.ByTheSystems);
}

/// <summary><c>terraforming.empty_stockpile</c>: its free content is hauled to the others.</summary>
public readonly record struct EmptyStockpileCommand(StockpileId Stockpile) : ICommand<Stockpiles>
{
    public static CommandDeclaration Declaration { get; } =
        StockpileCommands.Declare("terraforming.empty_stockpile", StockpileCommands.ByThePlayer);
}

/// <summary><c>terraforming.retire_stockpile</c>: an empty one disappears.</summary>
public readonly record struct RetireStockpileCommand(StockpileId Stockpile) : ICommand<Stockpiles>
{
    public static CommandDeclaration Declaration { get; } =
        StockpileCommands.Declare("terraforming.retire_stockpile", StockpileCommands.ByThePlayer);
}

/// <summary>Why a command of stockpiles is rejected.</summary>
public static class StockpileRejections
{
    public static ReasonCode NotOnMap => new(1);

    public static ReasonCode BuildingInFootprint => new(2);

    public static ReasonCode StorageInFootprint => new(3);

    public static ReasonCode FootbridgeOverhead => new(4);

    public static ReasonCode WorkOrderFootprint => new(5);

    public static ReasonCode StockpileInFootprint => new(6);

    public static ReasonCode NoSuchStockpile => new(7);

    public static ReasonCode AlreadyPrepared => new(8);

    public static ReasonCode NotPrepared => new(9);

    public static ReasonCode UnderWater => new(10);

    public static ReasonCode NotThatMuch => new(11);

    public static ReasonCode Full => new(12);

    public static ReasonCode NotEmpty => new(13);

    public static ReasonCode NoSuchSite => new(14);

    public static ReasonCode DitchInFootprint => new(15);
}

public static class StockpileCommands
{
    internal static CommandOrigin[] ByThePlayer => [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod];

    internal static CommandOrigin[] ByTheSystems => [CommandOrigin.System];

    public static void Register(CommandTypeRegistry types, LotVariantCodec variants)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(variants);
        types.Register<PlaceStockpileCommand, Stockpiles>(
            PlaceStockpileCommand.Declaration,
            (in PlaceStockpileCommand command) => CheckCells(command.Cells));
        types.Register<PrepareStockpileCommand, Stockpiles>(
            PrepareStockpileCommand.Declaration, static (in PrepareStockpileCommand _) => null);
        types.Register<StockpileReceiveCommand, Stockpiles>(
            StockpileReceiveCommand.Declaration,
            (in StockpileReceiveCommand command) =>
                ReservationCommands.CheckAmount(command.Variant, command.Quantity, default)
                ?? ReservationCommands.CheckVariant(variants, command.Variant));
        types.Register<EmptyStockpileCommand, Stockpiles>(
            EmptyStockpileCommand.Declaration, static (in EmptyStockpileCommand _) => null);
        types.Register<RetireStockpileCommand, Stockpiles>(
            RetireStockpileCommand.Declaration, static (in RetireStockpileCommand _) => null);
    }

    internal static CommandDeclaration Declare(string textId, CommandOrigin[] origins) =>
        new(textId, Version: 1, ApplyStage.General, [.. origins]);

    private static string? CheckCells(ImmutableArray<CellIndex> cells)
    {
        if (cells.IsDefaultOrEmpty)
        {
            return "it has no cells";
        }

        return cells.Distinct().Count() == cells.Length ? null : "a cell is repeated";
    }
}

/// <summary>Applies every command of stockpiles, which keeps their cells closed while they hold something.
/// </summary>
public sealed class StockpileHandler(
    Stockpiles stockpiles,
    StockpilePlacement placement,
    IStorageSites storage,
    ITerrainEditor editor,
    IStockpileWater water,
    IStockpileHaulage haulage)
    : ICommandHandler<PlaceStockpileCommand>,
        ICommandHandler<PrepareStockpileCommand>,
        ICommandHandler<StockpileReceiveCommand>,
        ICommandHandler<EmptyStockpileCommand>,
        ICommandHandler<RetireStockpileCommand>
{
    public CommandResult Validate(in PlaceStockpileCommand command, in CommandContext context) =>
        Result(placement.WhyNot(command.Cells));

    public long Apply(in PlaceStockpileCommand command, in CommandContext context)
    {
        var id = stockpiles.Add(command.Cells, storage.Create());
        stockpiles.EvaluateWater(id, water);
        return id.Value;
    }

    public CommandResult Validate(in PrepareStockpileCommand command, in CommandContext context)
    {
        if (!stockpiles.TryGet(command.Stockpile, out var stockpile))
        {
            return Result(StockpileRejections.NoSuchStockpile);
        }

        if (stockpile.IsPrepared)
        {
            return Result(StockpileRejections.AlreadyPrepared);
        }

        return Result(stockpile.IsWet ? StockpileRejections.UnderWater : ReasonCode.None);
    }

    public long Apply(in PrepareStockpileCommand command, in CommandContext context)
    {
        stockpiles.MarkPrepared(command.Stockpile);
        return 0;
    }

    public CommandResult Validate(in StockpileReceiveCommand command, in CommandContext context)
    {
        if (!stockpiles.TryGet(command.To, out var target))
        {
            return Result(StockpileRejections.NoSuchStockpile);
        }

        var reason = WhyItTakesNothing(target);
        return Result(reason != ReasonCode.None ? reason : WhyNotFrom(command, target));
    }

    public long Apply(in StockpileReceiveCommand command, in CommandContext context)
    {
        stockpiles.TryGet(command.To, out var target);
        var source = stockpiles.OfSite(command.From);
        storage.Move(command.From, target.Site, command.Variant, command.Quantity);
        KeepOccupancy(editor, stockpiles.OccupancyOf(command.To));
        if (source is { } emptied)
        {
            KeepOccupancy(editor, stockpiles.OccupancyOf(emptied));
            RetireIfSpent(emptied);
        }

        return command.Quantity;
    }

    public CommandResult Validate(in EmptyStockpileCommand command, in CommandContext context)
    {
        if (!stockpiles.TryGet(command.Stockpile, out var stockpile))
        {
            return Result(StockpileRejections.NoSuchStockpile);
        }

        return Result(stockpile.IsWet ? StockpileRejections.UnderWater : ReasonCode.None);
    }

    // What fits in none of the others stays. The result is the amount sent out.
    public long Apply(in EmptyStockpileCommand command, in CommandContext context)
    {
        stockpiles.TryGet(command.Stockpile, out var source);
        var rooms = placement.ReceiversFor(source.Id)
            .Select(id => (Id: id, Free: stockpiles.Capacity.CubicCentimetres - stockpiles.ContentOf(id)))
            .ToArray();
        var sent = 0L;
        foreach (var variant in stockpiles.LotsOf(source.Id).Select(lot => lot.Variant).ToArray())
        {
            var left = storage.FreeAt(source.Site, variant);
            for (var at = 0; at < rooms.Length && left > 0; at++)
            {
                var quantity = Math.Min(left, rooms[at].Free);
                if (quantity > 0)
                {
                    haulage.Haul(new StockpileHaul(source.Site, rooms[at].Id, variant, quantity));
                    rooms[at].Free -= quantity;
                    left -= quantity;
                    sent += quantity;
                }
            }
        }

        return sent;
    }

    public CommandResult Validate(in RetireStockpileCommand command, in CommandContext context)
    {
        if (!stockpiles.TryGet(command.Stockpile, out var stockpile))
        {
            return Result(StockpileRejections.NoSuchStockpile);
        }

        // Nothing can be set aside of what is not there, so empty means without reservations too.
        return Result(stockpiles.ContentOf(stockpile.Id) == 0 ? ReasonCode.None : StockpileRejections.NotEmpty);
    }

    public long Apply(in RetireStockpileCommand command, in CommandContext context)
    {
        stockpiles.TryGet(command.Stockpile, out var stockpile);
        Retire(stockpile);
        return 0;
    }

    private void Retire(in Stockpile stockpile)
    {
        storage.Retire(stockpile.Site);
        stockpiles.Remove(stockpile.Id);
    }

    // An automatic one goes once empty, and so without reservations; the player's stays (CA-29d).
    private void RetireIfSpent(StockpileId id)
    {
        if (stockpiles.TryGet(id, out var stockpile) && stockpile.IsAutomatic && stockpiles.ContentOf(id) == 0)
        {
            Retire(stockpile);
        }
    }

    internal static void KeepOccupancy(ITerrainEditor editor, in TerrainEdit occupancy)
    {
        if (editor.CanApply(occupancy, out _))
        {
            editor.Apply(occupancy);
        }
    }

    private static CommandResult Result(ReasonCode reason) => new(reason == ReasonCode.None, reason);

    private ReasonCode WhyItTakesNothing(in Stockpile target)
    {
        if (!target.IsPrepared)
        {
            return StockpileRejections.NotPrepared;
        }

        if (target.IsWet)
        {
            return StockpileRejections.UnderWater;
        }

        return placement.IsUnderAWorkOrder(target.Cells)
            ? StockpileRejections.WorkOrderFootprint
            : ReasonCode.None;
    }

    private ReasonCode WhyNotFrom(in StockpileReceiveCommand command, in Stockpile target)
    {
        if (!storage.Exists(command.From))
        {
            return StockpileRejections.NoSuchSite;
        }

        if (stockpiles.OfSite(command.From) is { } source && stockpiles.TryGet(source, out var other) && other.IsWet)
        {
            return StockpileRejections.UnderWater;
        }

        if (command.From == target.Site || storage.FreeAt(command.From, command.Variant) < command.Quantity)
        {
            return StockpileRejections.NotThatMuch;
        }

        var room = stockpiles.Capacity.CubicCentimetres - stockpiles.ContentOf(target.Id);
        return command.Quantity > room ? StockpileRejections.Full : ReasonCode.None;
    }
}
