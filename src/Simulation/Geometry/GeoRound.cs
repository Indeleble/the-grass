using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The only way from a derived <see cref="double"/> back to the integer grid (ADR-0016 D2).</summary>
/// <remarks>Internal because no double may cross a public interface of the geometry.</remarks>
internal static class GeoRound
{
    /// <summary>
    /// Rounds a value, already in the target unit, to the nearest integer, with ties away from zero.
    /// NaN, infinities and results outside <see cref="int"/> throw.
    /// </summary>
    public static int ToInt32(double value)
    {
        var rounded = Math.Round(value, MidpointRounding.AwayFromZero);

        // A negated range test, so that NaN, which fails every comparison, is rejected too.
        if (!(rounded >= int.MinValue && rounded <= int.MaxValue))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "The rounded value must fit in an int.");
        }

        return (int)rounded;
    }
}
