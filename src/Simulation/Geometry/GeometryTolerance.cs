using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>Conversion of the geometric tolerance of data/ to the integer grid (ADR-0016 D2).</summary>
public static class GeometryTolerance
{
    // Universal constant.
    private const int MillimetresPerMetre = 1_000;

    // The grid itself: positions are whole millimetres, so no smaller tolerance can be told apart.
    private const int GridStepMillimetres = 1;

    /// <summary>
    /// Rounds to the nearest millimetre, with ties away from zero, and never returns less than 1 mm.
    /// A tolerance that is not positive, or does not fit in <see cref="int"/> millimetres, throws.
    /// </summary>
    public static int MillimetresFromMetres(Ratio metres)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(metres.Numerator, nameof(metres));

        // Exact: adding half a denominator before the division rounds a positive fraction half up.
        Int128 twiceMillimetres = (Int128)metres.Numerator * MillimetresPerMetre * 2;
        var millimetres = (twiceMillimetres + metres.Denominator) / ((Int128)metres.Denominator * 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(millimetres, int.MaxValue, nameof(metres));

        return Math.Max((int)millimetres, GridStepMillimetres);
    }
}
