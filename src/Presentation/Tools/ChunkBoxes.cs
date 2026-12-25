using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>The chunks a tool declares around what the player drew, so that its capture holds all a query reads.</summary>
internal static class ChunkBoxes
{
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
