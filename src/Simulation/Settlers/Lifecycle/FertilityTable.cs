using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Fertility at an age: linear interpolation of a table, zero outside it (ciclo-de-vida, F6).</summary>
public static class FertilityTable
{
    public static Ratio At(IReadOnlyList<AgePoint> points, Ratio ageYears) => throw new NotImplementedException();
}
