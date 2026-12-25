using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A segment the works say is stopped by something other than a cut, and for how long in a row, in world
/// time.</summary>
public readonly record struct StalledSegment(SegmentId Segment, Duration StalledFor);

/// <summary><c>terraforming.release_stalled_earth</c>: the works say which fills and walls are stopped. The result
/// value is the number of orders whose earth or stone was freed.</summary>
/// <param name="StallAlertDays">The <c>stall_alert_days</c> of the works.</param>
public readonly record struct ReleaseStalledEarthCommand(ImmutableArray<StalledSegment> Stalled, int StallAlertDays)
    : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.release_stalled_earth",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.System]);

    public static string? CheckShape(in ReleaseStalledEarthCommand command)
    {
        if (command.Stalled.IsDefaultOrEmpty
            || command.Stalled.Any(one => one.Segment.Value <= 0 || one.StalledFor.Milliseconds < 0))
        {
            return "it names no stalled segment";
        }

        if (command.StallAlertDays <= 0)
        {
            return "it gives no days";
        }

        return command.Stalled.Select(one => one.Segment).Distinct().Count() != command.Stalled.Length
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
            writer.WriteCount(command.Stalled.Length);
            foreach (var (segment, stalledFor) in command.Stalled)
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
                throw new InvalidDataException($"A release of {count} segments.");
            }

            var stalled = ImmutableArray.CreateBuilder<StalledSegment>();
            for (var at = 0; at < count; at++)
            {
                var segment = reader.ReadInt64();
                var milliseconds = reader.ReadInt64();
                stalled.Add(segment > 0 && milliseconds >= 0
                    ? new StalledSegment(new SegmentId(segment), new Duration(milliseconds))
                    : throw new InvalidDataException($"Segment {segment} stalled for {milliseconds} ms."));
            }

            return new ReleaseStalledEarthCommand(stalled.ToImmutable(), days);
        }
    }
}

/// <summary>Frees the earth of an order whose every fill left without earth has been stopped for more than the
/// days of the works, and likewise its stone and the stone walls left without material; only once it has no cut
/// left to wait for (terraforming, rule 4).</summary>
public sealed class ReleaseStalledEarthHandler(
    WorkOrders orders, IStorageSites storage, ExcavatedMaterials materials, TerraformingParameters parameters)
    : ICommandHandler<ReleaseStalledEarthCommand>
{
    // A day of world time, a universal constant (partida/tiempo, rule 1).
    private const long MillisecondsPerDay = 86_400_000;

    public CommandResult Validate(in ReleaseStalledEarthCommand command, in CommandContext context)
    {
        var isValid = command.Stalled.All(one =>
            CommittedEarth.IsAwaitingEarth(orders, one.Segment)
            || CommittedEarth.IsAwaitingMaterial(orders, one.Segment));
        return new CommandResult(isValid, isValid ? ReasonCode.None : SegmentRejections.NotPending);
    }

    public long Apply(in ReleaseStalledEarthCommand command, in CommandContext context)
    {
        var limit = command.StallAlertDays * MillisecondsPerDay;
        var stalled = command.Stalled
            .Where(one => one.StalledFor.Milliseconds > limit)
            .Select(one => one.Segment)
            .ToHashSet();
        var released = 0;
        foreach (var order in stalled.Select(OrderOf).Distinct().OrderBy(id => id.Value))
        {
            if (CommittedEarth.HasPendingCut(orders, order))
            {
                continue;
            }

            var freedEarth = TryRelease(
                order, CommittedEarth.AwaitingFills(orders, order), materials.EarthId, stalled);
            var freedStone = TryRelease(order, AwaitingStoneWalls(order), materials.StoneId, stalled);
            if (freedEarth || freedStone)
            {
                released++;
            }
        }

        return released;
    }

    // Frees what is kept of the resource if every segment still waiting for it is stalled.
    private bool TryRelease(
        WorkOrderId order, IEnumerable<SegmentId> awaiting, int resourceId, HashSet<SegmentId> stalled)
    {
        if (!awaiting.All(stalled.Contains)
            || !CommittedEarth.Of(orders, order).Any(kept => kept.Variant.ResourceId == resourceId))
        {
            return false;
        }

        CommittedEarth.Release(orders, order, storage, resourceId);
        return true;
    }

    // A wall of another material never takes stone, so it does not hold it.
    private IEnumerable<SegmentId> AwaitingStoneWalls(WorkOrderId order)
    {
        var ofStone = orders.SharingEarthWith(order)
            .SelectMany(member => CommittedEarth.WallNeeds(orders, parameters, member))
            .Where(need => need.ResourceId == ExcavatedMaterials.Stone)
            .Select(need => need.Segment)
            .ToHashSet();
        return CommittedEarth.AwaitingWalls(orders, order).Where(ofStone.Contains);
    }

    private WorkOrderId OrderOf(SegmentId id)
    {
        orders.Segments.TryGet(id, out var segment);
        return segment.Order;
    }
}
