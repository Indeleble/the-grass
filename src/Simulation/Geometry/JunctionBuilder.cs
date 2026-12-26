using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>The junction of one node, as pieces in canonical form (ADR-0016 D4).</summary>
/// <remarks>
/// A platform with rounded corners and one strip per branch. Each branch is cut where its corners end; every
/// decision is taken on integers and only the positions of derived points use doubles (ADR-0016 D2).
/// </remarks>
public static class JunctionBuilder
{
    /// <summary>
    /// The pieces of the junction, or null when it cannot be drawn. The angle limits are not checked here, so
    /// that a junction over them can still be drawn.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Fewer than two branches, a width that is not positive, two branches of one segment, a branch ending on
    /// the node, a stretch ending where it starts or a sagitta longer than half its chord.
    /// </exception>
    public static JunctionPieces? Build(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape) =>
        Build(nodeId, node, branches, shape, out _);

    /// <summary>
    /// The same, also saying why there are no pieces: <see cref="JunctionLimits.AngleReason"/> when two
    /// branches leave the same way, and <see cref="JunctionLimits.OverlapReason"/> when a corner reaches the
    /// end of a branch or the pieces would cover each other.
    /// </summary>
    public static JunctionPieces? Build(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape, out string? reason)
    {
        var axes = AnticlockwiseFromLowest(node, AxesOf(node, branches));

        return FromRing(nodeId, axes, shape, innerHalfWidthMm: 0, out reason);
    }

    /// <summary>
    /// The pieces round branches given anticlockwise, each from its own node: one platform and a strip each.
    /// </summary>
    internal static JunctionPieces? FromRing(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        var draft = Prepare(platformId, ring, shape, innerHalfWidthMm, out reason);
        if (draft is null)
        {
            return null;
        }

        var pieces = ShareBorders(draft) ? Assemble(draft) : null;
        reason = pieces is null ? JunctionLimits.OverlapReason : null;

        return pieces;
    }

    /// <summary>
    /// The first half of <see cref="FromRing"/>: the corners and where each strip starts. A network needs the
    /// cuts of every junction before the roads that join two of them can be drawn.
    /// </summary>
    internal static JunctionDraft? Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        // Only the outline of everything together covers the road between fused nodes whatever the angles of the others.
        if (Array.Exists(ring, axis => axis.Node != ring[0].Node))
        {
            return LooseEnds.Prepare(platformId, ring, shape, innerHalfWidthMm, out reason);
        }

        var draft = PrepareWithAStripEach(platformId, ring, shape, innerHalfWidthMm, out reason);
        var hasNoRoom = draft is null
            ? reason == JunctionLimits.OverlapReason
            : LeavesALooseEndNoStrip(draft);
        if (hasNoRoom && Array.Exists(ring, axis => axis.EndsLoose))
        {
            return LooseEnds.Prepare(platformId, ring, shape, innerHalfWidthMm, out reason);
        }

