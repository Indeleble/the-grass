using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a wall segment is built with.</summary>
/// <param name="Cell">The cell it stands in.</param>
/// <param name="Quantity">In the amount of a lot of the resource.</param>
public readonly record struct WallNeed(SegmentId Segment, CellIndex Cell, string ResourceId, long Quantity);

/// <summary>What the finished cuts of an order keep in the stockpiles for its fills, their earth, and for its stone
/// walls, their stone (terraforming, rule 4). Each cut segment records its own part; the amounts stay with
/// resources.</summary>
public static class CommittedEarth
{
    /// <summary>The order itself, or the road it is of: who the earth and stone are kept for.</summary>
    public static CommitGroupId GroupOf(WorkOrders orders, WorkOrderId order)
    {
        ArgumentNullException.ThrowIfNull(orders);
        var road = orders.RoadGroupOf(order);
        if (road != default)
        {
            return new CommitGroupId(RoadWorkOrders.CommitGroupOf(road));
        }

        var batch = orders.BatchOf(order);
        return new CommitGroupId(batch == default ? order.Value : WorkOrderBatch.CommitGroupOf(batch));
    }

    /// <summary>What the group of the order keeps, by ascending cut.</summary>
    public static IReadOnlyList<EarthSource> Of(WorkOrders orders, WorkOrderId order)
    {
        ArgumentNullException.ThrowIfNull(orders);
        return
        [
            .. SegmentsOfGroup(orders, order)
                .SelectMany(segment => orders.Segments.CommittedOf(segment))
                .OrderBy(source => source.Cut.Value),
        ];
    }

    /// <summary>What the wall segments of the order are built with, wall by wall.</summary>
    internal static IEnumerable<WallNeed> WallNeeds(
        WorkOrders orders, TerraformingParameters parameters, WorkOrderId order)
    {
        var needs = new List<WallNeed>();
        foreach (var id in orders.Walls.Of(order))
        {
            orders.Walls.TryGet(id, out var wall);
            var material = parameters.WallMaterials[wall.Material];
            foreach (var (cell, bottom, crown, segment) in wall.Sections)
            {
                var area = WallMaterial.FaceAreaCm2(
                    StepGeometry.LengthMm(wall.Facing), crown.Units - bottom.Units);
                var quantity = WallMaterial.MaterialFor(material, area).CubicCentimetres;
                needs.Add(new WallNeed(segment, cell, material.ResourceId, quantity));
            }
        }

        return needs;
    }

    /// <summary>The stone the walls without material ask for and no cut keeps yet, in cubic centimetres.</summary>
    internal static long WantedStone(
        WorkOrders orders, TerraformingParameters parameters, WorkOrderId order, ExcavatedMaterials materials)
    {
        var asked = orders.SharingEarthWith(order)
            .SelectMany(member => WallNeeds(orders, parameters, member))
            .Where(need => need.ResourceId == ExcavatedMaterials.Stone && IsAwaitingMaterial(orders, need.Segment))
            .Sum(need => need.Quantity);
        var kept = Of(orders, order)
            .Where(source => source.Variant.ResourceId == materials.StoneId)
            .Sum(source => source.Quantity);
        return Math.Max(0, asked - kept);
    }

    /// <summary>What the fills without earth still ask for and no cut keeps yet, in cubic centimetres.</summary>
    internal static long WantedEarth(
        ITerrainReader terrain, WorkOrders orders, WorkOrderId order, ExcavatedMaterials materials)
    {
        var units = 0L;
        foreach (var fill in AwaitingFills(orders, order))
        {
            units += ApplySegmentHandler.LeftToGo(terrain, orders.Segments.CellsOf(fill), isCut: false)
                .Sum(cell => (long)cell.Units);
        }

        var kept = Of(orders, order)
            .Where(source => source.Variant.ResourceId == materials.EarthId)
            .Sum(source => source.Quantity);
        return Math.Max(0, (units * Outcrops.CubicCentimetresPerUnit) - kept);
    }

