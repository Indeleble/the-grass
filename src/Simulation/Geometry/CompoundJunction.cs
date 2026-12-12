using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>A node of a road network with the branches that leave it.</summary>
/// <param name="Branches">A road to another node ends on that node and carries the same segment there.</param>
public readonly record struct JunctionNode(long Id, Mm2 Position, JunctionBranch[] Branches);

/// <summary>
/// Straight roads out of different nodes of a fused junction that run the same way on top of each other. They
/// make one wider carriageway, split down the middle of what they share so that each segment keeps its strip.
/// </summary>
internal static class SideBySideRoads
{
    // Technical value: what rounding both ends of two parallel roads to the grid may open between them, in
    // geometric tolerances.
    internal const int RoundingInTolerances = 3;

    /// <summary>
    /// Whether the next road anticlockwise lies on the left of this one, touching or covering part of it, with
    /// each of the two sticking out on its own side.
    /// </summary>
    public static bool AreOnTop(BranchAxis axis, BranchAxis next, int toleranceMm)
    {
        if (axis.Node == next.Node || !axis.IsStraight || !next.IsStraight)
        {
            return false;
        }

        var (x, z) = WayOf(axis);
        var (nextX, nextZ) = WayOf(next);
        var apart = Int128.Abs(((Int128)x * nextZ) - ((Int128)z * nextX));
        var parallel = ((Int128)x * nextX) + ((Int128)z * nextZ) > 0
            && apart <= (Int128)RoundingInTolerances * toleranceMm * Math.Max(axis.HeadingLength, next.HeadingLength);
        var twiceOffset = 2 * LeftOf(axis, next.Node);

        return parallel
            && twiceOffset > Math.Abs(axis.WidthMm - next.WidthMm)
            && twiceOffset <= axis.WidthMm + next.WidthMm;
    }

