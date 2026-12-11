using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Resources;

/// <summary>Adding and taking away parts of what is set aside of a lot.</summary>
internal static class HoldArithmetic
{
    public static Hold Plus(this Hold hold, Hold part) => hold.Changed(part, 1);

    public static Hold Minus(this Hold hold, Hold part) => hold.Changed(part, -1);

    /// <summary>
    /// What goes with <paramref name="quantity"/> of a load that has <paramref name="held"/> set aside: what is
    /// reserved first, from free before from commitments, then what is committed, by ascending group.
    /// </summary>
    public static Hold ShareFor(this Hold held, long quantity)
    {
        var reserved = Math.Min(quantity, held.Reserved);
        var part = Hold.None(held.Variant).WithReserved(reserved);

        var fromCommitted = Math.Max(0, reserved - held.ReservedFromFree);
        foreach (var amount in held.FromCommitted)
        {
            var taken = Math.Min(fromCommitted, amount.Quantity);
            part = part.WithFromCommitted(amount.Group, taken);
            fromCommitted -= taken;
        }

        var left = quantity - reserved;
        foreach (var amount in held.Committed)
        {
            var taken = Math.Min(left, amount.Quantity);
            part = part.WithCommitted(amount.Group, taken);
            left -= taken;
        }

        return part;
    }

    private static Hold Changed(this Hold hold, Hold part, int sign)
    {
        var changed = hold.WithReserved(sign * part.Reserved);
        foreach (var amount in part.Committed)
        {
            changed = changed.WithCommitted(amount.Group, sign * amount.Quantity);
        }

        foreach (var amount in part.FromCommitted)
        {
            changed = changed.WithFromCommitted(amount.Group, sign * amount.Quantity);
        }

        return changed;
    }
}

/// <summary>Why a transfer is rejected, besides not being that much there or not fitting.</summary>
public static class TransferRejections
{
    public static ReasonCode WrongKindOfSite => new(13);
}

internal sealed class PickUpHandler(ResourceSites sites) : ICommandHandler<PickUpResourceCommand>
{
    public CommandResult Validate(in PickUpResourceCommand command, in CommandContext context)
    {
        if (!sites.Exists(command.From))
        {
            return Rejected(ResourceFlowRejections.NoSuchSite);
        }

        if (sites.KindOf(command.From) == SiteKind.Transit)
        {
            return Rejected(TransferRejections.WrongKindOfSite);
        }

        return IsThere(command)
            ? new CommandResult(true, ReasonCode.None)
            : Rejected(ReservationRejections.NotThatMuch);
    }

    public long Apply(in PickUpResourceCommand command, in CommandContext context)
    {
        var part = PartOf(command);
        sites.Unset(command.From, part);
        sites.TryWithdraw(command.From, command.Variant, command.Quantity, out var lot);

        var load = sites.Create(SiteKind.Transit);
        sites.Deposit(load, lot!);
        if (command.KeepsHold)
        {
            sites.Reset(load, part);
        }

        return load.Value;
    }

    private static CommandResult Rejected(ReasonCode reason) => new(false, reason);

    private bool IsThere(in PickUpResourceCommand command) => command.Source switch
    {
        TransferSource.Free => sites.FreeAt(command.From, command.Variant) >= command.Quantity,
        TransferSource.Reserved =>
            sites.CanUnreserve(command.From, command.Variant, command.Quantity, command.Group),
        _ => sites.CommittedAt(command.From, command.Variant, command.Group) >= command.Quantity,
    };

    private Hold PartOf(in PickUpResourceCommand command) => command.Source switch
    {
        TransferSource.Reserved =>
            sites.ReservationPart(command.From, command.Variant, command.Quantity, command.Group),
        TransferSource.Committed => Hold.None(command.Variant).WithCommitted(command.Group, command.Quantity),
        _ => Hold.None(command.Variant),
    };
}

internal sealed class DeliverHandler(ResourceSites sites) : ICommandHandler<DeliverResourceCommand>
{
    public CommandResult Validate(in DeliverResourceCommand command, in CommandContext context)
    {
        var reason = CheckLoad(command);
        reason = reason == ReasonCode.None ? CheckDestination(command) : reason;
        return new CommandResult(reason == ReasonCode.None, reason);
    }

    public long Apply(in DeliverResourceCommand command, in CommandContext context)
    {
        var part = sites.HoldAt(command.From, command.Variant).ShareFor(command.Quantity);
        sites.Unset(command.From, part);
        sites.TryWithdraw(command.From, command.Variant, command.Quantity, out var lot);

        var to = command.To;
        if (to.Kind == TransferDestinationKind.Pile)
        {
            return sites.DropOnPile(to.Cell, lot!).Value;
        }

        var site = to.Kind == TransferDestinationKind.NewWork ? sites.Create(SiteKind.Work) : to.Site;
        sites.Deposit(site, lot!);
        if (sites.IsStorage(site))
        {
            sites.Reset(site, part);
        }

        return site.Value;
    }

