using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A fill the works say is stopped by something other than a cut, and for how long in world time.
/// </summary>
public readonly record struct StalledFill(SegmentId Segment, Duration StalledFor);

/// <summary><c>terraforming.release_stalled_earth</c>: the works say which fills are stopped.</summary>
public readonly record struct ReleaseStalledEarthCommand(ImmutableArray<StalledFill> Fills, int StallAlertDays)
    : ICommand<WorkOrders>
{
    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.release_stalled_earth",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.System]);

    public static string? CheckShape(in ReleaseStalledEarthCommand command) => throw new NotImplementedException();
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
    public static void AddTo(CommandCodecs codecs) => throw new NotImplementedException();
}

public sealed class ReleaseStalledEarthHandler(WorkOrders orders, IStorageSites storage)
    : ICommandHandler<ReleaseStalledEarthCommand>
{
    public CommandResult Validate(in ReleaseStalledEarthCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{orders.Count} {storage}");

    public long Apply(in ReleaseStalledEarthCommand command, in CommandContext context) =>
        throw new NotImplementedException();
}
