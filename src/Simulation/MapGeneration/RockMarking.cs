using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// Earth too steep to hold becomes rock without changing its height (rule 5.3), on a square grid of
/// <paramref name="side"/> cells.
/// </summary>
internal sealed class RockMarking(int side, double maxSlopeDeg)
{
    // The most two neighbours may differ, side by side and across a corner, in units of 0.1 mm.
    private readonly int _along = MostRise(maxSlopeDeg, 1);
    private readonly int _diagonal = MostRise(maxSlopeDeg, DetMath.Sqrt(2));

    /// <summary>Whether the form is rock from the start (rule 6).</summary>
    public static bool IsRock(ValleyForm form) => form is ValleyForm.Plateau or ValleyForm.Outcrop;

    /// <summary>The earth cells, pieces apart, with a neighbour farther in height than the slope allows.</summary>
    public bool[] Mark(int[] heights, ValleyForm[] forms, bool[] pieces)
    {
        var rock = new bool[heights.Length];
        for (var cell = 0; cell < heights.Length; cell++)
        {
            rock[cell] = !pieces[cell] && !IsRock(forms[cell]) && IsSteep(heights, cell);
        }

        return rock;
    }

    private static int MostRise(double slopeDeg, double cellsApart)
    {
        const double UnitsPerMetre = 10_000;
        var radians = slopeDeg * Math.PI / 180;
        var rise = GridResolve.CellSizeMm / 1000.0 * cellsApart * DetMath.Sin(radians) / DetMath.Cos(radians);
        return (int)DetMath.ToInt64Checked(Math.Floor(rise * UnitsPerMetre));
    }

    private bool IsSteep(int[] heights, int cell)
    {
        var (column, row) = (cell % side, cell / side);
        for (var r = Math.Max(row - 1, 0); r <= Math.Min(row + 1, side - 1); r++)
        {
            for (var c = Math.Max(column - 1, 0); c <= Math.Min(column + 1, side - 1); c++)
            {
                var most = r != row && c != column ? _diagonal : _along;
                if (Math.Abs(heights[(r * side) + c] - heights[cell]) > most)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
