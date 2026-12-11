using System;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The least rise, in units of height, from a cell to the one that drains into it.</summary>
internal readonly record struct DrainSteps(int Along, int Diagonal)
{
    public static DrainSteps Of(double minSlopeDeg) => throw new NotImplementedException();
}

/// <summary>
/// Fills the sinks of the ground (rule 5.2; ADR-0009 D5) on a square grid of <paramref name="side"/> cells.
/// </summary>
internal sealed class Drainage(int side, DrainSteps steps)
{
    public static bool IsOutlet(ValleyForm form) => throw new NotImplementedException();

    /// <summary>Raises, in place, the ground that has no way down to an outlet.</summary>
    public void Fill(int[] heights, ValleyForm[] forms, bool[] pieces, CancellationToken cancellation) =>
        throw new NotImplementedException($"{side} {steps}");
}