    /// <summary>
    /// Gives each pair of such roads one border, their cuts being level. False when one of a pair ends before
    /// the other starts.
    /// </summary>
    public static bool Join(BranchAxis[] ring, bool[] onTop, long[] cuts, int toleranceMm)
    {
        for (var i = 0; i < ring.Length; i++)
        {
            var j = (i + 1) % ring.Length;
            if (onTop[i] && !ShareBorder(ring[i], ring[j], (cuts[i], cuts[j]), toleranceMm))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Makes the roads of every run start level with the one whose cut is farthest.</summary>
    // As many passes as roads carry the farthest cut to the end of any run.
    public static void LevelCuts(BranchAxis[] ring, bool[] onTop, long[] cuts)
    {
        for (var pass = 0; pass < ring.Length; pass++)
        {
            for (var i = 0; i < ring.Length; i++)
            {
                if (onTop[i])
                {
                    var j = (i + 1) % ring.Length;
                    var ahead = AheadOf(ring[i], ring[j].Node);
                    cuts[i] = Math.Max(cuts[i], ahead + cuts[j]);
                    cuts[j] = cuts[i] - ahead;
                }
            }
        }
    }

    // The border runs up the middle of the shared band to where the shorter road ends, or to where the
    // junction at the far end of one takes it over, then steps over to the edge of the road that carries on at
    // its own width. Both strips take the very same points.
    private static bool ShareBorder(
        BranchAxis axis, BranchAxis next, (long Own, long Next) cuts, int toleranceMm)
    {
        var ahead = AheadOf(axis, next.Node);
        var end = Math.Min(Math.Min(axis.Length, ahead + next.Length), Math.Min(axis.Limit, ahead + next.Limit));
        if (cuts.Own >= axis.Length || cuts.Next >= next.Length || end <= cuts.Own)
        {
            return false;
        }

        var rounding = RoundingInTolerances * toleranceMm;
        var taken = (Own: axis.ReachesFarCut(end, rounding), Next: next.ReachesFarCut(end - ahead, rounding));
        var middle = ((2.0 * LeftOf(axis, next.Node)) + axis.WidthMm - next.WidthMm) / 4;

        // Both taken over: the two junctions meet on the middle line and no road steps out.
        if (taken.Own && taken.Next)
        {
            Mm2[] start = [axis.Beside(cuts.Own, middle)];
            axis.ShareBorder(BranchSide.Left, cuts.Own, start, continues: false);
            next.ShareBorder(BranchSide.Right, cuts.Next, start, continues: false);

            return true;
        }

        var (ownCarriesOn, nextCarriesOn) = CarryingOn(taken, axis.Length - ahead - next.Length, rounding);
        Mm2[] border = [axis.Beside(cuts.Own, middle), axis.Beside(end, middle)];
        Mm2[] step = ownCarriesOn ? [axis.PointAt(end, BranchSide.Left)]
            : nextCarriesOn ? [next.PointAt(end - ahead, BranchSide.Right)]
            : [];
        border = [.. border, .. step];

        axis.ShareBorder(BranchSide.Left, cuts.Own, border, ownCarriesOn);
        next.ShareBorder(BranchSide.Right, cuts.Next, border, nextCarriesOn);
        FollowTheTakenRoad(axis, next, taken, (axis.Length - ahead - next.Length, rounding));

        return true;
    }

    private static void FollowTheTakenRoad(
        BranchAxis axis, BranchAxis next, (bool Own, bool Next) taken, (long OwnExcess, int Rounding) ends)
    {
        if (taken.Own && -ends.OwnExcess > ends.Rounding)
        {
            next.Follow(BranchSide.Right, axis);
        }
        else if (taken.Next && ends.OwnExcess > ends.Rounding)
        {
            axis.Follow(BranchSide.Left, next);
        }
    }

    // The road the far junction takes over goes on at its own width; with neither, the longer one does.
    private static (bool Own, bool Next) CarryingOn((bool Own, bool Next) taken, long ownExcess, int rounding) =>
        taken.Own || taken.Next ? taken : (ownExcess > rounding, -ownExcess > rounding);

    private static (long X, long Z) WayOf(BranchAxis axis) =>
        ((long)axis.Heading.X - axis.Node.X, (long)axis.Heading.Z - axis.Node.Z);

    // South is +Z, so the left of a way (x, z) is (z, -x).
    private static long LeftOf(BranchAxis axis, Mm2 point)
    {
        var (x, z) = WayOf(axis);

        return (long)Exact.Rounded(
            ((Int128)(point.X - (long)axis.Node.X) * z) - ((Int128)(point.Z - (long)axis.Node.Z) * x),
            axis.HeadingLength);
    }

    private static long AheadOf(BranchAxis axis, Mm2 point) =>
        (long)Exact.Rounded(Predicates.Dot(axis.Node, axis.Heading, point), axis.HeadingLength);
}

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
        var plans = new List<Plan>();
        foreach (var group in Groups(sorted, shape, limits))
        {
            if (group.Length > 1 || group[0].Branches.Length > 1)
            {
                plans.Add(PlanOf(group, shape));
            }
        }

        JoinFarEnds(plans);

        // Every border is shared before any junction is drawn: a strip reads the ones at both its ends.
        var shared = plans.ConvertAll(
            static plan => plan.Draft is { } draft && JunctionBuilder.ShareBorders(draft));
        var junctions = new CompoundJunction[plans.Count];
        for (var i = 0; i < junctions.Length; i++)
        {
            junctions[i] = Of(plans[i], shared[i], limits);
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

    // A road in the rings of two junctions joins them: each learns where the other one cuts it.
    private static void JoinFarEnds(List<Plan> plans)
    {
        // Only looked up, never walked.
        var seen = new Dictionary<long, (BranchAxis Road, long Cut)>();
        foreach (var plan in plans)
        {
            if (plan.Draft is not { } draft)
            {
                continue;
            }

            for (var i = 0; i < draft.Ring.Length; i++)
            {
                var (road, cut) = (draft.Ring[i], draft.Cuts[i]);
                if (seen.TryGetValue(road.SegmentId, out var far))
                {
                    var shortMm = SideBySideRoads.RoundingInTolerances * draft.ToleranceMm;
                    road.JoinFarEnd(far.Road, far.Cut, cut, shortMm);
                    far.Road.JoinFarEnd(road, cut, far.Cut, shortMm);
                }
                else
                {
                    seen.Add(road.SegmentId, (road, cut));
                }
            }
        }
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
        if (outerCount < 2 || ring.Length != outerCount)
        {
            return new(nodes, outerCount, null, JunctionLimits.OverlapReason);
        }

        var draft = JunctionBuilder.Prepare(
            nodes[0].Id, ring, shape, InnerHalfWidth(axes, inner), out var failure);

        return new(nodes, outerCount, draft, failure);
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
