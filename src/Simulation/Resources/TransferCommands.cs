using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Resources;

/// <summary>What of a lot a load takes: what is free, what a consumer reserved or what a group committed.</summary>
public enum TransferSource : byte
{
    Free = 1,
    Reserved = 2,
    Committed = 3,
}

/// <summary>Where a load is left.</summary>
public enum TransferDestinationKind : byte
{
    Site = 1,
    NewWork = 2,
    Pile = 3,
}

/// <summary>A storage or a work that exists, a work that starts with this delivery, or the pile of a cell.</summary>
public readonly record struct TransferDestination(TransferDestinationKind Kind, SiteId Site, CellIndex Cell)
{
    public static TransferDestination ToSite(SiteId site) => new(TransferDestinationKind.Site, site, default);

    public static TransferDestination ToNewWork() => new(TransferDestinationKind.NewWork, default, default);

    public static TransferDestination ToPile(CellIndex cell) => new(TransferDestinationKind.Pile, default, cell);
}

/// <summary>
/// <c>resources.pick_up</c>: an amount leaves a storage, a pile or a work as a load of its own, in one operation. A
/// load that keeps what was set aside carries the reservation or commitment with it (rule 8); otherwise what was
/// reserved is now on its way to its consumer. The result value is the site of the load.
/// </summary>
public readonly record struct PickUpResourceCommand(
    SiteId From, LotVariant Variant, long Quantity, TransferSource Source, CommitGroupId Group, bool KeepsHold)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.pick_up");

    public static string? CheckShape(in PickUpResourceCommand command)
    {
        var flaw = ReservationCommands.CheckAmount(command.Variant, command.Quantity, command.Group);
        if (flaw is not null)
        {
            return flaw;
        }

        if (!Enum.IsDefined(command.Source))
        {
            return "it says nothing of what it takes";
        }

        return command.Source == TransferSource.Committed && command.Group.Value == 0 ? "it names no group" : null;
    }
}

/// <summary>
/// <c>resources.deliver</c>: an amount of a load is left somewhere, in one operation. What the load keeps set aside
/// stays so in a storage; in a work or loose it is nobody's. The result value is the site it went to.
/// </summary>
public readonly record struct DeliverResourceCommand(
    SiteId From, LotVariant Variant, long Quantity, TransferDestination To) : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.deliver");

    public static string? CheckShape(in DeliverResourceCommand command) =>
        ReservationCommands.CheckAmount(command.Variant, command.Quantity, default)
        ?? (Enum.IsDefined(command.To.Kind) ? null : "it says no destination");
}

/// <summary>
/// <c>resources.enter_transit</c>: a lot enters the game already on its way, to its consumer or to a storage (rule 9),
/// committed to a group or to none. The result value is the site of the load.
/// </summary>
public readonly record struct EnterTransitResourceCommand(
    StockFlowKey Flow, LotVariant Variant, long Quantity, ImmutableArray<Int128> Sums, CommitGroupId Group)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.enter_transit");

    public static string? CheckShape(in EnterTransitResourceCommand command) =>
        ReservationCommands.CheckAmount(command.Variant, command.Quantity, command.Group);
}

/// <summary>
/// <c>resources.remove_storage</c>: a storage ceases to exist and what it kept is left in piles over the cells its
/// owner names, in one operation. What was reserved or committed there stops being so (rule 7).
/// </summary>
public readonly record struct RemoveStorageCommand(SiteId Storage, ImmutableArray<CellIndex> Cells)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.remove_storage");

    public static string? CheckShape(in RemoveStorageCommand command)
    {
        if (command.Cells.IsDefaultOrEmpty)
        {
            return "it names no cell";
        }

        return command.Cells.Distinct().Count() != command.Cells.Length ? "it names a cell twice" : null;
    }
}

/// <summary>The registration of the commands that move amounts between sites.</summary>
public static class TransferCommands
{
    public static void Register(CommandTypeRegistry types, LotVariantCodec variants, StockFlowCodec flows)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(variants);
        ArgumentNullException.ThrowIfNull(flows);
        types.Register<PickUpResourceCommand, ResourceState>(
            PickUpResourceCommand.Declaration,
            (in PickUpResourceCommand command) =>
                PickUpResourceCommand.CheckShape(in command)
                ?? ReservationCommands.CheckVariant(variants, command.Variant));
        types.Register<DeliverResourceCommand, ResourceState>(
            DeliverResourceCommand.Declaration,
            (in DeliverResourceCommand command) =>
                DeliverResourceCommand.CheckShape(in command)
                ?? ReservationCommands.CheckVariant(variants, command.Variant));
        types.Register<EnterTransitResourceCommand, ResourceState>(
            EnterTransitResourceCommand.Declaration,
            (in EnterTransitResourceCommand command) =>
                EnterTransitResourceCommand.CheckShape(in command)
                ?? ReservationCommands.CheckVariant(variants, command.Variant)
                ?? ResourceCommands.CheckFlow(flows, command.Flow));
        types.Register<RemoveStorageCommand, ResourceState>(
            RemoveStorageCommand.Declaration, RemoveStorageCommand.CheckShape);
    }

    /// <summary>The command that brings that lot in as a load.</summary>
    public static EnterTransitResourceCommand TransitEntry(
        StockFlowKey flow, Lot lot, CommitGroupId group = default)
    {
        ArgumentNullException.ThrowIfNull(lot);
        return new EnterTransitResourceCommand(flow, lot.Variant, lot.Quantity, lot.Sums, group);
    }

    public static void Handle(CommandQueue queue, ResourceState state, ResourceOwnership ownership)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(state);
        queue.RegisterHandler(new PickUpHandler(state.Sites));
        queue.RegisterHandler(new DeliverHandler(state.Sites));
        queue.RegisterHandler(new EnterTransitHandler(state, ownership));
        queue.RegisterHandler(new RemoveStorageHandler(state.Sites));
    }
}