    private ReasonCode CheckLoad(in DeliverResourceCommand command)
    {
        if (!sites.Exists(command.From))
        {
            return ResourceFlowRejections.NoSuchSite;
        }

        if (sites.KindOf(command.From) != SiteKind.Transit)
        {
            return TransferRejections.WrongKindOfSite;
        }

        return sites.AmountAt(command.From, command.Variant) < command.Quantity
            ? ReservationRejections.NotThatMuch
            : ReasonCode.None;
    }

    private ReasonCode CheckDestination(in DeliverResourceCommand command)
    {
        var to = command.To;
        var site = to.Kind == TransferDestinationKind.Pile ? sites.PileAt(to.Cell) : null;
        if (to.Kind == TransferDestinationKind.Site)
        {
            if (!sites.Exists(to.Site))
            {
                return ResourceFlowRejections.NoSuchSite;
            }

            if (sites.KindOf(to.Site) is not (SiteKind.Storage or SiteKind.Work))
            {
                return TransferRejections.WrongKindOfSite;
            }

            site = to.Site;
        }

        return site is { } there && sites.AmountAt(there, command.Variant) > long.MaxValue - command.Quantity
            ? ResourceFlowRejections.DoesNotFit
            : ReasonCode.None;
    }
}

internal sealed class RemoveStorageHandler(ResourceSites sites) : ICommandHandler<RemoveStorageCommand>
{
    public CommandResult Validate(in RemoveStorageCommand command, in CommandContext context)
    {
        var reason = ReasonAgainst(command);
        return new CommandResult(reason == ReasonCode.None, reason);
    }

    public long Apply(in RemoveStorageCommand command, in CommandContext context)
    {
        var cells = InIndexOrder(command.Cells);
        foreach (var lot in sites.LotsOf(command.Storage).ToArray())
        {
            // Nothing loose is reserved (rule 7), so what was set aside is free before it is dropped.
            sites.Unset(command.Storage, sites.HoldAt(command.Storage, lot.Variant));
            DropOver(command.Storage, lot, cells);
        }

        sites.Retire(command.Storage);
        return 0;
    }

    private void DropOver(SiteId storage, Lot lot, CellIndex[] cells)
    {
        var shares = SharesOf(lot.Quantity, cells.Length);
        for (var i = 0; i < cells.Length; i++)
        {
            if (shares[i] > 0)
            {
                sites.TryWithdraw(storage, lot.Variant, shares[i], out var share);
                sites.DropOnPile(cells[i], share!);
            }
        }
    }

    private ReasonCode ReasonAgainst(in RemoveStorageCommand command)
    {
        if (!sites.Exists(command.Storage))
        {
            return ResourceFlowRejections.NoSuchSite;
        }

        if (!sites.IsStorage(command.Storage))
        {
            return TransferRejections.WrongKindOfSite;
        }

        return EveryShareFits(command.Storage, InIndexOrder(command.Cells))
            ? ReasonCode.None
            : ResourceFlowRejections.DoesNotFit;
    }

    private bool EveryShareFits(SiteId storage, CellIndex[] cells) =>
        sites.LotsOf(storage).All(lot => SharesOf(lot.Quantity, cells.Length)
            .Select((share, i) => sites.PileAt(cells[i]) is not { } pile
                || sites.AmountAt(pile, lot.Variant) <= long.MaxValue - share)
            .All(fits => fits));

    private static CellIndex[] InIndexOrder(ImmutableArray<CellIndex> cells) =>
        [.. cells.OrderBy(cell => cell.Value)];

    // An equal split: the specification fixes no other (confirmed with the story).
    private static long[] SharesOf(long quantity, int cells)
    {
        var weights = new long[cells];
        Array.Fill(weights, 1);
        var shares = new long[cells];
        Apportion.Split(quantity, weights, shares);
        return shares;
    }
}

internal sealed class EnterTransitHandler(ResourceState state, ResourceOwnership ownership)
    : ICommandHandler<EnterTransitResourceCommand>
{
    public CommandResult Validate(in EnterTransitResourceCommand command, in CommandContext context)
    {
        var reason = ResourceCommands.AuthoriseEntry(
            ownership, command.Flow, command.Variant.ResourceId, context.Key);
        if (reason == ReasonCode.None
            && state.LotOf(command.Variant, command.Quantity, command.Sums) is null)
        {
            reason = ResourceFlowRejections.MalformedLot;
        }

        return new CommandResult(reason == ReasonCode.None, reason);
    }

    public long Apply(in EnterTransitResourceCommand command, in CommandContext context)
    {
        var load = state.Sites.Create(SiteKind.Transit);
        state.Sites.Deposit(load, state.LotOf(command.Variant, command.Quantity, command.Sums)!);
        state.Sites.Audit?.Entered(command.Variant, command.Quantity);
        if (command.Group.Value != 0)
        {
            state.Sites.Reset(load, Hold.None(command.Variant).WithCommitted(command.Group, command.Quantity));
        }

        return load.Value;
    }
}
