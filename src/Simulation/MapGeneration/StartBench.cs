using System;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The flat of the start (rule 3): a piece, which neither the noise nor the finishing touches.</summary>
internal sealed record StartBench(MapPoint Centre, double RadiusM)
{
    public bool Covers(MapPoint point) => throw new NotImplementedException();

    /// <summary>F3: the lowest point of the flat is the margin or more over the bed of the channel.</summary>
    public static bool IsDry(int lowestBenchUnits, int channelBedUnits, double marginM) =>
        throw new NotImplementedException();
}
