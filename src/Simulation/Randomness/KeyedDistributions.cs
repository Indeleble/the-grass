using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Real draws by key.</summary>
public static class KeyedDistributions
{
    public static double Unit(this KeyedRandom random, in RollKey key, uint index = 0) =>
        throw new NotImplementedException();

    public static double StandardNormal(this KeyedRandom random, in RollKey key, uint index = 0) =>
        throw new NotImplementedException();

    public static double Weibull(
        this KeyedRandom random, in RollKey key, double scale, double shape, uint index = 0) =>
        throw new NotImplementedException();

    public static bool UnitBelow(this KeyedRandom random, in RollKey key, double probability, uint index = 0) =>
        throw new NotImplementedException();
}
