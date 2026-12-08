using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The junction of one node, as pieces in canonical form (ADR-0016 D4).</summary>
public static class JunctionBuilder
{
    /// <summary>Reason code of a pair of branches closer than the minimum angle.</summary>
    public const string AngleReason = "";

    public static JunctionPieces? Build(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape) =>
        throw new NotImplementedException();

    public static (long First, long Second)? FindNarrowAngle(
        Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionAngleLimits limits) =>
        throw new NotImplementedException();
}