        return draft;
    }

    // Levelling the cuts of two roads on top of each other may take the one of a loose end past it.
    private static bool LeavesALooseEndNoStrip(JunctionDraft draft) => Array.Exists(
        draft.Ring, axis => axis.EndsLoose && draft.Cuts[Array.IndexOf(draft.Ring, axis)] >= axis.Length);

    private static JunctionDraft? PrepareWithAStripEach(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        var onTop = SideBySideRoads.OnTopOf(ring, shape.ToleranceMm);
        if (CornersOf(ring, onTop, shape, innerHalfWidthMm) is not { } corners)
        {
            reason = JunctionLimits.AngleReason;

            return null;
        }

        var cuts = Cuts(ring, corners);
        reason = cuts is null ? JunctionLimits.OverlapReason : null;
        if (cuts is null)
        {
            return null;
        }

        SideBySideRoads.LevelCuts(ring, onTop, cuts);

        return new(platformId, ring, onTop, corners, cuts, shape.ToleranceMm);
    }

    /// <summary>
    /// Roads on top of each other start level and have one border, with no corner between them. False when
    /// that cannot be done. Every junction joined by a road does this before any of them is assembled.
    /// </summary>
    internal static bool ShareBorders(JunctionDraft draft)
    {
        var (ring, onTop, cuts) = (draft.Ring, draft.OnTop, draft.Cuts);
        if (!SideBySideRoads.Join(ring, onTop, cuts, draft.ToleranceMm))
        {
            return false;
        }

        for (var i = 0; i < ring.Length; i++)
        {
            if (onTop[i])
            {
                draft.Corners[i] = new(cuts[i], cuts[(i + 1) % ring.Length], 0);
            }
        }

        return true;
    }

    // The corner after each branch; null when two of them leave one node the same way. Roads on top of each
    // other only have to clear the road between their nodes.
    internal static Corner[]? CornersOf(
        BranchAxis[] ring, bool[] onTop, JunctionShape shape, int innerHalfWidthMm)
    {
        var corners = new Corner[ring.Length];
        for (var i = 0; i < ring.Length; i++)
        {
            var next = ring[(i + 1) % ring.Length];
            var found = onTop[i]
                ? new Corner(innerHalfWidthMm, innerHalfWidthMm, 0)
                : Between(ring[i], next, shape, innerHalfWidthMm);
            if (found is not { } corner)
            {
                return null;
            }

            corners[i] = corner;
            if (ring[i].Node == next.Node && corner.Reach == 0 && corner.NextReach == 0)
            {
                next.ShareRightEdgeStart(ring[i], shape.ToleranceMm);
            }
        }

        return corners;
    }

    /// <summary>How far from the node its platform reaches, however short its branches are.</summary>
    internal static long CoreRadius(Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape)
    {
        var axes = AnticlockwiseFromLowest(node, AxesOf(node, branches));
        long radius = 0;
        for (var i = 0; i < axes.Length; i++)
        {
            var next = (i + 1) % axes.Length;
            if (Between(axes[i], axes[next], shape, innerHalfWidthMm: 0) is { } corner)
            {
                radius = Math.Max(radius, CornerPointRadius(corner.Reach, axes[i].WidthMm));
                radius = Math.Max(radius, CornerPointRadius(corner.NextReach, axes[next].WidthMm));
            }
        }

        return radius;
    }

    // The distance to the point of an edge level with the end of a corner.
    private static long CornerPointRadius(Int128 reach, int widthMm)
    {
        var along = Int128.Max(reach, 0);

        return (long)Exact.Root((UInt128)((along * along) + ((Int128)widthMm * widthMm / 4)));
    }

    // Sorted by segment identifier.
    internal static BranchAxis[] AxesOf(Mm2 node, ReadOnlySpan<JunctionBranch> branches)
    {
        if (branches.Length < 2)
        {
            throw new ArgumentException("A node joins at least two branches.", nameof(branches));
        }

        var sorted = branches.ToArray();
        Array.Sort(sorted, static (first, second) => first.SegmentId.CompareTo(second.SegmentId));
        var axes = new BranchAxis[sorted.Length];
        for (var i = 0; i < sorted.Length; i++)
        {
            if (sorted[i].WidthMm <= 0)
            {
                throw new ArgumentException("A branch has a positive width.", nameof(branches));
            }

            if (i > 0 && sorted[i].SegmentId == sorted[i - 1].SegmentId)
            {
                throw new ArgumentException("A segment leaves a node only once.", nameof(branches));
            }

            axes[i] = new BranchAxis(node, sorted[i]);
        }

        return axes;
    }

    internal static BranchAxis[] AnticlockwiseFromLowest(Mm2 node, BranchAxis[] axes)
    {
        var lowest = axes[0];
        Array.Sort(axes, (first, second) =>
        {
            var byAngle = Predicates.CompareAngularOrder(node, first.Heading, second.Heading);

            return byAngle != 0 ? byAngle : first.SegmentId.CompareTo(second.SegmentId);
        });
        var start = Array.IndexOf(axes, lowest);

        return [.. axes[start..], .. axes[..start]];
    }

    // The corner from the left edge of a branch to the right edge of the next one anticlockwise. The two may
    // leave different nodes of a fused junction, joined by a road of the given half width. Null when they
    // leave one node the same way.
    private static Corner? Between(BranchAxis axis, BranchAxis next, JunctionShape shape, int innerHalfWidthMm)
    {
        var nextWay = WayFrom(axis, next);
        var turn = Predicates.Orientation(axis.Node, axis.Heading, nextWay);
        var dot = Predicates.Dot(axis.Node, axis.Heading, nextWay);
        var oneNode = axis.Node == next.Node;
        if (turn == 0 && dot > 0 && oneNode)
        {
            return null;
        }

        if (!oneNode && SideBySideRoads.AreParallel(axis, next, shape.ToleranceMm))
        {
            // Side by side out of two nodes: straight across, level with the edge of the road between them.
            return new Corner(innerHalfWidthMm, innerHalfWidthMm, 0);
        }

        // In line, or so nearly that the edges only meet far behind the node: one width tapers into the other.
        var taper = Math.Abs(axis.WidthMm - next.WidthMm) / 2;
        var straight = new Corner(taper, taper, 0);
        var opening = new Opening(
            (Int128)axis.HeadingLength * next.HeadingLength,
            dot,
            Int128.Abs(Predicates.Cross(axis.Node, axis.Heading, nextWay)));
        if (IsInLine(opening, Math.Max(axis.WidthMm, next.WidthMm), shape))
        {
            return straight;
        }

        if (turn < 0)
        {
            return oneNode ? AroundTheNode(opening, axis.WidthMm, next.WidthMm) : new Corner(0, 0, 0);
        }

        return WhereEdgesMeet(axis, next, opening, shape) ?? straight;
    }

    // The way of the next branch, seen from the node of this one.
    private static Mm2 WayFrom(BranchAxis axis, BranchAxis next) => new(
        next.Heading.X - next.Node.X + axis.Node.X, next.Heading.Z - next.Node.Z + axis.Node.Z);

    // The rounded corner of two branches less than half a turn apart. How far along each edge both meet:
    // (other half width + own half width * cos) / sin. Null when that is too far behind the node.
    private static Corner? WhereEdgesMeet(BranchAxis axis, BranchAxis next, Opening opening, JunctionShape shape)
    {
        var nextWay = WayFrom(axis, next);
        var (shift, nextShift) = Shifts(axis, next.Node, nextWay, next.HeadingLength);
        var reach = MeetingDistance(opening, axis.WidthMm, next.WidthMm) + shift;
        var nextReach = MeetingDistance(opening, next.WidthMm, axis.WidthMm) + nextShift;
        var farthestBehind = shape.MaxTangentMm + BranchAxis.LengthBetween(axis.Node, next.Node);

        return Int128.Min(reach, nextReach) < -farthestBehind
            ? null
            : WithFillet(new(reach, nextReach, 0), opening, shape);
    }

    // How much farther along each edge they meet because the next one leaves another node: with D from one
    // node to the other, cross(D, next) / cross(own, next) ways of this one and cross(D, own) / the same of
    // the next. Nothing for one node.
    private static (Int128 Own, Int128 Next) Shifts(
        BranchAxis axis, Mm2 nextNode, Mm2 nextWay, long nextLength)
    {
        Int128 across = Predicates.Cross(axis.Node, axis.Heading, nextWay);
        var sign = Int128.Sign(across);

        return (
            Exact.Rounded(
                sign * (Int128)Predicates.Cross(axis.Node, nextNode, nextWay) * axis.HeadingLength,
                sign * across),
            Exact.Rounded(
                sign * (Int128)Predicates.Cross(axis.Node, nextNode, axis.Heading) * nextLength,
                sign * across));
    }

    // Opposite ways, so nearly that two roads of that width would have a corner within the tolerance. Both
    // sides of the pair get the same answer: (half width + radius) * sin / 2 <= tolerance.
    private static bool IsInLine(Opening opening, int widthMm, JunctionShape shape) =>
        opening.Dot < 0
        && (widthMm + (2L * shape.CornerRadiusMm)) * opening.Across <= 4 * shape.ToleranceMm * opening.Lengths;

    // Over half a turn: the platform goes round the node, bulging away from it.
    private static Corner AroundTheNode(Opening opening, int widthMm, int nextWidthMm)
    {
        var meanHalfWidth = ((double)widthMm + nextWidthMm) / 4;

        return new(0, 0, GeoRound.ToInt32(-meanHalfWidth * (1 - opening.HalfAngleSine)));
    }

    private static Int128 MeetingDistance(Opening opening, int ownWidthMm, int otherWidthMm) => Exact.Rounded(
        (ownWidthMm * opening.OnePlusCosine) + ((otherWidthMm - ownWidthMm) * opening.Lengths),
        2 * opening.Across);

    // Moves both reaches out to where an arc of the corner radius touches the edges, within the maximum.
    private static Corner WithFillet(Corner sharp, Opening opening, JunctionShape shape)
    {
        var tangent = Int128.Clamp(
            Exact.Rounded(shape.CornerRadiusMm * opening.OnePlusCosine, opening.Across), 0, shape.MaxTangentMm);
        if (tangent == 0)
        {
            return sharp;
        }

        var radius = (double)tangent * (double)opening.Across / (double)opening.OnePlusCosine;
        var sagitta = GeoRound.ToInt32(radius * (1 - opening.HalfAngleSine));

        return new(sharp.Reach + tangent, sharp.NextReach + tangent, sagitta, tangent);
    }

    // Where each strip starts. Null when that leaves no strip.
    private static long[]? Cuts(BranchAxis[] axes, Corner[] corners)
    {
        var cuts = new long[axes.Length];
        for (var i = 0; i < axes.Length; i++)
        {
            cuts[i] = CutOf(corners, i);
            if (cuts[i] >= axes[i].Length)
            {
                return null;
            }
        }

        return cuts;
    }

    // Past the corners of both edges of the road.
    internal static long CutOf(Corner[] corners, int branch)
    {
        var previous = corners[(branch + corners.Length - 1) % corners.Length];

        return (long)Int128.Max(0, Int128.Max(previous.NextReach, corners[branch].Reach));
    }

    internal static JunctionPieces? Assemble(JunctionDraft draft)
    {
        var (platformId, axes, corners, cuts) = (draft.PlatformId, draft.Ring, draft.Corners, draft.Cuts);
        var vertices = new SharedVertexList();
        var pieces = new List<JunctionPiece>(axes.Length + 1);
        var platform = draft.Covered is null ? PlatformRing(axes, corners, cuts) : LooseEnds.PlatformOf(draft);
        if (HasArea(platform))
        {
            pieces.Add(new(platformId, JunctionPieceKind.Platform, vertices.Contour(platform)));
        }

        for (var i = 0; i < axes.Length; i++)
        {
            var strip = vertices.Contour(StripRing(axes[i], cuts[i]));
            pieces.Add(new(axes[i].SegmentId, JunctionPieceKind.Strip, strip));
        }

        pieces.Sort(static (first, second) => (first.Id, first.Kind).CompareTo((second.Id, second.Kind)));
        var contours = pieces.ConvertAll(static piece => piece.Contour.ToArray());
        var positions = vertices.ToArray();

        var branches = new List<BranchCut>(axes.Length);
        for (var i = 0; i < axes.Length; i++)
        {
            branches.Add(new(axes[i], cuts[i]));
        }

        foreach (var taken in draft.TakenWhole)
        {
            branches.Add(new(taken, taken.Length));
        }

        return JunctionOverlap.IsPartition(positions, contours)
            ? new(positions, [.. pieces], vertices.Border(contours), [.. branches])
            : null;
    }

    // Anticlockwise round the node: up the right edge of each branch, across its cut, back down its left edge
    // and round the corner to the next one.
    private static List<Mm2> PlatformRing(BranchAxis[] axes, Corner[] corners, long[] cuts)
    {
        var ring = new List<Mm2>();
        for (var i = 0; i < axes.Length; i++)
        {
            var previous = corners[(i + axes.Length - 1) % axes.Length];
            var next = axes[(i + 1) % axes.Length];
            var reach = (long)corners[i].Reach;
            axes[i].AddEdge(ring, (long)previous.NextReach, cuts[i], BranchSide.Right);
            axes[i].AddEdge(ring, cuts[i], reach, BranchSide.Left);
            var arc = Arc(
                axes[i].PointAt(reach, BranchSide.Left),
                next.PointAt((long)corners[i].NextReach, BranchSide.Right),
                corners[i].SagittaMm);
            if (Bends(axes[i]) || Bends(next))
            {
                KeepOff(axes[i], reach, BranchSide.Left, arc);
                KeepOff(next, (long)corners[i].NextReach, BranchSide.Right, arc);
            }

            ring.AddRange(arc);
        }

        return ring;
    }

    private static List<Mm2> StripRing(BranchAxis axis, long cut)
    {
        var ring = new List<Mm2>();
        axis.AddSide(ring, cut, BranchSide.Right);
        var left = new List<Mm2>();
        axis.AddSide(left, cut, BranchSide.Left);
        left.Reverse();
        ring.AddRange(left);

        return ring;
    }

    // Whether the road may leave its first direction: it starts in an arc or goes on past its first line.
    private static bool Bends(BranchAxis axis) => !axis.IsStraight || axis.GoesOn;

    // The arc of a corner touches the edges of two roads that go straight on. Where one of them bends the arc would take
    // a sliver off the width of either, so there the corner follows the edge (story 079b).
    private static void KeepOff(BranchAxis axis, long reach, BranchSide side, Mm2[] arc)
    {
        for (var i = 1; i < arc.Length - 1; i++)
        {
            var along = Math.Min(axis.DistanceAlong(arc[i]), reach);
            var edge = axis.PointAt(along, side);
            var opposite = axis.PointAt(along, side == BranchSide.Right ? BranchSide.Left : BranchSide.Right);
            if (along > 0 && Predicates.Dot(opposite, edge, arc[i]) < Predicates.Dot(opposite, edge, edge))
            {
                arc[i] = edge;
            }
        }
    }

    internal static Mm2[] Arc(Mm2 start, Mm2 end, int sagittaMm)
    {
        // Rounding the ends to the grid may leave the chord a hair short for the sagitta.
        var halfChord = (int)(BranchAxis.LengthBetween(start, end) / 2);
        var sagitta = Math.Clamp(sagittaMm, -halfChord, halfChord);
        var arc = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
        ArcSampling.WriteVertices(start, end, sagitta, arc);

        return arc;
    }

    private static bool HasArea(List<Mm2> ring)
    {
        Int128 twice = 0;
        for (var i = 1; i < ring.Count - 1; i++)
        {
            twice += Predicates.Cross(ring[0], ring[i], ring[i + 1]);
        }

        return twice != 0;
    }

    // The angle between two ways, as the product of their lengths and their dot and cross products with it.
    private readonly record struct Opening(Int128 Lengths, long Dot, Int128 Across)
    {
        // Near half a turn the lengths, rounded down, are too coarse to add to the dot product: the same
        // value then comes from (L + D) (L - D) = across^2.
        public Int128 OnePlusCosine =>
            Dot >= 0 ? Lengths + Dot : Exact.Rounded(Across * Across, Lengths - Dot);

        public double HalfAngleSine =>
            DetMath.Sqrt((double)Int128.Max(Lengths - Dot, 0) / (double)(2 * Lengths));
    }
}

/// <summary>How far from the node the corner ends on each of its two edges, and the bulge of its arc.</summary>
/// <param name="Tangent">How much of both reaches is the rounding: without it the edges meet.</param>
internal readonly record struct Corner(Int128 Reach, Int128 NextReach, int SagittaMm, Int128 Tangent = default);

/// <summary>A junction whose strips are cut but not yet drawn.</summary>
internal sealed record JunctionDraft(
    long PlatformId, BranchAxis[] Ring, bool[] OnTop, Corner[] Corners, long[] Cuts, int ToleranceMm)
{
    /// <summary>The roads that end loose inside the platform: they are branches with no strip.</summary>
    public BranchAxis[] TakenWhole { get; init; } = [];

    /// <summary>The closed paths the platform covers because of them; null for a junction with none.</summary>
    public IReadOnlyList<Mm2[]>? Covered { get; init; }
}
