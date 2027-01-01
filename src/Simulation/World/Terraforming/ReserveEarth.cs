using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.reserve_earth</c>: the works ask for the material of the fills and the walls whose turn
/// it is, their earth, stone or wood. The result value is the number of segments that got theirs.</summary>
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

/// <summary>Serves the fills and walls by ascending id, each the whole of its material or none (terraforming,
/// rules 4 and 9).</summary>
public sealed class ReserveEarthHandler(
    ITerrainReader terrain, WorkOrders orders, EarthReservations reservations, IStorageSites storage)
    : ICommandHandler<ReserveEarthCommand>
{
    public CommandResult Validate(in ReserveEarthCommand command, in CommandContext context)
    {
        var isValid = command.Segments.All(IsAwaiting);
        return new CommandResult(isValid, isValid ? ReasonCode.None : SegmentRejections.NotPending);
    }

    public long Apply(in ReserveEarthCommand command, in CommandContext context)
    {
        var served = 0;
        foreach (var segment in command.Segments.Order())
        {
            orders.Segments.TryGet(segment, out var found);
            if (ReservationFor(found) is { } reservation)
            {
                orders.Segments.Reserve(segment, reservation);
                orders.TryMove(segment, SegmentState.Pending);
                CommittedEarth.Take(orders.Segments, reservation);
                CommittedEarth.ReleaseIfUnwanted(
                    orders, reservations.Parameters, found.Order, storage, reservations.Materials);
                served++;
            }
            else
            {
                // A closing batter never waits: it is served when the cuts of its closing are done (rule 12).
                if (!found.IsClosing)
                {
                    orders.TryMove(
                        segment,
                        found.Task == SegmentTask.Wall
                            ? SegmentState.WaitingForMaterial
                            : SegmentState.WaitingForEarth);
                }
            }
        }

        return served;
    }

    private EarthReservation? ReservationFor(in Segment segment)
    {
        var group = CommittedEarth.GroupOf(orders, segment.Order);
        var committed = CommittedEarth.Of(orders, segment.Order);
        if (segment.Task == SegmentTask.Fill)
        {
            var fill = ApplySegmentHandler.LeftToGo(terrain, orders.Segments.CellsOf(segment.Id), isCut: false);
            return reservations.Reserve(fill, storage, group, committed);
        }

        var id = segment.Id;
        var need = CommittedEarth.WallNeeds(orders, reservations.Parameters, segment.Order)
            .First(one => one.Segment == id);
        return reservations.ReserveWall(need, storage, group, committed);
    }

    private bool IsAwaiting(SegmentId id) =>
        (CommittedEarth.IsAwaitingEarth(orders, id) || IsAwaitingWall(id))
        && orders.Segments.TryGet(id, out var segment)
        && orders.TryGetState(segment.Order, out var state)
        && (state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started
            || (state == WorkOrderState.Closing && segment.IsClosing));

    // A wall segment without a wall asks for nothing.
    private bool IsAwaitingWall(SegmentId id) =>
        CommittedEarth.IsAwaitingMaterial(orders, id)
        && orders.Segments.TryGet(id, out var segment)
        && CommittedEarth.WallNeeds(orders, reservations.Parameters, segment.Order).Any(need => need.Segment == id);
}
