using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>A stretch of road that may hold the closest point: its identifier and its sampled axis.</summary>
public readonly record struct AxisCandidate(long SegmentId, ReadOnlyMemory<Mm2> Polyline);

/// <summary>A point on the axis of a stretch, as seen from the point that was asked about.</summary>
/// <param name="LengthAlongMm">Accumulated length of the axis from its first vertex to the position.</param>
/// <param name="SquaredDistanceMm2">From the asked point to the position, in square millimetres.</param>
public readonly record struct AxisPoint(long SegmentId, Mm2 Position, int LengthAlongMm, long SquaredDistanceMm2);

/// <summary>Queries over sampled axes, shared by the snapping and the pillars (ADR-0016 D10).</summary>
public static class AxisQueries
{
    public static AxisPoint? ClosestPointOnAxis(
        Mm2 point, ReadOnlySpan<AxisCandidate> candidates, int maxDistanceMm) =>
        throw new NotImplementedException();
}
