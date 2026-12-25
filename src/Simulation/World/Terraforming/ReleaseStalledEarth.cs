using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;

namespace TheGrass.Simulation.World.Terraforming;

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
        System.ArgumentNullException.ThrowIfNull(types);
        types.Register<ReleaseStalledEarthCommand, WorkOrders>(
            ReleaseStalledEarthCommand.Declaration, ReleaseStalledEarthCommand.CheckShape);
    }
}

/// <summary>The codec of <c>terraforming.release_stalled_earth</c> (ADR-0003 D11).</summary>
public static class ReleaseStalledEarthCodec
{
    public static void AddTo(CommandCodecs codecs)
    {
        System.ArgumentNullException.ThrowIfNull(codecs);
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
