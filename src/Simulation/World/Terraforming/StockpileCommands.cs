using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.place_stockpile</c>; the result value is the id of the stockpile.</summary>
public readonly record struct PlaceStockpileCommand(ImmutableArray<CellIndex> Cells) : ICommand<Stockpiles>;

/// <summary><c>terraforming.prepare_stockpile</c>: its preparation work is done.</summary>
public readonly record struct PrepareStockpileCommand(StockpileId Stockpile) : ICommand<Stockpiles>;

/// <summary><c>terraforming.stockpile_receive</c>: a free amount of a site arrives at a stockpile.</summary>
public readonly record struct StockpileReceiveCommand(
    SiteId From, StockpileId To, LotVariant Variant, long Quantity) : ICommand<Stockpiles>;

/// <summary><c>terraforming.empty_stockpile</c>: its free content is hauled to the others.</summary>
public readonly record struct EmptyStockpileCommand(StockpileId Stockpile) : ICommand<Stockpiles>;

/// <summary><c>terraforming.retire_stockpile</c>: an empty one disappears.</summary>
public readonly record struct RetireStockpileCommand(StockpileId Stockpile) : ICommand<Stockpiles>;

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
}

public static class StockpileCommands
{
    public static void Register(CommandTypeRegistry types, LotVariantCodec variants) =>
        throw new NotImplementedException();
}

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
        throw new NotImplementedException($"{stockpiles}{placement}{storage}{editor}{water}{haulage}");

    public long Apply(in PlaceStockpileCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public CommandResult Validate(in PrepareStockpileCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public long Apply(in PrepareStockpileCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public CommandResult Validate(in StockpileReceiveCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public long Apply(in StockpileReceiveCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public CommandResult Validate(in EmptyStockpileCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public long Apply(in EmptyStockpileCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public CommandResult Validate(in RetireStockpileCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public long Apply(in RetireStockpileCommand command, in CommandContext context) =>
        throw new NotImplementedException();
}
