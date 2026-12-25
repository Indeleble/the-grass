using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>How a plan joins roads.</summary>
/// <param name="MarginMm">How close an axis has to come to a stroke for the plan to join it.</param>
/// <param name="JunctionMm">What to declare around a sample of a stroke near a junction.</param>
/// <param name="FusingMm">How far apart two junctions joined by a road may fuse into one.</param>
/// <param name="SpansPlaces">Whether they may fuse farther apart than their drawn cores, as only a mod makes them:
/// the platform then spans ground that is beside neither of them.</param>
internal readonly record struct JoinReach(int MarginMm, int JunctionMm, int FusingMm, bool SpansPlaces);

/// <summary>The chunks a tool declares around what the player drew, so that its capture holds all a query reads.</summary>
internal static class ChunkBoxes
{
    /// <summary>Adds the chunks around the segment between two points. It is cut into parts, so that a long diagonal
    /// does not take the whole box between its ends.</summary>
    public static void AddAlong(SortedSet<int> chunks, GridShape shape, Mm2 from, Mm2 to, int reachMm)
    {
        var start = from;
        foreach (var end in PartsOf(shape, from, to))
        {
            Add(chunks, shape, start, end, reachMm);
            start = end;
        }
    }

    /// <summary>Adds what the junctions of some strokes make a query read, with the network and between
    /// themselves: the ground around each place where they may join and around the junctions that may fuse with it,
    /// and the whole axis of every joined section that follows the terrain, as joining it rebuilds its profile from
    /// end to end.</summary>
    public static void AddJoined(
        SortedSet<int> chunks, GridShape shape, PublishedRoadNetwork? network, IReadOnlyList<Mm2[]> strokes,
        JoinReach reach)
    {
        var joined = new SortedSet<long>();
        var fusable = new SortedSet<long>();
        var places = new List<Mm2>();
        var search = SearchReach(shape, reach.MarginMm);
        for (var stroke = 0; stroke < strokes.Count; stroke++)
        {
            var axis = strokes[stroke];
            for (var index = 0; index < axis.Length; index++)
            {
                foreach (var sample in PartsOf(shape, axis[Math.Max(0, index - 1)], axis[index]))
                {
                    var nearRoad = network is not null
                        && JoinsRoad((joined, fusable), network, sample, (search, reach.FusingMm));
                    if (nearRoad || IsNearAnother(strokes, stroke, sample, search))
                    {
                        Add(chunks, shape, sample, sample, reach.JunctionMm);
                        places.Add(sample);
                    }
                }
            }
        }

        foreach (var section in joined)
        {
            var axis = network!.Axis(section).Span;
            // The heights of the profile are read on the axis itself: the margin of the region holds the cell beside it.
            for (var index = 1; index < axis.Length; index++)
            {
                AddAlong(chunks, shape, axis[index - 1], axis[index], reachMm: 0);
            }
        }

        AddFused(chunks, shape, network, fusable, (reach, places));
        if (reach.SpansPlaces)
        {
            AddSpan(chunks, shape, places, reach);
        }
    }

    // A corner between two fused nodes may lie behind them, as far as they are apart and the tangent more: the box
    // of every place where a junction may be is widened by that on all sides. Coarse on purpose; only mods pay it.
    private static void AddSpan(SortedSet<int> chunks, GridShape shape, List<Mm2> places, JoinReach reach)
    {
        if (places.Count == 0)
        {
            return;
        }

        var (min, max) = (places[0], places[0]);
        foreach (var at in places)
        {
            min = new(Math.Min(min.X, at.X), Math.Min(min.Z, at.Z));
            max = new(Math.Max(max.X, at.X), Math.Max(max.Z, at.Z));
        }

        // The ends of a chain are farther apart than one fusion, but never than the box is wide and deep.
        var apart = Math.Max(reach.FusingMm, ((long)max.X - min.X) + ((long)max.Z - min.Z));
        // Clamped so that no distance of a mod overflows the box.
        var mapMm = (long)Math.Max(shape.ChunksX, shape.ChunksZ) * shape.ChunkSideCells * GridResolve.CellSizeMm;

        Add(chunks, shape, min, max, (int)Math.Min(reach.JunctionMm + apart, mapMm));
    }

