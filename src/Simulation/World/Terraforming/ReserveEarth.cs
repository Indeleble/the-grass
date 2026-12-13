using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.reserve_earth</c>: the works ask for the earth of the fills whose turn it is. The result
/// value is the number of segments that got theirs.</summary>
public readonly record struct ReserveEarthCommand(ImmutableArray<SegmentId> Segments) : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.reserve_earth",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.System]);

    public static string? CheckShape(in ReserveEarthCommand command)
    {
        if (command.Segments.IsDefaultOrEmpty || command.Segments.Any(segment => segment.Value <= 0))
        {
            return "it names no segment";
        }

        return command.Segments.Distinct().Count() != command.Segments.Length ? "it names a segment twice" : null;
    }
}

/// <summary>The registration of <c>terraforming.reserve_earth</c>.</summary>
public static class ReserveEarth
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<ReserveEarthCommand, WorkOrders>(
            ReserveEarthCommand.Declaration, ReserveEarthCommand.CheckShape);
    }
}

/// <summary>The codec of <c>terraforming.reserve_earth</c> (ADR-0003 D11).</summary>
public static class ReserveEarthCodec
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<ReserveEarthCommand>
    {
        public void Write(in ReserveEarthCommand command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Segments.Length);
            foreach (var segment in command.Segments)
            {
                writer.Write(segment.Value);
            }
        }

        public ReserveEarthCommand Read(ICanonicalReader reader, int version)
        {
            var count = reader.ReadInt32();
            if (count <= 0)
            {
                throw new InvalidDataException($"A reservation of {count} segments.");
            }

            var segments = ImmutableArray.CreateBuilder<SegmentId>();
            for (var at = 0; at < count; at++)
            {
                var segment = reader.ReadInt64();
                segments.Add(segment > 0
                    ? new SegmentId(segment)
                    : throw new InvalidDataException($"Segment {segment} does not exist."));
            }

            return new ReserveEarthCommand(segments.ToImmutable());
        }
    }
}

/// <summary>Serves the fills by ascending id, each the whole of its earth or none (terraforming, rule 4).</summary>
public sealed class ReserveEarthHandler(
    ITerrainReader terrain, WorkOrders orders, EarthReservations reservations, IStorageSites storage)
    : ICommandHandler<ReserveEarthCommand>
{
    public CommandResult Validate(in ReserveEarthCommand command, in CommandContext context)
    {
        var isValid = command.Segments.All(IsAwaitingEarth);
        return new CommandResult(isValid, isValid ? ReasonCode.None : SegmentRejections.NotPending);
    }

    public long Apply(in ReserveEarthCommand command, in CommandContext context)
    {
        var served = 0;
        foreach (var segment in command.Segments.Order())
        {
            var fill = ApplySegmentHandler.LeftToGo(terrain, orders.Segments.CellsOf(segment), isCut: false);
            orders.Segments.TryGet(segment, out var found);
            var committed = CommittedEarth.Of(orders, found.Order);
            if (reservations.Reserve(fill, storage, CommittedEarth.GroupOf(found.Order), committed) is { } reservation)
            {
                orders.Segments.Reserve(segment, reservation);
                orders.TryMove(segment, SegmentState.Pending);
                CommittedEarth.Take(orders.Segments, reservation);
                CommittedEarth.ReleaseIfUnwanted(orders, found.Order, storage);
                served++;
            }
            else
            {
                // Refused for a closing batter, which never waits (rule 12).
                orders.TryMove(segment, SegmentState.WaitingForEarth);
            }
        }

        return served;
    }

    private bool IsAwaitingEarth(SegmentId id) =>
        CommittedEarth.IsAwaitingEarth(orders, id)
        && orders.Segments.TryGet(id, out var segment)
        && orders.TryGetState(segment.Order, out var state)
        && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;
}
