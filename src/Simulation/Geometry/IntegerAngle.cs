using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// An angle of data/ as a pair of integers, its scaled cosine and sine, so that comparing with it needs no
/// transcendental (ADR-0016 D2). Convert once, when loading.
/// </summary>
public readonly record struct IntegerAngle
{
    // Technical value, not balance. Fine enough to tell apart far less than a hundredth of a degree, and
    // coarse enough that the last bits of DetMath round away: 45, 90 and 135 degrees come out exact.
    private const int Scale = 1 << 30;

    // Universal constant.
    private const int HalfTurnDegrees = 180;

    private IntegerAngle(int scaledCosine, int scaledSine)
    {
        ScaledCosine = scaledCosine;
        ScaledSine = scaledSine;
    }

    internal int ScaledCosine { get; }

    // Positive for every converted angle, so zero marks the default value of the struct.
    internal int ScaledSine { get; }

    /// <summary>Converts an angle strictly between 0 and 180 degrees.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The angle is outside (0, 180).</exception>
    public static IntegerAngle FromDegrees(Ratio degrees)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(degrees.Numerator, nameof(degrees));
        if (degrees.Numerator >= (Int128)degrees.Denominator * HalfTurnDegrees)
        {
            throw new ArgumentOutOfRangeException(
                nameof(degrees), degrees, "The angle must be less than 180 degrees.");
        }

        var radians = (double)degrees.Numerator / degrees.Denominator * Math.PI / HalfTurnDegrees;

        // At the very ends of the range the sine rounds to zero, which would confuse parallel with opposite.
        return new(
            GeoRound.ToInt32(DetMath.Cos(radians) * Scale),
            Math.Max(GeoRound.ToInt32(DetMath.Sin(radians) * Scale), 1));
    }

    /// <summary>
    /// Compares the angle between two branches of a node, from 0 to 180 degrees whichever comes first, with
    /// this one: -1 if narrower, 0 if equal and +1 if wider.
    /// </summary>
    /// <exception cref="ArgumentException">A branch ends on the node.</exception>
    /// <exception cref="InvalidOperationException">The angle is the default value, never converted.</exception>
    public int CompareBetween(Mm2 node, Mm2 first, Mm2 second)
    {
        if (ScaledSine == 0)
        {
            throw new InvalidOperationException("The angle was never converted: use FromDegrees.");
        }

        Predicates.RequireDirection(node, first, nameof(first));
        Predicates.RequireDirection(node, second, nameof(second));

        var across = Math.Abs(Predicates.Cross(node, first, second));
        var along = Predicates.Dot(node, first, second);

        // Both angles lie within a half turn, where the cross product of their directions tells which is wider.
        return Int128.Sign(((Int128)across * ScaledCosine) - ((Int128)along * ScaledSine));
    }
}
