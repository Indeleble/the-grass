using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.reserve_earth</c>: the works ask for the earth of the fills whose turn it is.</summary>
public readonly record struct ReserveEarthCommand(ImmutableArray<SegmentId> Segments) : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.reserve_earth",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.System]);

    public static string? CheckShape(in ReserveEarthCommand command) => throw new NotImplementedException();
}

public static class ReserveEarth
{
    public static void Register(CommandTypeRegistry types) => throw new NotImplementedException();
}

public static class ReserveEarthCodec
{
    public static void AddTo(CommandCodecs codecs) => throw new NotImplementedException();
}

public sealed class ReserveEarthHandler(
    ITerrainReader terrain, WorkOrders orders, EarthReservations reservations, IStorageSites storage)
    : ICommandHandler<ReserveEarthCommand>
{
    public CommandResult Validate(in ReserveEarthCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{terrain}{orders}{reservations}{storage}");

    public long Apply(in ReserveEarthCommand command, in CommandContext context) =>
        throw new NotImplementedException();
}
