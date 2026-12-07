using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Routing;

/// <summary>The cost of one step in one direction of travel, in whole milliseconds of world time (ADR-0014 D2).</summary>
/// <remarks>Whether the step can be taken at all is not decided here.</remarks>
public sealed class StepCost
{
    /// <summary>The Q10 value that leaves a cost unchanged.</summary>
    public const int NeutralQ10 = 1 << 10;

    private const int MillisecondsPerSecond = 1000;

    private readonly ToblerTable _tobler;
    private readonly int _baseSpeedMmPerSecond;

    /// <exception cref="ArgumentOutOfRangeException">The base speed is not positive.</exception>
    public StepCost(ToblerTable tobler, int baseSpeedMmPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(baseSpeedMmPerSecond);

        _tobler = tobler;
        _baseSpeedMmPerSecond = baseSpeedMmPerSecond;
    }

    /// <summary>
    /// Length x slowness x inverse Tobler factor / base speed, rounded to the nearest millisecond, halves up, once
    /// and at the end.
    /// </summary>
    /// <param name="direction">The step taken.</param>
    /// <param name="slownessQ10">The slowness of the destination cell.</param>
    /// <param name="slopePermille">The slope in the direction of travel, positive uphill.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The slowness is not positive or the slope is outside the table.
    /// </exception>
    public long Milliseconds(StepDirection direction, int slownessQ10, int slopePermille)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(slownessQ10);

        // 128 bits: the product of the largest inputs does not fit in 64, although the result does.
        var dividend = (Int128)StepGeometry.LengthMm(direction)
            * slownessQ10
            * _tobler.InverseQ10(slopePermille)
            * MillisecondsPerSecond;
        var divisor = (Int128)_baseSpeedMmPerSecond * NeutralQ10 * NeutralQ10;

        return (long)((dividend + (divisor / 2)) / divisor);
    }
}
