using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the finished cuts of an order keep in the stockpiles for its fills (terraforming, rule 4). Each
/// cut segment records its own part; the amounts stay with resources.</summary>
public static class CommittedEarth
{
    public static CommitGroupId GroupOf(WorkOrderId order) => new(order.Value);

    /// <summary>What the order keeps, by ascending cut.</summary>
    public static IReadOnlyList<EarthSource> Of(WorkOrders orders, WorkOrderId order)
    {
        ArgumentNullException.ThrowIfNull(orders);
        var held = new List<EarthSource>();
        foreach (var segment in orders.Segments.Of(order))
        {
            held.AddRange(orders.Segments.CommittedOf(segment));
        }

        return held;
    }

    /// <summary>What the fills without earth still ask for and no cut keeps yet, in cubic centimetres.</summary>
    internal static long Wanted(ITerrainReader terrain, WorkOrders orders, WorkOrderId order)
    {
        var units = 0L;
        foreach (var fill in AwaitingFills(orders, order))
        {
            units += ApplySegmentHandler.LeftToGo(terrain, orders.Segments.CellsOf(fill), isCut: false)
                .Sum(cell => (long)cell.Units);
        }

        var kept = Of(orders, order).Sum(source => source.Quantity);
        return Math.Max(0, (units * Outcrops.CubicCentimetresPerUnit) - kept);
    }

    /// <summary>Takes out of the records of the cuts what a fill has just reserved of them.</summary>
    internal static void Take(Segments segments, in EarthReservation reservation)
    {
        foreach (var taken in reservation.Sources.Where(source => source.Cut != default))
        {
            var records = segments.CommittedOf(taken.Cut).ToBuilder();
            var at = 0;
            while (records[at].Site != taken.Site || records[at].Variant != taken.Variant)
            {
                at++;
            }

            var left = records[at].Quantity - taken.Quantity;
            if (left == 0)
            {
                records.RemoveAt(at);
            }
            else
            {
                records[at] = records[at] with { Quantity = left };
            }

            segments.Keep(taken.Cut, records.ToImmutable());
        }
    }

    /// <summary>Frees everything once no fill of the order is left without its reservation.</summary>
    internal static void ReleaseIfUnwanted(WorkOrders orders, WorkOrderId order, IStorageSites storage)
    {
        if (!AwaitingFills(orders, order).Any())
        {
            Release(orders, order, storage);
        }
    }

    internal static void Release(WorkOrders orders, WorkOrderId order, IStorageSites storage)
    {
        foreach (var segment in orders.Segments.Of(order))
        {
            foreach (var kept in orders.Segments.CommittedOf(segment))
            {
                storage.ReleaseCommitment(kept.Site, kept.Variant, GroupOf(order), kept.Quantity);
            }

            orders.Segments.Keep(segment, []);
        }
    }

    internal static bool IsAwaitingEarth(WorkOrders orders, SegmentId id) =>
        orders.Segments.TryGet(id, out var segment)
        && segment is { Task: SegmentTask.Fill, State: SegmentState.Pending or SegmentState.WaitingForEarth }
        && orders.Segments.ReservationOf(id) is null;

    internal static IEnumerable<SegmentId> AwaitingFills(WorkOrders orders, WorkOrderId order) =>
        orders.Segments.Of(order).ToArray().Where(id => IsAwaitingEarth(orders, id));

    internal static bool HasPendingCut(WorkOrders orders, WorkOrderId order) =>
        orders.Segments.Of(order).ToArray().Any(id =>
            orders.Segments.TryGet(id, out var segment)
            && segment.Task == SegmentTask.Cut
            && segment.State is not (SegmentState.Finished or SegmentState.Cancelled));
}

/// <summary>A fill the works say is stopped by something other than a cut, and for how long in a row, in world
/// time.</summary>
public readonly record struct StalledFill(SegmentId Segment, Duration StalledFor);

