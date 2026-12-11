using System;
using System.Collections.Generic;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The least rise, in units of height, from a cell to the one that drains into it.</summary>
internal readonly record struct DrainSteps(int Along, int Diagonal)
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    // One unit of height is 0.1 mm (ADR-0008 D2).
    private const double UnitsPerMetre = 10_000;

    // Rounded up and computed once, so the finishing only compares whole numbers (ADR-0009 D5).
    public static DrainSteps Of(double minSlopeDeg)
    {
        var radians = minSlopeDeg * Math.PI / 180;
        var rise = CellM * DetMath.Sin(radians) / DetMath.Cos(radians) * UnitsPerMetre;
        return new DrainSteps(Up(rise), Up(rise * DetMath.Sqrt(2)));
    }

    private static int Up(double units) => (int)DetMath.ToInt64Checked(Math.Ceiling(units));
}

/// <summary>
/// Fills the sinks of the ground (rule 5.2; ADR-0009 D5) on a square grid of <paramref name="side"/> cells.
/// Cells are taken in order of their final height, ties by index; a cell lower than the one that reaches it has
/// no other way out and is raised over it. Pieces are never raised.
/// </summary>
internal sealed class Drainage(int side, DrainSteps steps)
{
    // ADR-0009 D12: how often the cancellation is looked at.
    private const int CellsPerCheck = 1 << 16;

    /// <summary>Where the water may end up: the channel, the pond and the meanders.</summary>
    public static bool IsOutlet(ValleyForm form) => form
        is ValleyForm.Channel or ValleyForm.PondConnection or ValleyForm.Pond or ValleyForm.AbandonedMeander;

    /// <summary>Raises, in place, the ground that has no way down to an outlet.</summary>
    public void Fill(int[] heights, ValleyForm[] forms, bool[] pieces, CancellationToken cancellation)
    {
        var reached = new bool[heights.Length];
        var open = new PriorityQueue<int, long>(CellsPerCheck);
        for (var cell = 0; cell < heights.Length; cell++)
        {
            if (IsOutlet(forms[cell]))
            {
                reached[cell] = true;
                open.Enqueue(cell, Priority(heights[cell], cell));
            }
        }

        for (var taken = 0; open.TryDequeue(out var cell, out _); taken++)
        {
            if (taken % CellsPerCheck == 0)
            {
                cancellation.ThrowIfCancellationRequested();
            }

            Reach(cell, heights, pieces, reached, open);
        }
    }

    private static long Priority(int height, int cell) => ((long)height << 32) | (uint)cell;

    // Takes the neighbours not reached yet, raising over this cell those that lie under it.
    private void Reach(int cell, int[] heights, bool[] pieces, bool[] reached, PriorityQueue<int, long> open)
    {
        var (column, row) = (cell % side, cell / side);
        for (var r = Math.Max(row - 1, 0); r <= Math.Min(row + 1, side - 1); r++)
        {
            for (var c = Math.Max(column - 1, 0); c <= Math.Min(column + 1, side - 1); c++)
            {
                var next = (r * side) + c;
                if (reached[next])
                {
                    continue;
                }

                reached[next] = true;
                if (heights[next] < heights[cell] && !pieces[next])
                {
                    heights[next] = heights[cell] + (r != row && c != column ? steps.Diagonal : steps.Along);
                }

                open.Enqueue(next, Priority(heights[next], next));
            }
        }
    }
}
