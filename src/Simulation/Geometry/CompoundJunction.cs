using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>A node of a road network with the branches that leave it.</summary>
/// <param name="Branches">A road to another node ends on that node and carries the same segment there.</param>
public readonly record struct JunctionNode(long Id, Mm2 Position, JunctionBranch[] Branches);

/// <summary>
/// One junction of a network: a node, or several fused into one platform because they are close (ADR-0016 D4).
/// The nodes are kept and the junction takes the lowest of their identifiers. Immutable.
/// </summary>
public sealed class CompoundJunction
{
    // A node of fewer branches is a bend, a change of width or the end of a road: it is never fused.
    private const int FewestBranchesOfAJunction = 3;

    // Technical value: far above any identifier an owner will ever hand out.
    private const long FirstProvisionalId = 1L << 62;

    private readonly long[] _nodeIds;

    private CompoundJunction(long[] nodeIds, int branchCount, JunctionPieces? pieces, JunctionCause? cause)
    {
        _nodeIds = nodeIds;
        BranchCount = branchCount;
        Pieces = pieces;
        Cause = cause;
    }

    /// <summary>The lowest identifier of the nodes, which also names the platform.</summary>
    public long Id => _nodeIds[0];

    /// <summary>In ascending order.</summary>
    public ReadOnlySpan<long> NodeIds => _nodeIds;

    /// <summary>The roads that leave the junction, not counting those between its own nodes.</summary>
    public int BranchCount { get; }

    /// <summary>Null when they cannot be drawn; a junction over a limit still has them.</summary>
    public JunctionPieces? Pieces { get; }

    /// <summary>The first limit it breaks, or why it has no pieces. Null when it can be built.</summary>
    public JunctionCause? Cause { get; }

    /// <summary>
    /// The identifier of a node of an unconfirmed plan, by its position in it. It comes after any identifier
    /// of an existing node, as the one the owner will give when applying the plan does.
    /// </summary>
    public static long ProvisionalId(int positionInPlan)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(positionInPlan);