    /// <summary>Takes out of the records of the cuts what a fill has just reserved of them.</summary>
    internal static void Take(Segments segments, in EarthReservation reservation)
    {
        // Every cut is worked out before any is written, so a broken invariant leaves the records as they were.
        var rebuilt = new SortedDictionary<long, ImmutableArray<EarthSource>.Builder>();
        foreach (var taken in reservation.Sources.Where(source => source.Cut != default))
        {
            if (!rebuilt.TryGetValue(taken.Cut.Value, out var records))
            {
                records = segments.CommittedOf(taken.Cut).ToBuilder();
                rebuilt[taken.Cut.Value] = records;
            }

            var at = IndexOfRecord(records, taken);
            if (at == records.Count)
            {
                throw new InvalidOperationException(
                    $"Cut {taken.Cut.Value} keeps no earth at site {taken.Site.Value} for the reservation.");
            }

            var left = records[at].Quantity - taken.Quantity;
            if (left < 0)
            {
                throw new InvalidOperationException(
                    $"Cut {taken.Cut.Value} keeps less earth at site {taken.Site.Value} than the reservation takes.");
            }

            if (left == 0)
            {
                records.RemoveAt(at);
            }
            else
            {
                records[at] = records[at] with { Quantity = left };
            }
        }

        foreach (var (cut, records) in rebuilt)
        {
            segments.Keep(new SegmentId(cut), records.ToImmutable());
        }
    }

    // Where the record of the lot of a source is, or the count if the cut keeps none of it.
    private static int IndexOfRecord(ImmutableArray<EarthSource>.Builder records, in EarthSource source)
    {
        var at = 0;
        while (at < records.Count && (records[at].Site != source.Site || records[at].Variant != source.Variant))
        {
            at++;
        }

        return at;
    }

    /// <summary>Undoes a reservation that will not be carried out: what came from a commitment is kept for the
    /// group again and recorded in its cut.</summary>
    internal static void Return(
        Segments segments, in EarthReservation reservation, IStorageSites storage, CommitGroupId group)
    {
        foreach (var source in reservation.Sources)
        {
            if (source.Cut == default)
            {
                storage.Unreserve(source.Site, source.Variant, source.Quantity);
                continue;
            }

            storage.Unreserve(source.Site, source.Variant, source.Quantity, group);
            var records = segments.CommittedOf(source.Cut).ToBuilder();
            var at = 0;
            while (at < records.Count && (records[at].Site != source.Site || records[at].Variant != source.Variant))
            {
                at++;
            }

            if (at == records.Count)
            {
                records.Add(source);
            }
            else
            {
                records[at] = records[at] with { Quantity = records[at].Quantity + source.Quantity };
            }

            segments.Keep(source.Cut, records.ToImmutable());
        }
    }

    /// <summary>Frees the earth once no fill of the order is left without its reservation, and the stone once no
    /// wall is left without its own.</summary>
    internal static void ReleaseIfUnwanted(
        WorkOrders orders, WorkOrderId order, IStorageSites storage, ExcavatedMaterials materials)
    {
        if (!AwaitingFills(orders, order).Any())
        {
            Release(orders, order, storage, materials.EarthId);
        }

        if (!LiveSegmentsOfGroup(orders, order).Any(id => IsAwaitingMaterial(orders, id)))
        {
            Release(orders, order, storage, materials.StoneId);
        }

        // After releasing, which still needs the group of the batch.
        orders.ForgetBatchIfDone(order);
    }

    /// <summary>Frees what the order keeps of one resource.</summary>
    internal static void Release(WorkOrders orders, WorkOrderId order, IStorageSites storage, int resourceId)
    {
        var group = GroupOf(orders, order);
        foreach (var segment in SegmentsOfGroup(orders, order))
        {
            var records = orders.Segments.CommittedOf(segment);
            foreach (var kept in records.Where(kept => kept.Variant.ResourceId == resourceId))
            {
                storage.ReleaseCommitment(kept.Site, kept.Variant, group, kept.Quantity);
            }

            orders.Segments.Keep(segment, records.RemoveAll(kept => kept.Variant.ResourceId == resourceId));
        }
    }

    internal static bool IsAwaitingMaterial(WorkOrders orders, SegmentId id) =>
        orders.Segments.TryGet(id, out var segment)
        && segment is { Task: SegmentTask.Wall, State: SegmentState.Pending or SegmentState.WaitingForMaterial }
        && orders.Segments.ReservationOf(id) is null;