    private static bool JoinsRoad(
        (SortedSet<long> Sections, SortedSet<long> Fusable) found, PublishedRoadNetwork network, Mm2 sample,
        (int SearchMm, int FusingMm) reach)
    {
        if (!AddNear(found.Sections, network, sample, reach.SearchMm))
        {
            return false;
        }

        AddFusable(found.Fusable, network, sample, reach.SearchMm, reach.FusingMm);
        return true;
    }

    // The nodes a junction made at the sample may fuse with directly: those the plan may reach, and the junctions
    // close enough to it.
    private static void AddFusable(
        SortedSet<long> fusable, PublishedRoadNetwork network, Mm2 sample, int searchMm, int fusingMm)
    {
        var window = searchMm + fusingMm;
        var near = network.SectionsNear(new(sample.X - window, sample.Z - window), new(sample.X + window, sample.Z + window));
        foreach (var id in near)
        {
            var section = network.Section(id);
            foreach (var node in (ReadOnlySpan<long>)[section.Start, section.End])
            {
                var at = network.Node(node).Position;
                if (IsInBox(at, sample, searchMm)
                    || (IsInBox(at, sample, window) && IsJunction(network, node)))
                {
                    fusable.Add(node);
                }
            }
        }
    }

    // A fusion runs on from junction to junction, and its platform is asked for whole.
    // With no network there is nothing fusable, so it is never read.
    private static void AddFused(
        SortedSet<int> chunks, GridShape shape, PublishedRoadNetwork? network, SortedSet<long> fusable,
        (JoinReach Reach, List<Mm2> Places) join)
    {
        var (reach, places) = join;
        var pending = new Queue<long>(fusable);
        while (pending.TryDequeue(out var node))
        {
            var at = network!.Node(node).Position;
            Add(chunks, shape, at, at, reach.JunctionMm);
            places.Add(at);
            foreach (var id in SectionsAt(network, node))
            {
                var section = network.Section(id);
                var other = section.Start == node ? section.End : section.Start;
                if (IsInBox(network.Node(other).Position, at, reach.FusingMm)
                    && IsJunction(network, other) && fusable.Add(other))
                {
                    pending.Enqueue(other);
                }
            }
        }
    }

    // Only a node of three roads or more fuses without the plan adding to it.
    private static bool IsJunction(PublishedRoadNetwork network, long node) => SectionsAt(network, node).Count >= 3;

    private static List<long> SectionsAt(PublishedRoadNetwork network, long node)
    {
        var at = network.Node(node).Position;
        var sections = new List<long>();
        foreach (var id in network.SectionsNear(at, at))
        {
            var section = network.Section(id);
            if (section.Start == node || section.End == node)
            {
                sections.Add(id);
            }
        }

        return sections;
    }

    private static bool IsInBox(Mm2 at, Mm2 centre, int reachMm) =>
        Math.Abs((long)at.X - centre.X) <= reachMm && Math.Abs((long)at.Z - centre.Z) <= reachMm;

    /// <returns>How far from a sample of a stroke something can be that it joins within
    /// <paramref name="marginMm"/> of its axis.</returns>
    // Samples are up to a part apart on each axis, so a crossing is within half its diagonal: under 3/4 of a part.
    public static int SearchReach(GridShape shape, int marginMm) => (PartOf(shape) * 3 / 4) + 1 + marginMm;

    /// <returns>The farthest apart the distances of data/ fuse two junctions, whatever their widths.</returns>
    public static int FusingDistanceOfData(JunctionLimits limits)
    {
        var distance = limits.MinNodeSpacingMm;
        foreach (var point in limits.MinDistance.Points)
        {
            distance = Math.Max(distance, point.DistanceMm);
        }

        return distance;
    }

