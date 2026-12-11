using System;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// Earth too steep to hold becomes rock without changing its height (rule 5.3), on a square grid of
/// <paramref name="side"/> cells.
/// </summary>
internal sealed class RockMarking(int side, double maxSlopeDeg)
{
    /// <summary>Whether the form is rock from the start (rule 6).</summary>
    public static bool IsRock(ValleyForm form) => throw new NotImplementedException();

    /// <summary>The earth cells, pieces apart, with a neighbour farther in height than the slope allows.</summary>
    public bool[] Mark(int[] heights, ValleyForm[] forms, bool[] pieces) =>
        throw new NotImplementedException($"{side} {maxSlopeDeg}");
}
