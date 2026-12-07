using System;

namespace TheGrass.Simulation.Routing;

/// <summary>The inverse of the slope factor of Tobler's hiking function, in Q10 (ADR-0014 D2).</summary>
public sealed class ToblerTable
{
    public const int MinSlopePermille = -1000;
    public const int MaxSlopePermille = 1000;

    public int Count => throw new NotImplementedException();

    public int InverseQ10(int slopePermille) => throw new NotImplementedException();
}
