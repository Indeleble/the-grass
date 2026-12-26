using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>How far from the node the corner ends on each of its two edges, and the bulge of its arc.</summary>
/// <param name="Tangent">How much of both reaches is the rounding: without it the edges meet.</param>
internal readonly record struct Corner(Int128 Reach, Int128 NextReach, int SagittaMm, Int128 Tangent = default);

/// <summary>The corners between the branches of a junction: where they end, how they are rounded and what they cut.</summary>
internal static class JunctionCorners
{
    // The corner after each branch; null when two of them leave one node the same way. Roads on top of each
    // other only have to clear the road between their nodes.
    public static Corner[]? Of(BranchAxis[] ring, bool[] onTop, JunctionShape shape, int innerHalfWidthMm)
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

    // Where each strip starts. Null when that leaves no strip.
    public static long[]? CutsOf(BranchAxis[] axes, Corner[] corners)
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
    public static long CutOf(Corner[] corners, int branch)
    {
        var previous = corners[(branch + corners.Length - 1) % corners.Length];

        return (long)Int128.Max(0, Int128.Max(previous.NextReach, corners[branch].Reach));
    }

    /// <summary>How far from the node the points where the corners end are, at most.</summary>
    public static long RadiusOf(BranchAxis[] axes, JunctionShape shape)
    {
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

    // The corner from the left edge of a branch to the right edge of the next one anticlockwise. The two may
    // leave different nodes of a fused junction, joined by a road of the given half width. Null when they
    // leave one node the same way.
    public static Corner? Between(BranchAxis axis, BranchAxis next, JunctionShape shape, int innerHalfWidthMm)
    {
        var turn = Predicates.Orientation(axis.Node, axis.Heading, WayFrom(axis, next));
        var opening = OpeningOf(axis, next);
        var oneNode = axis.Node == next.Node;
        if (turn == 0 && opening.Dot > 0 && oneNode)
        {
            return null;
        }

        if (!oneNode && SideBySideRoads.AreParallel(axis, next, shape.ToleranceMm))
        {
            // Side by side out of two nodes: straight across, level with the edge of the road between them.
            return new Corner(innerHalfWidthMm, innerHalfWidthMm, 0);
        }

        // In line, or so nearly that the edges only meet far behind the node: one width tapers into the other.
        var straight = Taper(axis.WidthMm, next.WidthMm);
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

    private static Corner Taper(int widthMm, int nextWidthMm)
    {
        var taper = Math.Abs(widthMm - nextWidthMm) / 2;

        return new(taper, taper, 0);
    }

    private static Opening OpeningOf(BranchAxis axis, BranchAxis next)
    {
        var nextWay = WayFrom(axis, next);

        return new(
            (Int128)axis.HeadingLength * next.HeadingLength,
            Predicates.Dot(axis.Node, axis.Heading, nextWay),
            Int128.Abs(Predicates.Cross(axis.Node, axis.Heading, nextWay)));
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

    /// <summary>The vertices of a corner, from the left edge of its branch to the right edge of the next one.</summary>
    public static Mm2[] RoundingOf(Corner corner, BranchAxis axis, BranchAxis next)
    {
        var (reach, nextReach) = ((long)corner.Reach, (long)corner.NextReach);
        var arc = Arc(axis.PointAt(reach, BranchSide.Left), next.PointAt(nextReach, BranchSide.Right), corner.SagittaMm);
        if (Bends(axis) || Bends(next))
        {
            KeepOff(axis, reach, BranchSide.Left, arc);
            KeepOff(next, nextReach, BranchSide.Right, arc);
        }

        return arc;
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

    public static Mm2[] Arc(Mm2 start, Mm2 end, int sagittaMm)
    {
        // Rounding the ends to the grid may leave the chord a hair short for the sagitta.
        var halfChord = (int)(BranchAxis.LengthBetween(start, end) / 2);
        var sagitta = Math.Clamp(sagittaMm, -halfChord, halfChord);
        var arc = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
        ArcSampling.WriteVertices(start, end, sagitta, arc);

        return arc;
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