    internal static bool IsAwaitingEarth(WorkOrders orders, SegmentId id) =>
        orders.Segments.TryGet(id, out var segment)
        && segment is { Task: SegmentTask.Fill, State: SegmentState.Pending or SegmentState.WaitingForEarth }
        && orders.Segments.ReservationOf(id) is null;

    internal static IEnumerable<SegmentId> AwaitingFills(WorkOrders orders, WorkOrderId order) =>
        LiveSegmentsOfGroup(orders, order).Where(id => IsAwaitingEarth(orders, id));

    internal static bool HasPendingCut(WorkOrders orders, WorkOrderId order) =>
        LiveSegmentsOfGroup(orders, order).Any(id =>
            orders.Segments.TryGet(id, out var segment)
            && segment.Task == SegmentTask.Cut
            && segment.State is not (SegmentState.Finished or SegmentState.Cancelled));

    private static IEnumerable<SegmentId> SegmentsOfGroup(WorkOrders orders, WorkOrderId order) =>
        orders.SharingEarthWith(order).SelectMany(member => orders.Segments.Of(member).ToArray());

    // Those of an order given up neither ask for anything nor will dig anything; those of its closing do, and the
    // earth of a closing cut is kept for the closing fills (rule 12).
    private static IEnumerable<SegmentId> LiveSegmentsOfGroup(WorkOrders orders, WorkOrderId order) =>
        orders.SharingEarthWith(order)
            .Where(member => orders.TryGetState(member, out var state)
                && state != WorkOrderState.Cancelled)
            .SelectMany(member => orders.Segments.Of(member).ToArray());
}

/// <summary><c>terraforming.release_ended_order</c>: frees what an order that was cancelled outside a handler still
/// keeps in the stockpiles, and forgets its batch if it was the last one (terraforming, rule 4).</summary>
public readonly record struct ReleaseEndedOrderCommand(WorkOrderId Order) : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.release_ended_order",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.System]);

    public static string? CheckShape(in ReleaseEndedOrderCommand command) =>
        command.Order.Value > 0 ? null : "it names no work order";
}

/// <summary>The registration of <c>terraforming.release_ended_order</c>.</summary>
public static class ReleaseEndedOrder
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<ReleaseEndedOrderCommand, WorkOrders>(
            ReleaseEndedOrderCommand.Declaration, ReleaseEndedOrderCommand.CheckShape);
    }
}

/// <summary>The codec of <c>terraforming.release_ended_order</c> (ADR-0003 D11).</summary>
public static class ReleaseEndedOrderCodec
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<ReleaseEndedOrderCommand>
    {
        public void Write(in ReleaseEndedOrderCommand command, ICanonicalWriter writer) =>
            writer.Write(command.Order.Value);

        public ReleaseEndedOrderCommand Read(ICanonicalReader reader, int version)
        {
            var order = reader.ReadInt64();
            return order > 0
                ? new ReleaseEndedOrderCommand(new WorkOrderId(order))
                : throw new InvalidDataException($"A release of work order {order}.");
        }
    }
}

public sealed class ReleaseEndedOrderHandler(
    WorkOrders orders, IStorageSites storage, ExcavatedMaterials materials)
    : ICommandHandler<ReleaseEndedOrderCommand>
{
    public CommandResult Validate(in ReleaseEndedOrderCommand command, in CommandContext context)
    {
        var hasEnded = orders.TryGetState(command.Order, out var state) && state == WorkOrderState.Cancelled;
        return new CommandResult(hasEnded, hasEnded ? ReasonCode.None : CancelWorkOrderRejections.NotCancellable);
    }

    public long Apply(in ReleaseEndedOrderCommand command, in CommandContext context)
    {
        CommittedEarth.ReleaseIfUnwanted(orders, command.Order, storage, materials);
        return 0;
    }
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
public sealed class ReleaseStalledEarthHandler(
    WorkOrders orders, IStorageSites storage, ExcavatedMaterials materials)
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
                && CommittedEarth.Of(orders, order).Any(kept => kept.Variant.ResourceId == materials.EarthId))
            {
                CommittedEarth.Release(orders, order, storage, materials.EarthId);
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
