using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>A node of a road network with the branches that leave it.</summary>
public readonly record struct JunctionNode(long Id, Mm2 Position, JunctionBranch[] Branches);

/// <summary>One junction of a network: a node, or several fused because they are close (ADR-0016 D4).</summary>
public sealed class CompoundJunction
{
    private CompoundJunction()
    {
    }

    public long Id { get; }

    public ReadOnlySpan<long> NodeIds => throw new NotImplementedException();

    public int BranchCount { get; }

    public JunctionPieces? Pieces { get; }

    public JunctionCause? Cause { get; }

    public static long ProvisionalId(int positionInPlan) => throw new NotImplementedException();

    public static CompoundJunction[] Merge(
        ReadOnlySpan<JunctionNode> nodes, JunctionShape shape, JunctionLimits limits) =>
        throw new NotImplementedException();
}
