using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>A point of a ring, as the polar coordinates drawn and the offset from the centre.</summary>
public readonly record struct RingOffset(double Angle, double Radius, double X, double Y);

/// <summary>Real draws from 64 random bits (ADR-0004 D8).</summary>
public static class Distributions
{
    /// <summary>A value in [0, 1).</summary>
    public static double Unit(ulong bits) => throw new NotImplementedException();

    /// <summary>A value in (0, 1).</summary>
    public static double OpenUnit(ulong bits) => throw new NotImplementedException();

    /// <summary>A standard normal value.</summary>
    public static double StandardNormal(ulong bits) => throw new NotImplementedException();

    /// <summary>A Weibull value.</summary>
    public static double Weibull(ulong bits, double scale, double shape) => throw new NotImplementedException();

    /// <summary>A point of a ring.</summary>
    public static RingOffset RingPoint(ulong angleBits, ulong radiusBits, double minRadius, double maxRadius) =>
        throw new NotImplementedException();
}
