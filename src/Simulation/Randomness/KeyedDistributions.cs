using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Randomness;

/// <summary>
/// Real draws by key: each one applies <see cref="Distributions"/> (ADR-0004 D8) to roll
/// <c>index</c> of a key (ADR-0005), so it consumes that index and no other.
/// </summary>
public static class KeyedDistributions
{
    /// <summary>A value in [0, 1).</summary>
    public static double Unit(this KeyedRandom random, in RollKey key, uint index = 0) =>
        Distributions.Unit(random.Bits(key, index));

    /// <summary>A standard normal value.</summary>
    public static double StandardNormal(this KeyedRandom random, in RollKey key, uint index = 0) =>
        Distributions.StandardNormal(random.Bits(key, index));

    /// <summary>A Weibull value, in the domain of <see cref="Distributions.Weibull"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside the domain or the result overflows.</exception>
    public static double Weibull(
        this KeyedRandom random, in RollKey key, double scale, double shape, uint index = 0) =>
        Distributions.Weibull(random.Bits(key, index), scale, shape);

    /// <summary>
    /// True when <see cref="Unit"/> of the roll is below a probability computed at run time. A probability
    /// that comes from data is a fraction and is drawn with <see cref="KeyedRandom.Chance"/> instead.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The probability is not in [0, 1].</exception>
    public static bool UnitBelow(this KeyedRandom random, in RollKey key, double probability, uint index = 0)
    {
        if (!(probability >= 0.0 && probability <= 1.0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(probability), probability, "The probability must be in [0, 1].");
        }

        return random.Unit(key, index) < probability;
    }
}
