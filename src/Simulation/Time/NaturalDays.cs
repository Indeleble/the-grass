using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Time;

/// <summary>Natural days derived from the step counter (partida/tiempo, F2).</summary>
public static class NaturalDays
{
    /// <summary>Natural days elapsed after <paramref name="stepCount"/> steps since the start of the game.</summary>
    public static Ratio At(Calendar calendar, long stepCount) => throw new NotImplementedException();
}