        return FirstProvisionalId + positionInPlan;
    }

    /// <summary>
    /// The junctions of the nodes, by identifier. Two junctions joined by a road are one when closer than the
    /// minimum distance for their widths, than the sum of the radii of their drawn cores or than the node
    /// spacing. Ends of roads give none.
    /// </summary>
    /// <exception cref="ArgumentException">The branches that <see cref="JunctionBuilder"/> rejects.</exception>
    public static CompoundJunction[] Merge(
        ReadOnlySpan<JunctionNode> nodes, JunctionShape shape, JunctionLimits limits)
    {
        var sorted = nodes.ToArray();
        Array.Sort(sorted, static (first, second) => first.Id.CompareTo(second.Id));
        var junctions = new List<CompoundJunction>();
        foreach (var group in Groups(sorted, shape, limits))
        {
            if (group.Length > 1 || group[0].Branches.Length > 1)
            {
                junctions.Add(Of(group, shape, limits));
            }
        }

        return [.. junctions];
    }

    // The nodes of each junction, kept in identifier order.
    private static List<JunctionNode[]> Groups(JunctionNode[] nodes, JunctionShape shape, JunctionLimits limits)
    {
        var radii = Array.ConvertAll(
            nodes,
            node => node.Branches.Length >= FewestBranchesOfAJunction
                ? JunctionBuilder.CoreRadius(node.Position, node.Branches, shape)
                : (long?)null);
        var group = new int[nodes.Length];
        for (var i = 0; i < nodes.Length; i++)
        {
            group[i] = i;
        }

        for (var i = 0; i < nodes.Length; i++)
        {
            for (var j = i + 1; j < nodes.Length; j++)
            {
                if (radii[i] is { } first && radii[j] is { } second
                    && AreClose(nodes[i], nodes[j], FusingDistance(nodes[i], nodes[j], first + second, limits)))
                {
                    Join(group, i, j);
                }
            }
        }

        return Collect(nodes, group);
    }

    private static List<JunctionNode[]> Collect(JunctionNode[] nodes, int[] group)
    {
        var members = new List<JunctionNode>[nodes.Length];
        var groups = new List<List<JunctionNode>>();
        for (var i = 0; i < nodes.Length; i++)
        {
            // The label of a group is its first node, so it is met before the rest of its members.
            if (group[i] == i)
            {
                members[i] = [];
                groups.Add(members[i]);
            }

            members[group[i]].Add(nodes[i]);
        }

        return groups.ConvertAll(static list => list.ToArray());
    }

    // The drawn cores still count: sharp angles reach further than data/ asks, and two platforms must never
    // run into each other.
    private static long FusingDistance(
        JunctionNode first, JunctionNode second, long drawnCoresMm, JunctionLimits limits) => Math.Max(
        Math.Max(drawnCoresMm, limits.MinNodeSpacingMm),
        limits.MinDistance.Between(WidestOf(first), WidestOf(second)));

    private static int WidestOf(JunctionNode node)
    {
        var width = 0;
        foreach (var branch in node.Branches)
        {
            width = Math.Max(width, branch.WidthMm);
        }

        return width;
    }

    private static bool AreClose(JunctionNode first, JunctionNode second, long distanceMm) =>
        Predicates.Dot(first.Position, second.Position, second.Position) < (Int128)distanceMm * distanceMm
        && Array.Exists(first.Branches, branch => Carries(second, branch.SegmentId));

    private static bool Carries(JunctionNode node, long segmentId) =>
        Array.Exists(node.Branches, branch => branch.SegmentId == segmentId);

    // Every member of both groups takes the lower label, which is the index of its first node.
    private static void Join(int[] group, int first, int second)
    {
        var (kept, dropped) = (Math.Min(group[first], group[second]), Math.Max(group[first], group[second]));
        for (var i = 0; i < group.Length; i++)
        {
            if (group[i] == dropped)
            {
                group[i] = kept;
            }
        }
    }

    private static CompoundJunction Of(JunctionNode[] nodes, JunctionShape shape, JunctionLimits limits)
    {
        var axes = Array.ConvertAll(
            nodes,
            node => JunctionBuilder.AnticlockwiseFromLowest(
                node.Position, JunctionBuilder.AxesOf(node.Position, node.Branches)));
        var inner = InnerSegments(nodes);
        var outerCount = -2 * inner.Count;
        foreach (var node in nodes)
        {
            outerCount += node.Branches.Length;
        }

        var pieces = Draw(nodes, axes, inner, outerCount, shape, out var reason);
        var cause = limits.CheckBranchCount(outerCount) ?? FirstNarrowAngle(nodes, limits);
        if (cause is null && reason is not null)
        {
            cause = new JunctionCause(reason, 0, 0);
        }

        return new(Array.ConvertAll(nodes, node => node.Id), outerCount, pieces, cause);
    }

    private static JunctionCause? FirstNarrowAngle(JunctionNode[] nodes, JunctionLimits limits)
    {
        foreach (var node in nodes)
        {
            if (limits.CheckAngles(node.Position, node.Branches) is { } cause)
            {
                return cause;
            }
        }

        return null;
    }

    // The segments that two of the nodes carry. Only looked up, never walked.
    private static HashSet<long> InnerSegments(JunctionNode[] nodes)
    {
        var seen = new HashSet<long>();
        var inner = new HashSet<long>();
        foreach (var node in nodes)
        {
            foreach (var branch in node.Branches)
            {
                if (!seen.Add(branch.SegmentId))
                {
                    inner.Add(branch.SegmentId);
                }
            }
        }

        return inner;
    }

    private static JunctionPieces? Draw(
        JunctionNode[] nodes,
        BranchAxis[][] axes,
        HashSet<long> inner,
        int outerCount,
        JunctionShape shape,
        out string? reason)
    {
        var ring = outerCount >= 2 ? OuterRing(axes, inner) : [];
        reason = JunctionLimits.OverlapReason;
        if (outerCount < 2 || ring.Length != outerCount)
        {
            return null;
        }

        var pieces = JunctionBuilder.FromRing(nodes[0].Id, ring, shape, InnerHalfWidth(axes, inner), out reason);
        if (pieces is null || CoversEveryNode(pieces, nodes))
        {
            return pieces;
        }

        reason = JunctionLimits.OverlapReason;

        return null;
    }

    // The outer branches anticlockwise: round each node and, on meeting a road to another node, on round that
    // one from the same road. It starts at the outer branch of the lowest segment.
    private static BranchAxis[] OuterRing(BranchAxis[][] axes, HashSet<long> inner)
    {
        var start = (Node: -1, Branch: -1);
        var total = 0;
        for (var n = 0; n < axes.Length; n++)
        {
            total += axes[n].Length;
            for (var b = 0; b < axes[n].Length; b++)
            {
                var id = axes[n][b].SegmentId;
                if (!inner.Contains(id) && (start.Node < 0 || id < axes[start.Node][start.Branch].SegmentId))
                {
                    start = (n, b);
                }
            }
        }

        var ring = new List<BranchAxis>();
        var at = start;
        for (var step = 0; step < total; step++)
        {
            var axis = axes[at.Node][at.Branch];
            if (!inner.Contains(axis.SegmentId))
            {
                ring.Add(axis);
            }
            else
            {
                at = FarEnd(axes, at.Node, axis.SegmentId);
            }

            at.Branch = (at.Branch + 1) % axes[at.Node].Length;
            if (at == start)
            {
                break;
            }
        }

        return [.. ring];
    }

    private static (int Node, int Branch) FarEnd(BranchAxis[][] axes, int from, long segmentId)
    {
        for (var n = 0; n < axes.Length; n++)
        {
            var branch = n == from ? -1 : Array.FindIndex(axes[n], axis => axis.SegmentId == segmentId);
            if (branch >= 0)
            {
                return (n, branch);
            }
        }

        throw new ArgumentException("A segment between two nodes ends on both.", nameof(axes));
    }

    private static int InnerHalfWidth(BranchAxis[][] axes, HashSet<long> inner)
    {
        var width = 0;
        foreach (var node in axes)
        {
            foreach (var axis in node)
            {
                if (inner.Contains(axis.SegmentId))
                {
                    width = Math.Max(width, axis.WidthMm);
                }
            }
        }

        return width / 2;
    }

    private static bool CoversEveryNode(JunctionPieces pieces, JunctionNode[] nodes)
    {
        if (nodes.Length == 1)
        {
            return true;
        }

        foreach (var node in nodes)
        {
            if (!JunctionOverlap.Contains(pieces.Vertices, pieces.Outline, node.Position))
            {
                return false;
            }
        }

        return true;
    }
}
