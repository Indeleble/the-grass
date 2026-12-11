using System;
using System.Collections.Generic;
using System.Threading;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The roll purposes of the generator (ADR-0009 D6): one per phase and use.</summary>
public sealed class MapGenRollPurposes
{
    public const string AxisId = "mapgen.axis";
    public const string ChannelId = "mapgen.channel";

    public MapGenRollPurposes(RollPurposeRegistry registry) =>
        throw new NotImplementedException(registry.ToString());

    public static IReadOnlyList<string> TextIds { get; } = [AxisId, ChannelId];
}

/// <summary>The global pieces fixed before any relief (ADR-0009 D1, phase 1).</summary>
internal sealed class MapSkeleton
{
    public ValleyAxis Axis => throw new NotImplementedException();

    public RiverChannel Channel => throw new NotImplementedException();

    public double ChannelElevationAt(int index) => throw new NotImplementedException();
}

internal sealed class SkeletonStep(MapGenRollPurposes purposes, double bankFlatWidthM) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.Skeleton;

    public void Run(MapDraft draft, CancellationToken cancellation) =>
        throw new NotImplementedException($"{purposes} {bankFlatWidthM}");
}
