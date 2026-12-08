using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>Why a junction cannot be built: a stable reason code and its two whole parameters.</summary>
public readonly record struct JunctionCause(string Reason, long First, long Second);

/// <summary>The limits of a junction, taken from data/ and converted by the caller.</summary>
public readonly record struct JunctionLimits(JunctionAngleLimits Angles, int MaxBranches, int MinNodeSpacingMm)
{
    public const string AngleReason = "junction_angle";

    public const string BranchesReason = "junction_branches";

    public const string NodeSpacingReason = "node_spacing";

    public const string OverlapReason = "overlap";

    public JunctionCause? CheckAngles(Mm2 node, ReadOnlySpan<JunctionBranch> branches) =>
        throw new NotImplementedException();

    public JunctionCause? CheckBranchCount(int count) => throw new NotImplementedException();

    public JunctionCause? CheckNodeSpacing(ReadOnlySpan<JunctionNode> nodes) =>
        throw new NotImplementedException();
}
