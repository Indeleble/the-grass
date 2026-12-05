using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Resources;

public readonly record struct ResourceMass(Mass Whole, Ratio RemainderGrams)
{
    public static ResourceMass Of(ResourceDefinition resource, long quantity) => throw new NotImplementedException();
}
