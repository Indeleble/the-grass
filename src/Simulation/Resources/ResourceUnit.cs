using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Resources;

public enum ResourceUnit
{
    CubicMetre = 1,
    Kilogram = 2,
    Litre = 3,
    Piece = 4,
}

public static class ResourceUnits
{
    public static ResourceUnit Parse(string text) => throw new NotImplementedException();

    public static long MinimumUnitsPerUnit(this ResourceUnit unit) => throw new NotImplementedException();

    public static long ToMinimumUnits(this ResourceUnit unit, Ratio amount) => throw new NotImplementedException();
}
