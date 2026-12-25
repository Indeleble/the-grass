using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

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

    /// <summary>Adds the chunks along the whole axis of every section that follows the terrain and comes within
    /// <paramref name="marginMm"/> of the axis of a stroke: joining it rebuilds its profile from end to end.
    /// </summary>
    public static void AddJoined(
        SortedSet<int> chunks, GridShape shape, PublishedRoadNetwork network, ReadOnlySpan<Mm2> stroke, int marginMm)
    {
        var joined = new SortedSet<long>();
        // A crossing between two samples is no farther than half a part from one of them.
        var reach = (PartOf(shape) / 2) + 1 + marginMm;
        for (var index = 0; index < stroke.Length; index++)
        {
            foreach (var sample in PartsOf(shape, stroke[Math.Max(0, index - 1)], stroke[index]))
            {
                AddNear(joined, network, sample, reach);
            }
        }

        foreach (var section in joined)
        {
            var axis = network.Axis(section).Span;
            // The heights of the profile are read on the axis itself: the margin of the region holds the cell beside it.
            for (var index = 1; index < axis.Length; index++)
            {
                AddAlong(chunks, shape, axis[index - 1], axis[index], reachMm: 0);
            }
        }
    }

    private static void AddNear(SortedSet<long> joined, PublishedRoadNetwork network, Mm2 at, int reachMm)
    {
        var near = network.SectionsNear(new(at.X - reachMm, at.Z - reachMm), new(at.X + reachMm, at.Z + reachMm));
        foreach (var id in near)
        {
            var axis = network.Axis(id);
            if ((RoadProfileMode)network.Section(id).ProfileMode == RoadProfileMode.FollowTerrain && axis.Length > 1
                && AxisQueries.ClosestPointOnAxis(at, [new AxisCandidate(id, axis)], reachMm) is not null)
            {
                joined.Add(id);
            }
        }
    }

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
