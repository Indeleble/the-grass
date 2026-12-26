using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// A junction of fused nodes, or with roads that end loose before their corners do (stories herramientas-de-trazado 079b-4
/// and 079b-6). The platform is the outline of all it takes together, whatever the angles and however many there are: the
/// loose roads whole, the start of the ones that go on, the corners that fit between them and the road between the nodes.
/// </summary>
internal static class LooseEnds
{
    public static JunctionDraft? Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        reason = JunctionLimits.AngleReason;
        if (CornersOf(ring, new bool[ring.Length], shape, innerHalfWidthMm) is not { } corners)
        {
            return null;
        }

        while (true)
        {
            var strips = Array.FindAll(ring, axis => !axis.IsTakenWhole);
            var onTop = SideBySideRoads.OnTopOf(strips, shape.ToleranceMm);
            var stripCorners = strips.Length < 2
                ? new Corner[strips.Length]
                : CornersOf(strips, onTop, shape, innerHalfWidthMm);
            if (stripCorners is null)
            {
                return null;
            }

            var covered = CoveredBy(ring, corners, shape, innerHalfWidthMm);
            var cuts = CutsOf(strips, stripCorners, covered, shape.ToleranceMm);
            SideBySideRoads.LevelCuts(strips, onTop, cuts);

            var tooShort = Array.FindAll(strips, axis => cuts[Array.IndexOf(strips, axis)] >= axis.Length);
            if (tooShort.Length == 0)
            {
                reason = null;
                DropThoseOverARoad(stripCorners, strips, onTop, ring);
                AddStartsOnTop(covered, strips, onTop, cuts, shape.ToleranceMm);

                return new(platformId, strips, onTop, stripCorners, cuts, shape.ToleranceMm)
                {
                    TakenWhole = Array.FindAll(ring, axis => axis.IsTakenWhole),
                    Covered = covered,
                };
            }

            if (!Array.Exists(tooShort, axis => axis.EndsLoose))
            {
                reason = JunctionLimits.OverlapReason;

                return null;
            }

            // Without them the corners of the rest may be others.
            foreach (var axis in Array.FindAll(tooShort, axis => axis.EndsLoose))
            {
                axis.TakeWhole();
            }
        }
    }

    /// <summary>The border of the platform, anticlockwise.</summary>
    public static List<Mm2> PlatformOf(JunctionDraft draft)
    {
        var paths = new List<Mm2[]>(draft.Covered!);
        for (var i = 0; i < draft.Ring.Length; i++)
        {
            paths.Add(BandOf(draft.Ring[i], draft.Cuts[i]));
            if (draft.Ring.Length > 1)
            {
                var next = (i + 1) % draft.Ring.Length;
                var corner = LevelWithCuts(draft.Corners[i], (draft.Cuts[i], draft.Cuts[next]), draft.ToleranceMm);
                if (draft.OnTop[i] || IsBetween(draft.Ring[i], draft.Ring[next], corner))
                {
                    paths.Add(SectorOf(draft.Ring[i], draft.Ring[next], corner));
                }
            }
        }

        return PlatformOutline.Around(paths);
    }

    // Between two nodes a corner over the roads taken whole between two strips only says where the strips start: those roads
    // have their own with each neighbour.
    private static void DropThoseOverARoad(Corner[] corners, BranchAxis[] strips, bool[] onTop, BranchAxis[] ring)
    {
        for (var i = 0; i < corners.Length; i++)
        {
            var next = ring[(Array.IndexOf(ring, strips[i]) + 1) % ring.Length];
            if (next.IsTakenWhole && !onTop[i] && strips[i].Node != strips[(i + 1) % strips.Length].Node)
            {
                corners[i] = default;
            }
        }
    }

    private static Corner[]? CornersOf(BranchAxis[] ring, bool[] onTop, JunctionShape shape, int innerHalfWidthMm)
    {
        var corners = JunctionBuilder.CornersOf(ring, onTop, shape, innerHalfWidthMm);
        for (var i = 0; i < corners?.Length; i++)
        {
            var next = ring[(i + 1) % ring.Length];
            if (ring[i].Node != next.Node && corners[i].Tangent > 0)
            {
                corners[i] = PastTheRoadBetween(corners[i], ring[i], next, shape, innerHalfWidthMm);
            }
        }

        return corners;
    }

    // The corner of two roads of different nodes. There is none when it would touch either of them before that one leaves
    // the road between the nodes: each has its own with that road. Where a road turns away from it at the node, the corner
    // is no more rounded than it is past the bend.
    private static Corner PastTheRoadBetween(
        Corner corner, BranchAxis axis, BranchAxis next, JunctionShape shape, int halfWidthMm)
    {
        var (way, back) = RoadBetween(axis.Node, next.Node, halfWidthMm);
        var (own, other) = CornersWith(way, back, axis, next, shape);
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
    private static bool IsBetween(BranchAxis axis, BranchAxis next, Corner corner) =>
        axis.Node == next.Node || corner.Tangent > 0;

    // Two corners of one road may round to reaches a millimetre apart, and a corner that ends so close to the cut takes the
    // place of the start of the strip in the outline: it ends on the cut instead.
    private static Corner LevelWithCuts(Corner corner, (long Own, long Next) cuts, int toleranceMm) => corner with
    {
        Reach = cuts.Own - corner.Reach <= toleranceMm ? cuts.Own : corner.Reach,
        NextReach = cuts.Next - corner.NextReach <= toleranceMm ? cuts.Next : corner.NextReach,
    };

    // What the platform takes besides the start of each strip: the loose roads that have none, the corners beside them, as
    // rounded as they fit, and the road between the nodes of a fused junction with its corners, whether any road is loose or
    // not.
    private static List<Mm2[]> CoveredBy(BranchAxis[] ring, Corner[] corners, JunctionShape shape, int innerHalfWidthMm)
    {
        var paths = new List<Mm2[]>();
        for (var i = 0; i < ring.Length; i++)
        {
            var next = ring[(i + 1) % ring.Length];
            if (ring[i].IsTakenWhole)
            {
                paths.Add(BandOf(ring[i], ring[i].Length));
            }

            // Where the edges meet past the end of one of the roads both bands lie over each other up to there.
            var corner = WithLessRounding(corners[i], ring[i], next);
            if ((ring[i].IsTakenWhole || next.IsTakenWhole) && IsBetween(ring[i], next, corner)
                && corner.Reach <= ring[i].Length && corner.NextReach <= next.Length)
            {
                paths.Add(SectorOf(ring[i], next, corner));
            }

            if (ring[i].Node != next.Node)
            {
                AddBetweenNodes(paths, ring[i], next, shape, innerHalfWidthMm);
            }
        }

        return paths;
    }

    // A road on top of another gives way to it along the border they share, also before the other one starts: there
    // the platform takes all of it. It ends short of the cut, off the start of the other strip.
    private static void AddStartsOnTop(
        List<Mm2[]> covered, BranchAxis[] strips, bool[] onTop, long[] cuts, int toleranceMm)
    {
        var clearance = SideBySideRoads.RoundingInTolerances * toleranceMm;
        for (var i = 0; i < strips.Length; i++)
        {
            if ((onTop[i] || onTop[(i + strips.Length - 1) % strips.Length]) && cuts[i] > clearance)
            {
                covered.Add(BandOf(strips[i], cuts[i] - clearance));
            }
        }
    }

    // Where each strip starts: past its corners and past all that the platform takes on the road, also of the other ones.
    private static long[] CutsOf(BranchAxis[] strips, Corner[] corners, List<Mm2[]> covered, int toleranceMm)
    {
        // Off the edge of the strip, which no other vertex may touch.
        var clearance = SideBySideRoads.RoundingInTolerances * toleranceMm;
        var cuts = new long[strips.Length];
        for (var i = 0; i < strips.Length; i++)
        {
            var taken = new List<Mm2[]>(covered);
            for (var j = 0; j < strips.Length; j++)
            {
                if (j != i)
                {
                    taken.Add(BandOf(strips[j], JunctionBuilder.CutOf(corners, j)));
                }
            }

            cuts[i] = Math.Max(JunctionBuilder.CutOf(corners, i), FarthestOn(strips[i], taken, clearance) + clearance);
        }

        return cuts;
    }

    // How far along the road any of the paths gets on it: at one of their vertices, where they cross one of its edges or its
    // end or, for one that runs along an edge, up to where the road bends off it.
    private static long FarthestOn(BranchAxis road, List<Mm2[]> paths, int marginMm)
    {
        var sides = new List<Mm2>[] { [], [], [] };
        road.AddEdge(sides[0], 0, road.Length, BranchSide.Right);
        road.AddEdge(sides[1], 0, road.Length, BranchSide.Left);
        sides[2].AddRange([road.PointAt(road.Length, BranchSide.Right), road.PointAt(road.Length, BranchSide.Left)]);
        long farthest = 0;
        foreach (var path in paths)
        {
            for (var i = 0; i < path.Length; i++)
            {
                if (road.Covers(path[i], marginMm))
                {
                    farthest = Math.Max(farthest, road.DistanceAlong(path[i]));
                }

                foreach (var side in sides)
                {
                    for (var k = 1; k < side.Count; k++)
                    {
                        if (k < side.Count - 1 && IsBeside(side[k], path[i], path[(i + 1) % path.Length], marginMm))
                        {
                            farthest = Math.Max(farthest, road.DistanceAlong(side[k]));
                        }

                        if (PlatformOutline.CrossingOf((path[i], path[(i + 1) % path.Length]), (side[k - 1], side[k])) is { } crossing)
                        {
                            farthest = Math.Max(farthest, road.DistanceAlong(crossing));
                        }
                    }
                }
            }
        }

        return farthest;
    }

    private static bool IsBeside(Mm2 point, Mm2 from, Mm2 to, int marginMm) =>
        AxisQueries.ClosestPointOnAxis(point, [new(0, new[] { from, to })], marginMm) is not null;

    // The road from its node to that distance. It passes through the node, so that every path of the platform joins there.
    private static Mm2[] BandOf(BranchAxis axis, long lengthMm)
    {
        var band = new List<Mm2> { axis.Node };
        axis.AddEdge(band, 0, lengthMm, BranchSide.Right);
        axis.AddEdge(band, lengthMm, 0, BranchSide.Left);

        return [.. band];
    }

    // The corner and all there is between it and the nodes.
    private static Mm2[] SectorOf(BranchAxis axis, BranchAxis next, Corner corner)
    {
        var (reach, nextReach) = ((long)corner.Reach, (long)corner.NextReach);
        var arc = JunctionBuilder.Arc(
            axis.PointAt(reach, BranchSide.Left), next.PointAt(nextReach, BranchSide.Right), corner.SagittaMm);

        var sector = new List<Mm2> { axis.Node };
        axis.AddEdge(sector, 0, Math.Max(reach, 0), BranchSide.Left);
        sector.AddRange(arc);
        next.AddEdge(sector, Math.Max(nextReach, 0), 0, BranchSide.Right);
        sector.Add(next.Node);

        return [.. sector];
    }

    // The road between two nodes and the corner that each of the two roads makes with it, as at any other node. So a road
    // keeps its corner whatever the other one does.
    private static void AddBetweenNodes(
        List<Mm2[]> paths, BranchAxis axis, BranchAxis next, JunctionShape shape, int halfWidthMm)
    {
        var (way, back) = RoadBetween(axis.Node, next.Node, halfWidthMm);
        paths.Add([.. BandOf(way, way.Length), next.Node]);
        var (own, other) = CornersWith(way, back, axis, next, shape);
        AddRounded(paths, axis, Stretched(way, other.Tangent - other.Reach), own);
        AddRounded(paths, Stretched(back, own.Tangent - own.NextReach), next, other);
    }

    // From either end. It has no more length for a corner than there is from node to node.
    private static (BranchAxis Way, BranchAxis Back) RoadBetween(Mm2 from, Mm2 to, int halfWidthMm) => (
        new(from, new(0, to, 2 * halfWidthMm) { EndsLoose = true }),
        new(to, new(0, from, 2 * halfWidthMm) { EndsLoose = true }));

    private static (Corner Own, Corner Other) CornersWith(
        BranchAxis way, BranchAxis back, BranchAxis axis, BranchAxis next, JunctionShape shape) => (
        JunctionBuilder.Between(axis, way, shape, innerHalfWidthMm: 0) ?? default,
        JunctionBuilder.Between(back, next, shape, innerHalfWidthMm: 0) ?? default);

    // The road at the other end may leave the edge of this one past its node: up to there it has room for a corner.
    private static BranchAxis Stretched(BranchAxis road, Int128 byMm)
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

    private static void AddRounded(List<Mm2[]> paths, BranchAxis axis, BranchAxis next, Corner whole)
    {
        var corner = WithLessRounding(whole, axis, next);
        if (Int128.Max(corner.Tangent, corner.Reach) > 0 && corner.Reach <= axis.Length && corner.NextReach <= next.Length)
        {
            paths.Add(SectorOf(axis, next, corner));
        }
    }

    // An arc between the same two edges is smaller by as much as its tangents are shorter.
    private static Corner WithLessRounding(Corner corner, BranchAxis axis, BranchAxis next)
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