/// <summary><c>terraforming.release_stalled_earth</c>: the works say which fills are stopped. The result value is
/// the number of orders whose earth was freed.</summary>
/// <param name="StallAlertDays">The <c>stall_alert_days</c> of the works.</param>
public readonly record struct ReleaseStalledEarthCommand(ImmutableArray<StalledFill> Fills, int StallAlertDays)
    : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.release_stalled_earth",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.System]);

    public static string? CheckShape(in ReleaseStalledEarthCommand command)
    {
        if (command.Fills.IsDefaultOrEmpty
            || command.Fills.Any(fill => fill.Segment.Value <= 0 || fill.StalledFor.Milliseconds < 0))
        {
            return "it names no stalled fill";
        }

        if (command.StallAlertDays <= 0)
        {
            return "it gives no days";
        }

        return command.Fills.Select(fill => fill.Segment).Distinct().Count() != command.Fills.Length
            ? "it names a segment twice"
            : null;
    }
}

/// <summary>The registration of <c>terraforming.release_stalled_earth</c>.</summary>
public static class ReleaseStalledEarth
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<ReleaseStalledEarthCommand, WorkOrders>(
            ReleaseStalledEarthCommand.Declaration, ReleaseStalledEarthCommand.CheckShape);
    }
}

/// <summary>The codec of <c>terraforming.release_stalled_earth</c> (ADR-0003 D11).</summary>
public static class ReleaseStalledEarthCodec
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<ReleaseStalledEarthCommand>
    {
        public void Write(in ReleaseStalledEarthCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.StallAlertDays);
            writer.WriteCount(command.Fills.Length);
            foreach (var (segment, stalledFor) in command.Fills)
            {
                writer.Write(segment.Value);
                writer.Write(stalledFor.Milliseconds);
            }
        }

        public ReleaseStalledEarthCommand Read(ICanonicalReader reader, int version)
        {
            var days = reader.ReadInt32();
            var count = reader.ReadInt32();
            if (count <= 0)
            {
                throw new InvalidDataException($"A release of {count} fills.");
            }

            var fills = ImmutableArray.CreateBuilder<StalledFill>();
            for (var at = 0; at < count; at++)
            {
                var segment = reader.ReadInt64();
                var milliseconds = reader.ReadInt64();
                fills.Add(segment > 0 && milliseconds >= 0
                    ? new StalledFill(new SegmentId(segment), new Duration(milliseconds))
                    : throw new InvalidDataException($"Segment {segment} stalled for {milliseconds} ms."));
            }

            return new ReleaseStalledEarthCommand(fills.ToImmutable(), days);
        }
    }
}

/// <summary>Frees the earth of an order whose every fill left without earth has been stopped for more than the
/// days of the works, and has no cut left to wait for (terraforming, rule 4).</summary>
public sealed class ReleaseStalledEarthHandler(WorkOrders orders, IStorageSites storage)
    : ICommandHandler<ReleaseStalledEarthCommand>
{
    // A day of world time, a universal constant (partida/tiempo, rule 1).
    private const long MillisecondsPerDay = 86_400_000;

    public CommandResult Validate(in ReleaseStalledEarthCommand command, in CommandContext context)
    {
        var isValid = command.Fills.All(fill => CommittedEarth.IsAwaitingEarth(orders, fill.Segment));
        return new CommandResult(isValid, isValid ? ReasonCode.None : SegmentRejections.NotPending);
    }

    public long Apply(in ReleaseStalledEarthCommand command, in CommandContext context)
    {
        var limit = command.StallAlertDays * MillisecondsPerDay;
        var stalled = command.Fills
            .Where(fill => fill.StalledFor.Milliseconds > limit)
            .Select(fill => fill.Segment)
            .ToHashSet();
        var released = 0;
        foreach (var order in stalled.Select(OrderOf).Distinct().OrderBy(id => id.Value))
        {
            if (!CommittedEarth.HasPendingCut(orders, order)
                && CommittedEarth.AwaitingFills(orders, order).All(stalled.Contains)
                && CommittedEarth.Of(orders, order).Count > 0)
            {
                CommittedEarth.Release(orders, order, storage);
                released++;
            }
        }

        return released;
    }

    private WorkOrderId OrderOf(SegmentId id)
    {
        orders.Segments.TryGet(id, out var segment);
        return segment.Order;
    }
}
