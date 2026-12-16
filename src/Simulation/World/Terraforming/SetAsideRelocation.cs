using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Resources;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A stockpile with room for what another one gives up.</summary>
internal readonly record struct Room(StockpileId Id, SiteId Site, long Free);

/// <summary>What the segments have reserved or keep committed in a stockpile that is being emptied: it goes to the
/// stockpiles that receive the content, for the same consumer and group, and the segments name it there
/// (terraforming, rule 5). It is done here and not through <see cref="IReservationCarrier"/> because only the
/// segments know whose each part is.</summary>
internal sealed class SetAsideRelocation(
    WorkOrders orders, SiteId source, List<Room> rooms)
{
    /// <summary>Moves it all and takes what it uses out of the rooms, which the caller knows to be enough.</summary>
    public void Run(IStorageSites storage)
    {
        foreach (var id in orders.Segments.All())
        {
            orders.Segments.TryGet(id, out var segment);
            var group = CommittedEarth.GroupOf(orders, segment.Order);
            MoveCommitted(storage, id, group);
            if (MayStillUseItsReservation(segment))
            {
                MoveReservation(storage, id, group);
            }
        }
    }

    // The earth of a finished fill is laid already; a finished wall gives its material back when it is taken down.
    private static bool MayStillUseItsReservation(in Segment segment) => segment.State switch
    {
        SegmentState.Cancelled => false,
        SegmentState.Finished => segment.Task == SegmentTask.Wall,
        _ => true,
    };

    private void MoveCommitted(IStorageSites storage, SegmentId id, CommitGroupId group)
    {
        var records = orders.Segments.CommittedOf(id);
        if (!records.Any(kept => kept.Site == source))
        {
            return;
        }

        var after = records.RemoveAll(kept => kept.Site == source).ToBuilder();
        foreach (var kept in records.Where(kept => kept.Site == source))
        {
            storage.ReleaseCommitment(source, kept.Variant, group, kept.Quantity);
            foreach (var moved in Carry(storage, kept))
            {
                storage.Commit(moved.Site, moved.Variant, group, moved.Quantity);
                Record(after, moved);
            }
        }

        orders.Segments.Keep(id, after.ToImmutable());
    }

    // One record per lot and site: whoever takes from a cut looks for the first that matches.
    private static void Record(ImmutableArray<EarthSource>.Builder records, EarthSource moved)
    {
        for (var at = 0; at < records.Count; at++)
        {
            if (records[at].Site == moved.Site && records[at].Variant == moved.Variant)
            {
                records[at] = records[at] with { Quantity = records[at].Quantity + moved.Quantity };
                return;
            }
        }

        records.Add(moved);
    }

    private void MoveReservation(IStorageSites storage, SegmentId id, CommitGroupId group)
    {
        if (orders.Segments.ReservationOf(id) is not { } reservation
            || !reservation.Sources.Any(one => one.Site == source))
        {
            return;
        }

        var sources = reservation.Sources
            .SelectMany(one => one.Site == source ? MoveReserved(storage, one, group) : [one])
            .ToImmutableArray();
        orders.Segments.Reserve(id, reservation with { Sources = sources });
    }

    private List<EarthSource> MoveReserved(IStorageSites storage, EarthSource reserved, CommitGroupId group)
    {
        var isOfACut = reserved.Cut != default;
        if (isOfACut)
        {
            // Giving it back makes it committed again, and only what is free moves.
            storage.Unreserve(source, reserved.Variant, reserved.Quantity, group);
            storage.ReleaseCommitment(source, reserved.Variant, group, reserved.Quantity);
        }
        else
        {
            storage.Unreserve(source, reserved.Variant, reserved.Quantity);
        }

        var shares = Carry(storage, reserved);
        foreach (var moved in shares)
        {
            if (isOfACut)
            {
                storage.Commit(moved.Site, moved.Variant, group, moved.Quantity);
                storage.Reserve(moved.Site, moved.Variant, moved.Quantity, group);
            }
            else
            {
                storage.Reserve(moved.Site, moved.Variant, moved.Quantity);
            }
        }

        return shares;
    }

    // Moves a free amount to the nearest rooms and says how much went to each.
    private List<EarthSource> Carry(IStorageSites storage, EarthSource amount)
    {
        var shares = new List<EarthSource>();
        var left = amount.Quantity;
        for (var at = 0; at < rooms.Count && left > 0; at++)
        {
            var share = Math.Min(left, rooms[at].Free);
            if (share == 0)
            {
                continue;
            }

            storage.Move(source, rooms[at].Site, amount.Variant, share);
            shares.Add(amount with { Site = rooms[at].Site, Quantity = share });
            rooms[at] = rooms[at] with { Free = rooms[at].Free - share };
            left -= share;
        }

        return shares;
    }
}
