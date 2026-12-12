using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The depth at which the channel carries a flow in steady uniform regime (Manning, rectangular section). The
/// whole river is one reach: its width is its area over its length, and its slope its fall over that length.
/// </summary>
internal static class ChannelSteadyDepth
{
    private const double CellSideMetres = GridResolve.CellSizeMm / 1000.0;

    private const double MetresPerElevationUnit = 0.0001;

    // Steps of the path along the channel, in thousandths of the side of a cell: 1 and the square root of 2.
    private const int StraightStep = 1000;
    private const int DiagonalStep = 1414;

    // Halvings of the search: far below the unit of water whatever the depth.
    private const int Halvings = 40;

    /// <summary>The regime depth in metres; 0 on a channel that does not fall.</summary>
    /// <exception cref="ArgumentException">No path along the channel from the exits to the entries.</exception>
    public static double Metres(SettlingValley valley, SettlingRiver river)
    {
        var fallMetres = (MeanBed(valley, valley.Entries) - MeanBed(valley, valley.Exits)) * MetresPerElevationUnit;
        var betweenEnds = PathMetres(valley);
        if (fallMetres <= 0 || betweenEnds <= 0)
        {
            return 0;
        }

        // The path joins the middle of its two end cells; the reach also has half a cell beyond each.
        var width = valley.Channel.Count * CellSideMetres * CellSideMetres / (betweenEnds + CellSideMetres);
        var conveyance = SurfaceFlux.ToDouble(river.InflowM3PerS) * SurfaceFlux.ToDouble(river.ManningN)
            / DetMath.Sqrt(fallMetres / betweenEnds);

        return DepthCarrying(width, conveyance);
    }

    private static double MeanBed(SettlingValley valley, IReadOnlyList<CellIndex> cells) =>
        cells.Average(cell => (double)valley.Bed[cell.Value].Units);

    // Solves width * h * R^(2/3) = conveyance, which grows with h.
    private static double DepthCarrying(double width, double conveyance)
    {
        var high = 1.0;
        while (Conveyance(width, high) < conveyance)
        {
            high *= 2;
        }

        var low = 0.0;
        for (var i = 0; i < Halvings; i++)
        {
            var middle = 0.5 * (low + high);
            if (Conveyance(width, middle) < conveyance)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return high;
    }

    private static double Conveyance(double width, double depth)
    {
        var root = SurfaceFlux.CubeRoot(width * depth / (width + (2 * depth)));

        return width * depth * root * root;
    }

    // Dijkstra from all the exits at once over the channel, the eight neighbours of each cell; the mean of what it
    // takes to reach the entries.
    private static double PathMetres(SettlingValley valley)
    {
        var channel = valley.Channel.Select(cell => cell.Value).ToHashSet();
        var distances = new Dictionary<int, int>();
        var frontier = new PriorityQueue<int, int>();
        foreach (var exit in valley.Exits)
        {
            distances[exit.Value] = 0;
            frontier.Enqueue(exit.Value, 0);
        }

        while (frontier.TryDequeue(out var cell, out var distance))
        {
            if (distance > distances[cell])
            {
                continue;
            }

            foreach (var (next, step) in Around(valley.Shape, cell))
            {
                var through = distance + step;
                if (channel.Contains(next) && through < distances.GetValueOrDefault(next, int.MaxValue))
                {
                    distances[next] = through;
                    frontier.Enqueue(next, through);
                }
            }
        }

        if (valley.Entries.Any(entry => !distances.ContainsKey(entry.Value)))
        {
            throw new ArgumentException("The channel does not join its entries to its exits.", nameof(valley));
        }

        return valley.Entries.Average(entry => (double)distances[entry.Value]) / StraightStep * CellSideMetres;
    }

    private static IEnumerable<(int Cell, int Step)> Around(GridShape shape, int cell)
    {
        var column = cell % shape.WidthCells;
        var row = cell / shape.WidthCells;
        for (var z = Math.Max(row - 1, 0); z <= Math.Min(row + 1, shape.HeightCells - 1); z++)
        {
            for (var x = Math.Max(column - 1, 0); x <= Math.Min(column + 1, shape.WidthCells - 1); x++)
            {
                // The cell itself comes out too; no path through it is shorter than the one that reached it.
                yield return ((z * shape.WidthCells) + x, x == column || z == row ? StraightStep : DiagonalStep);
            }
        }
    }
}
