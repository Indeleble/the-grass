using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// The corners of a junction with loose ends: between the roads of one node or of two, with the road between the nodes,
/// and as little rounded as it takes to fit them on the roads.
/// </summary>
internal static class LooseEndCorners
{
    public static Corner[]? CornersOf(BranchAxis[] ring, bool[] onTop, JunctionShape shape, int innerHalfWidthMm)
    {
        var corners = JunctionBuilder.CornersOf(ring, onTop, shape, innerHalfWidthMm);
        for (var i = 0; i < corners?.Length; i++)
        {
            var next = ring[(i + 1) % ring.Length];
            if (ring[i].Node != next.Node && corners[i].Tangent > 0)
            {
                corners[i] = PastTheRoadBetween(corners[i], (ring[i], next), shape, innerHalfWidthMm);
            }
        }

        return corners;
    }

    // The corner of two roads of different nodes. There is none when it would touch either of them before that one leaves
    // the road between the nodes: each has its own with that road. Where a road turns away from it at the node, the corner
    // is no more rounded than it is past the bend.
    private static Corner PastTheRoadBetween(
        Corner corner, (BranchAxis Axis, BranchAxis Next) roads, JunctionShape shape, int halfWidthMm)
    {
        var (axis, next) = roads;
        var (own, other) = CornersWith(RoadBetween(axis.Node, next.Node, halfWidthMm), axis, next, shape);
        if (corner.Reach < own.Reach - own.Tangent || corner.NextReach < other.NextReach - other.Tangent)
        {
            return default;
        }

        var room = Int128.Min(
            TurnsAway(own) ? corner.Reach - corner.Tangent : corner.Tangent,
            TurnsAway(other) ? corner.NextReach - corner.Tangent : corner.Tangent);

        return room <= 0 ? default : WithLessRounding(corner, corner.Tangent - room);
    }

    private static bool TurnsAway(Corner withTheRoadBetween) => withTheRoadBetween.SagittaMm < 0;

    // Two roads of different nodes only have a corner of their own when it rounds the angle between them: a straight one would
    // take the ground from one node to the other.
    public static bool IsBetween(BranchAxis axis, BranchAxis next, Corner corner) =>
        axis.Node == next.Node || corner.Tangent > 0;

    // Two corners of one road may round to reaches a millimetre apart, and a corner that ends so close to the cut takes the
    // place of the start of the strip in the outline: it ends on the cut instead.
    public static Corner LevelWithCuts(Corner corner, (long Own, long Next) cuts, int toleranceMm) => corner with
    {
        Reach = cuts.Own - corner.Reach <= toleranceMm ? cuts.Own : corner.Reach,
        NextReach = cuts.Next - corner.NextReach <= toleranceMm ? cuts.Next : corner.NextReach,
    };

    // From either end. It has no more length for a corner than there is from node to node.
    public static (BranchAxis Way, BranchAxis Back) RoadBetween(Mm2 from, Mm2 to, int halfWidthMm) => (
        new(from, new(0, to, 2 * halfWidthMm) { EndsLoose = true }),
        new(to, new(0, from, 2 * halfWidthMm) { EndsLoose = true }));

    public static (Corner Own, Corner Other) CornersWith(
        (BranchAxis Way, BranchAxis Back) road, BranchAxis axis, BranchAxis next, JunctionShape shape) => (
        JunctionBuilder.Between(axis, road.Way, shape, innerHalfWidthMm: 0) ?? default,
        JunctionBuilder.Between(road.Back, next, shape, innerHalfWidthMm: 0) ?? default);

    // The road at the other end may leave the edge of this one past its node: up to there it has room for a corner.
    public static BranchAxis Stretched(BranchAxis road, Int128 byMm)
    {
        if (byMm <= 0)
        {
            return road;
        }

        var (from, to) = (road.Node, road.Heading);
        var end = new Mm2(
            Exact.ToGrid(to.X + Exact.Rounded(((Int128)to.X - from.X) * byMm, road.HeadingLength)),
            Exact.ToGrid(to.Z + Exact.Rounded(((Int128)to.Z - from.Z) * byMm, road.HeadingLength)));

        return new(from, new(0, end, road.WidthMm) { EndsLoose = true });
    }

    // An arc between the same two edges is smaller by as much as its tangents are shorter.
    public static Corner WithLessRounding(Corner corner, BranchAxis axis, BranchAxis next)
    {
        var over = Int128.Max(
            axis.EndsLoose ? corner.Reach - axis.Length : 0, next.EndsLoose ? corner.NextReach - next.Length : 0);

        return WithLessRounding(corner, over);
    }

    private static Corner WithLessRounding(Corner corner, Int128 overMm)
    {
        var back = Int128.Clamp(overMm, 0, corner.Tangent);
        if (back == 0)
        {
            return corner;
        }

        var left = corner.Tangent - back;

        return new(corner.Reach - back, corner.NextReach - back, (int)(corner.SagittaMm * left / corner.Tangent), left);
    }
}
