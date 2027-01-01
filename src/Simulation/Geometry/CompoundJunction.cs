using System;
using System.Collections.Generic;
using System.Linq;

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
    /// <summary>A constant of the geometry: a node of fewer branches is a bend, a change of width or the end of a road. It is
    /// never fused and has no platform.</summary>
    public const int FewestBranchesOfAJunction = 3;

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
    /// spacing. A road that bends between them never makes them one. Two that stay apart both say overlap when their
    /// cuts leave no road between them, unless one is a bend of a road with no other beside it. Ends of roads give
    /// none.
    /// </summary>
    /// <exception cref="ArgumentException">The branches that <see cref="JunctionBuilder"/> rejects.</exception>
    public static CompoundJunction[] Merge(
        ReadOnlySpan<JunctionNode> nodes, JunctionShape shape, JunctionLimits limits)
    {
        var sorted = nodes.ToArray();
        Array.Sort(sorted, static (first, second) => first.Id.CompareTo(second.Id));
        var plans = new List<Plan>();
        foreach (var group in Groups(sorted, shape, limits))
        {
            if (group.Length > 1 || group[0].Branches.Length > 1)
            {
                plans.Add(PlanOf(group, shape));
            }
        }

        var crowded = JoinFarEnds(plans);

        // Every border is shared before any junction is drawn: a strip reads the ones at both its ends.
        var shared = plans.ConvertAll(
            static plan => plan.Draft is { } draft && JunctionBuilder.ShareBorders(draft));
        var junctions = new CompoundJunction[plans.Count];
        for (var i = 0; i < junctions.Length; i++)
        {
            junctions[i] = Of(plans[i], shared[i] && !crowded[i], limits);
        }

        return junctions;
    }

    // A junction before it is drawn, or why it cannot be.
    private readonly record struct Plan(
        JunctionNode[] Nodes, int OuterCount, JunctionDraft? Draft, string? Failure);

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
        && Array.Exists(first.Branches, branch => !GoesOn(branch) && Carries(second, branch.SegmentId));

    private static bool Carries(JunctionNode node, long segmentId) =>
        Array.Exists(node.Branches, branch => branch.SegmentId == segmentId && !GoesOn(branch));

    // One platform is drawn over the straight way between its nodes, not over a road that bends on the way.
    private static bool GoesOn(JunctionBranch branch) => !branch.Continuation.IsEmpty;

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

    private static CompoundJunction Of(Plan plan, bool shared, JunctionLimits limits)
    {
        var pieces = shared ? JunctionBuilder.Assemble(plan.Draft!) : null;
        var reason = pieces is null ? plan.Failure ?? JunctionLimits.OverlapReason : null;
        if (pieces is not null && !CoversEveryNode(pieces, plan.Nodes))
        {
            (pieces, reason) = (null, JunctionLimits.OverlapReason);
        }

        var cause = limits.CheckBranchCount(plan.OuterCount) ?? FirstNarrowAngle(plan.Nodes, limits);
        if (cause is null && reason is not null)
        {
            cause = new JunctionCause(reason, 0, 0);
        }

        return new(Array.ConvertAll(plan.Nodes, node => node.Id), plan.OuterCount, pieces, cause);
    }

    // A road in the rings of two junctions joins them: each learns where the other one cuts it. Returns which
    // junctions have a road with no room for the cuts at both its ends: their platforms would meet on it.
    private static bool[] JoinFarEnds(List<Plan> plans)
    {
        var crowded = new bool[plans.Count];

        // Only looked up, never walked.
        var seen = new Dictionary<long, (RoadEnd End, int Plan)>();
        for (var p = 0; p < plans.Count; p++)
        {
            if (plans[p].Draft is not { } draft)
            {
                continue;
            }

            for (var i = 0; i < draft.Ring.Length; i++)
            {
                var end = EndOf(plans[p], draft, i);
                if (!seen.TryAdd(end.Road.SegmentId, (end, p)))
                {
                    var (far, farPlan) = seen[end.Road.SegmentId];
                    if (!JoinEnds(end, far, draft.ToleranceMm))
                    {
                        (crowded[p], crowded[farPlan]) = (true, true);
                    }
                }
            }
        }

        return crowded;
    }

    // A road as one of the junctions at its ends sees it: where it cuts it, whether it is a mere bend and whether
    // another road runs on top of this one there.
    private readonly record struct RoadEnd(BranchAxis Road, long Cut, bool IsBend, bool IsBeside);

    private static RoadEnd EndOf(Plan plan, JunctionDraft draft, int branch)
    {
        var count = draft.Ring.Length;

        return new(
            draft.Ring[branch],
            draft.Cuts[branch],
            IsBend: plan.Nodes.Length == 1 && plan.OuterCount < FewestBranchesOfAJunction,
            IsBeside: draft.OnTop[branch] || draft.OnTop[(branch + count - 1) % count]);
    }

    // The two ends of one road. False when it has no room for both cuts and that is not allowed.
    private static bool JoinEnds(RoadEnd end, RoadEnd far, int toleranceMm)
    {
        // One that stops before the other junction does not know how long the road is, so it is left alone.
        if (!end.Road.EndsOn(far.Road) || !far.Road.EndsOn(end.Road))
        {
            return true;
        }

        var shortMm = SideBySideRoads.RoundingInTolerances * toleranceMm;
        if (!end.Road.HasRoomFor(end.Cut, far.Cut, shortMm) || !far.Road.HasRoomFor(far.Cut, end.Cut, shortMm))
        {
            return MayComeClose(end, far);
        }

        end.Road.JoinFarEnd(far.Road, far.Cut, shortMm);
        far.Road.JoinFarEnd(end.Road, end.Cut, shortMm);

        return true;
    }

    // A bend may come this close to a crossing (story herramientas-de-trazado 074), but not through a curve nor with
    // another road beside this one, which would run on into the bend. Two crossings may not: those whose cores meet
    // are already fused, but roads on top of each other are cut level, past the core.
    private static bool MayComeClose(RoadEnd end, RoadEnd far) =>
        (end.IsBend || far.IsBend)
        && !end.Road.GoesOn && !far.Road.GoesOn
        && !end.IsBeside && !far.IsBeside;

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

    // A road that bends between two nodes fused by another one goes round land the platform does not cover, so
    // it cannot be left out as an inner road.
    private static bool HasInnerRoadThatGoesOn(JunctionNode[] nodes, HashSet<long> inner) => Array.Exists(
        nodes,
        node => Array.Exists(node.Branches, branch => GoesOn(branch) && inner.Contains(branch.SegmentId)));

    private static Plan PlanOf(JunctionNode[] nodes, JunctionShape shape)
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

        var ring = outerCount >= 2 ? OuterRing(axes, inner) : [];
        if (outerCount < 2 || ring.Length != outerCount || HasInnerRoadThatGoesOn(nodes, inner))
        {
            return new(nodes, outerCount, null, JunctionLimits.OverlapReason);
        }

        var (draft, failure) = JunctionBuilder.Prepare(nodes[0].Id, ring, shape, InnerHalfWidth(axes, inner));

        return new(nodes, outerCount, draft, failure);
    }

    // The outer branches anticlockwise: round each node and, on meeting a road to another node, on round that
    // one from the same road. It starts at the outer branch of the lowest segment.
    private static BranchAxis[] OuterRing(BranchAxis[][] axes, HashSet<long> inner)
    {
        var start = LowestOuter(axes, inner);
        var total = axes.Sum(node => node.Length);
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

    private static (int Node, int Branch) LowestOuter(BranchAxis[][] axes, HashSet<long> inner)
    {
        var lowest = (Node: -1, Branch: -1);
        for (var n = 0; n < axes.Length; n++)
        {
            for (var b = 0; b < axes[n].Length; b++)
            {
                var id = axes[n][b].SegmentId;
                if (!inner.Contains(id) && (lowest.Node < 0 || id < axes[lowest.Node][lowest.Branch].SegmentId))
                {
                    lowest = (n, b);
                }
            }
        }

        return lowest;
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
