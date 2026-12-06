using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The age of a settler, a function of the counter that is never stored (ciclo-de-vida, F1).</summary>
public static class SettlerAge
{
    /// <summary>Age in years at <paramref name="counter"/> natural days; a birth after it is an input error.</summary>
    public static Ratio YearsAt(Ratio counter, Ratio birthCounter) => throw new NotImplementedException();
}