    /// <returns>How far from its node the platform of a buildable junction may reach.</returns>
    public static int PlatformReach(IRoadRulesReader rules)
    {
        var angles = rules.JunctionLimits.Angles;
        var halfWidth = (rules.MaxRoadWidthMm + 1) / 2;
        var cornerHalfWidths = Math.Max(Cotangent(angles.Minimum), Cotangent(angles.NarrowRoadMinimum));

        // The corner of the sharpest angle, its rounding and the half width beside the branch.
        return ((cornerHalfWidths + 1) * halfWidth) + rules.JunctionShape.MaxTangentMm;
    }

    // The cotangent of half the angle, rounded up: a corner reaches that many half widths along its edges.
    private static int Cotangent(IntegerAngle angle)
    {
        // Technical value: long enough for the two ways to be told apart on the grid.
        const int Across = 1_000;
        var cotangent = 1;
        while (angle.CompareBetween(
            default, new(cotangent * Across, Across), new(cotangent * Across, -Across)) > 0)
        {
            cotangent++;
        }

        return cotangent;
    }

    private static bool AddNear(SortedSet<long> joined, PublishedRoadNetwork network, Mm2 at, int reachMm)
    {
        var found = false;
        var near = network.SectionsNear(new(at.X - reachMm, at.Z - reachMm), new(at.X + reachMm, at.Z + reachMm));
        foreach (var id in near)
        {
            var axis = network.Axis(id);
            if (axis.Length > 1 && IsWithin(at, axis, reachMm))
            {
                found = true;
                if ((RoadProfileMode)network.Section(id).ProfileMode == RoadProfileMode.FollowTerrain)
                {
                    joined.Add(id);
                }
            }
        }

        return found;
    }

    private static bool IsNearAnother(IReadOnlyList<Mm2[]> strokes, int own, Mm2 at, int reachMm)
    {
        for (var other = 0; other < strokes.Count; other++)
        {
            if (other != own && strokes[other].Length > 1 && IsWithin(at, strokes[other], reachMm))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWithin(Mm2 at, ReadOnlyMemory<Mm2> axis, int reachMm) =>
        AxisQueries.ClosestPointOnAxis(at, [new AxisCandidate(0, axis)], reachMm) is not null;

    // The ends of the parts of a segment, none longer than half a chunk; the last one is its end.
    private static IEnumerable<Mm2> PartsOf(GridShape shape, Mm2 from, Mm2 to)
    {
        var length = Math.Max(Math.Abs((long)to.X - from.X), Math.Abs((long)to.Z - from.Z));
        var parts = (int)Math.Max(1, (length + PartOf(shape) - 1) / PartOf(shape));
        for (var part = 1; part <= parts; part++)
        {
            yield return new Mm2(
                (int)(from.X + ((long)(to.X - from.X) * part / parts)),
                (int)(from.Z + ((long)(to.Z - from.Z) * part / parts)));
        }
    }

    private static int PartOf(GridShape shape) => Math.Max(1, shape.ChunkSideCells * GridResolve.CellSizeMm / 2);

    /// <summary>Adds the chunks of the box between two points, widened by <paramref name="reachMm"/> and clamped to the
    /// map.</summary>
    public static void Add(SortedSet<int> chunks, GridShape shape, Mm2 one, Mm2 other, int reachMm)
    {
        var side = shape.ChunkSideCells * GridResolve.CellSizeMm;
        var (firstX, lastX) = Span(Math.Min(one.X, other.X), Math.Max(one.X, other.X), shape.ChunksX);
        var (firstZ, lastZ) = Span(Math.Min(one.Z, other.Z), Math.Max(one.Z, other.Z), shape.ChunksZ);
        for (var z = firstZ; z <= lastZ; z++)
        {
            for (var x = firstX; x <= lastX; x++)
            {
                chunks.Add((z * shape.ChunksX) + x);
            }
        }

        (int First, int Last) Span(int min, int max, int count) =>
            (Math.Clamp((min - reachMm) / side, 0, count - 1), Math.Clamp((max + reachMm) / side, 0, count - 1));
    }
}
