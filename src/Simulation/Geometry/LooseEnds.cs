using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// A junction with roads that end loose before their corners do (stories herramientas-de-trazado 079b-4 and 079b-6). The
/// platform takes them whole: it is the outline of the bands of all of them, of the start of the roads that go on and of
/// the corners that fit between them, however many there are.
/// </summary>
internal static class LooseEnds
{
    public static JunctionDraft? Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        reason = JunctionLimits.AngleReason;
        if (JunctionBuilder.CornersOf(ring, new bool[ring.Length], shape, innerHalfWidthMm) is not { } corners)
        {
            return null;
        }

        while (true)
        {
            var strips = Array.FindAll(ring, axis => !axis.IsTakenWhole);
            var onTop = SideBySideRoads.OnTopOf(strips, shape.ToleranceMm);
            var stripCorners = strips.Length < 2
                ? new Corner[strips.Length]
                : JunctionBuilder.CornersOf(strips, onTop, shape, innerHalfWidthMm);
            if (stripCorners is null)
            {
                return null;
            }

            var covered = CoveredBy(ring, corners, innerHalfWidthMm);
            var cuts = CutsOf(strips, stripCorners, covered, shape.ToleranceMm);
            SideBySideRoads.LevelCuts(strips, onTop, cuts);

            var tooShort = Array.FindAll(strips, axis => cuts[Array.IndexOf(strips, axis)] >= axis.Length);
            if (tooShort.Length == 0)
            {
                reason = null;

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
                paths.Add(SectorOf(draft.Ring[i], draft.Ring[next], corner));
            }
        }

        return PlatformOutline.Around(paths);
    }

    // Two corners of one road may round to reaches a millimetre apart, and a corner that ends so close to the cut takes the
    // place of the start of the strip in the outline: it ends on the cut instead.
    private static Corner LevelWithCuts(Corner corner, (long Own, long Next) cuts, int toleranceMm) => corner with
    {
        Reach = cuts.Own - corner.Reach <= toleranceMm ? cuts.Own : corner.Reach,
        NextReach = cuts.Next - corner.NextReach <= toleranceMm ? cuts.Next : corner.NextReach,
    };

    // What the platform takes because of the loose roads: their bands, the corners beside them, as rounded as they fit,
    // and the road between the nodes of a fused junction.
    private static List<Mm2[]> CoveredBy(BranchAxis[] ring, Corner[] corners, int innerHalfWidthMm)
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
            if ((ring[i].IsTakenWhole || next.IsTakenWhole) && corner.Reach <= ring[i].Length && corner.NextReach <= next.Length)
            {
                paths.Add(SectorOf(ring[i], next, corner));
            }

            if (ring[i].Node != next.Node)
            {
                paths.Add(BetweenNodes(ring[i].Node, next.Node, innerHalfWidthMm));
            }
        }

        return paths;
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

    // How far along the road any of the paths gets on it: at one of their vertices or where they cross one of its edges.
    private static long FarthestOn(BranchAxis road, List<Mm2[]> paths, int marginMm)
    {
        var sides = new List<Mm2>[] { [], [] };
        road.AddEdge(sides[0], 0, road.Length, BranchSide.Right);
        road.AddEdge(sides[1], 0, road.Length, BranchSide.Left);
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
        var sector = new List<Mm2> { axis.Node };
        var (reach, nextReach) = ((long)corner.Reach, (long)corner.NextReach);
        axis.AddEdge(sector, 0, reach, BranchSide.Left);
        sector.AddRange(JunctionBuilder.Arc(
            axis.PointAt(reach, BranchSide.Left), next.PointAt(nextReach, BranchSide.Right), corner.SagittaMm));
        next.AddEdge(sector, nextReach, 0, BranchSide.Right);
        sector.Add(next.Node);

        return [.. sector];
    }

    private static Mm2[] BetweenNodes(Mm2 from, Mm2 to, int halfWidthMm)
    {
        var road = new BranchAxis(from, new(0, to, 2 * halfWidthMm));

        return [.. BandOf(road, road.Length), to];
    }

    // An arc between the same two edges is smaller by as much as its tangents are shorter.
    private static Corner WithLessRounding(Corner corner, BranchAxis axis, BranchAxis next)
    {
        var over = Int128.Max(
            axis.EndsLoose ? corner.Reach - axis.Length : 0, next.EndsLoose ? corner.NextReach - next.Length : 0);
        var back = Int128.Clamp(over, 0, corner.Tangent);
        if (back == 0)
        {
            return corner;
        }

        var left = corner.Tangent - back;

        return new(corner.Reach - back, corner.NextReach - back, (int)(corner.SagittaMm * left / corner.Tangent), left);
    }
}
