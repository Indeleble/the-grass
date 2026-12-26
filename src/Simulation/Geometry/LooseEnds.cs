using System;
using System.Collections.Generic;
using static TheGrass.Simulation.Geometry.LooseEndCorners;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// A junction of fused nodes, or with roads that end loose before their corners do (stories herramientas-de-trazado 079b-4
/// and 079b-6). The platform is the outline of all it takes together, whatever the angles and however many there are: the
/// loose roads whole, the start of the ones that go on, the corners that fit between them and the road between the nodes.
/// </summary>
internal static class LooseEnds
{
    private sealed record Round(
        BranchAxis[] Strips, bool[] OnTop, Corner[] Corners, long[] Cuts, List<Mm2[]> Covered);

    public static (JunctionDraft? Draft, string? Reason) Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm)
    {
        if (CornersOf(ring, new bool[ring.Length], shape, innerHalfWidthMm) is not { } corners)
        {
            return (null, JunctionLimits.AngleReason);
        }

        while (true)
        {
            if (RoundOf(ring, corners, shape, innerHalfWidthMm) is not { } round)
            {
                return (null, JunctionLimits.AngleReason);
            }

            var tooShort = Array.FindAll(
                round.Strips, axis => round.Cuts[Array.IndexOf(round.Strips, axis)] >= axis.Length);
            if (tooShort.Length == 0)
            {
                return (DraftOf(platformId, ring, round, shape.ToleranceMm), null);
            }

            if (!TakeWholeTheLoose(tooShort))
            {
                return (null, JunctionLimits.OverlapReason);
            }
        }
    }

    // Without them the corners of the rest may be others. False when none of the roads ends loose.
    private static bool TakeWholeTheLoose(BranchAxis[] roads)
    {
        var loose = Array.FindAll(roads, axis => axis.EndsLoose);
        foreach (var axis in loose)
        {
            axis.TakeWhole();
        }

        return loose.Length > 0;
    }

    // The strips that are left with those taken whole so far, or null when their corners cannot be drawn.
    private static Round? RoundOf(BranchAxis[] ring, Corner[] corners, JunctionShape shape, int innerHalfWidthMm)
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

        return new(strips, onTop, stripCorners, cuts, covered);
    }

    private static JunctionDraft DraftOf(long platformId, BranchAxis[] ring, Round round, int toleranceMm)
    {
        var (strips, onTop, stripCorners, cuts, covered) = round;
        DropThoseOverARoad(stripCorners, strips, onTop, ring);
        covered.AddRange(StartsOnTop(strips, onTop, cuts, toleranceMm));

        return new(platformId, strips, onTop, stripCorners, cuts, toleranceMm)
        {
            TakenWhole = Array.FindAll(ring, axis => axis.IsTakenWhole),
            Covered = covered,
        };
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
                AddBetweenNodes(paths, (ring[i], next), shape, innerHalfWidthMm);
            }
        }

        return paths;
    }

    // A road on top of another gives way to it along the border they share, also before the other one starts: there
    // the platform takes all of it. It ends short of the cut, off the start of the other strip.
    private static List<Mm2[]> StartsOnTop(BranchAxis[] strips, bool[] onTop, long[] cuts, int toleranceMm)
    {
        var clearance = SideBySideRoads.RoundingInTolerances * toleranceMm;
        var starts = new List<Mm2[]>();
        for (var i = 0; i < strips.Length; i++)
        {
            if ((onTop[i] || onTop[(i + strips.Length - 1) % strips.Length]) && cuts[i] > clearance)
            {
                starts.Add(BandOf(strips[i], cuts[i] - clearance));
            }
        }

        return starts;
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
        var sides = SidesOf(road);
        long farthest = 0;
        foreach (var path in paths)
        {
            for (var i = 0; i < path.Length; i++)
            {
                var segment = (path[i], path[(i + 1) % path.Length]);
                farthest = Math.Max(farthest, FarthestOfSegment(road, sides, segment, marginMm));
            }
        }

        return farthest;
    }

    // Both edges of the road, from its node, and its end.
    private static List<Mm2>[] SidesOf(BranchAxis road)
    {
        var sides = new List<Mm2>[] { [], [], [] };
        road.AddEdge(sides[0], 0, road.Length, BranchSide.Right);
        road.AddEdge(sides[1], 0, road.Length, BranchSide.Left);
        sides[2].AddRange([road.PointAt(road.Length, BranchSide.Right), road.PointAt(road.Length, BranchSide.Left)]);

        return sides;
    }

    // The same for one segment of a path: its start, what runs beside it and what crosses it.
    private static long FarthestOfSegment(BranchAxis road, List<Mm2>[] sides, (Mm2 From, Mm2 To) segment, int marginMm)
    {
        var (from, to) = segment;
        var farthest = road.Covers(from, marginMm) ? road.DistanceAlong(from) : 0;
        foreach (var side in sides)
        {
            for (var k = 1; k < side.Count; k++)
            {
                if (k < side.Count - 1 && IsBeside(side[k], from, to, marginMm))
                {
                    farthest = Math.Max(farthest, road.DistanceAlong(side[k]));
                }

                if (PlatformOutline.CrossingOf(segment, (side[k - 1], side[k])) is { } crossing)
                {
                    farthest = Math.Max(farthest, road.DistanceAlong(crossing));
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
        List<Mm2[]> paths, (BranchAxis Axis, BranchAxis Next) roads, JunctionShape shape, int halfWidthMm)
    {
        var (axis, next) = roads;
        var between = RoadBetween(axis.Node, next.Node, halfWidthMm);
        var (way, back) = between;
        paths.Add([.. BandOf(way, way.Length), next.Node]);
        var (own, other) = CornersWith(between, axis, next, shape);
        AddRounded(paths, axis, Stretched(way, other.Tangent - other.Reach), own);
        AddRounded(paths, Stretched(back, own.Tangent - own.NextReach), next, other);
    }

    private static void AddRounded(List<Mm2[]> paths, BranchAxis axis, BranchAxis next, Corner whole)
    {
        var corner = WithLessRounding(whole, axis, next);
        if (Int128.Max(corner.Tangent, corner.Reach) > 0 && corner.Reach <= axis.Length && corner.NextReach <= next.Length)
        {
            paths.Add(SectorOf(axis, next, corner));
        }
    }
}
