using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

#pragma warning disable CA1822 // Signatures only: the bodies will read the pair.
public readonly record struct IntegerAngle
{
    internal int ScaledCosine => throw new NotImplementedException();

    internal int ScaledSine => throw new NotImplementedException();

    public static IntegerAngle FromDegrees(Ratio degrees) => throw new NotImplementedException();

    public int CompareBetween(Mm2 node, Mm2 first, Mm2 second) => throw new NotImplementedException();
}
#pragma warning restore CA1822
