using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>A point of a ring: the angle and radius drawn, and the offset from the centre they give.</summary>
public readonly record struct RingOffset(double Angle, double Radius, double X, double Y);

/// <summary>
/// Real draws from 64 random bits (ADR-0004 D8), built on <see cref="DetMath"/> so that the same bits give the same
/// value on every run. Changing a single bit of any result raises <see cref="DetMath.Version"/> (ADR-0004 D11).
/// </summary>
public static class Distributions
{
    // The constants below are mathematics and the technical limits of this library, not design values.
    private const double TwoToMinus53 = 1.0 / 9007199254740992.0;

    // Below this shape some draws would leave the domain of Exp; no specification asks for less than 1.
    private const double MinWeibullShape = 1.0;

    // Algorithm AS 241 (Wichura, 1988), routine PPND16: where each rational approximation applies.
    private const double CentralHalfWidth = 0.425;
    private const double CentralSquare = 0.180625; // CentralHalfWidth squared
    private const double FarTail = 5.0; // in sqrt(-ln p)
    private const double NearTailShift = 1.6;

    // Coefficients of AS 241, highest degree first.
    private static ReadOnlySpan<double> CentralNumerator =>
    [
        2.5090809287301226727e+3, 3.3430575583588128105e+4, 6.7265770927008700853e+4, 4.5921953931549871457e+4,
        1.3731693765509461125e+4, 1.9715909503065514427e+3, 1.3314166789178437745e+2, 3.3871328727963666080e+0,
    ];

    private static ReadOnlySpan<double> CentralDenominator =>
    [
        5.2264952788528545610e+3, 2.8729085735721942674e+4, 3.9307895800092710610e+4, 2.1213794301586595867e+4,
        5.3941960214247511077e+3, 6.8718700749205790830e+2, 4.2313330701600911252e+1, 1.0,
    ];

    private static ReadOnlySpan<double> NearTailNumerator =>
    [
        7.74545014278341407640e-4, 2.27238449892691845833e-2, 2.41780725177450611770e-1, 1.27045825245236838258e+0,
        3.64784832476320460504e+0, 5.76949722146069140550e+0, 4.63033784615654529590e+0, 1.42343711074968357734e+0,
    ];

    private static ReadOnlySpan<double> NearTailDenominator =>
    [
        1.05075007164441684324e-9, 5.47593808499534494600e-4, 1.51986665636164571966e-2, 1.48103976427480074590e-1,
        6.89767334985100004550e-1, 1.67638483018380384940e+0, 2.05319162663775882187e+0, 1.0,
    ];

    private static ReadOnlySpan<double> FarTailNumerator =>
    [
        2.01033439929228813265e-7, 2.71155556874348757815e-5, 1.24266094738807843860e-3, 2.65321895265761230930e-2,
        2.96560571828504891230e-1, 1.78482653991729133580e+0, 5.46378491116411436990e+0, 6.65790464350110377720e+0,
    ];

    private static ReadOnlySpan<double> FarTailDenominator =>
    [
        2.04426310338993978564e-15, 1.42151175831644588870e-7, 1.84631831751005468180e-5, 7.86869131145613259100e-4,
        1.48753612908506148525e-2, 1.36929880922735805310e-1, 5.99832206555887937690e-1, 1.0,
    ];

    /// <summary>A value in [0, 1): the high 53 bits times 2^-53.</summary>
    public static double Unit(ulong bits) => (bits >> 11) * TwoToMinus53;

    /// <summary>A value in (0, 1): an odd multiple of 2^-53 from the high 52 bits, for what takes logarithms.</summary>
    public static double OpenUnit(ulong bits) => ((2 * (bits >> 12)) + 1) * TwoToMinus53;

    /// <summary>A standard normal value by the inverse of its distribution over <see cref="OpenUnit"/>.</summary>
    public static double StandardNormal(ulong bits)
    {
        double probability = OpenUnit(bits);
        double q = probability - 0.5;
        if (Math.Abs(q) <= CentralHalfWidth)
        {
            return q * Rational(CentralNumerator, CentralDenominator, CentralSquare - (q * q));
        }

        // 1 - probability is exact above one half, so both tails are computed alike.
        double tail = q < 0.0 ? probability : 1.0 - probability;
        double r = DetMath.Sqrt(-DetMath.Log(tail));
        double magnitude = r <= FarTail
            ? Rational(NearTailNumerator, NearTailDenominator, r - NearTailShift)
            : Rational(FarTailNumerator, FarTailDenominator, r - FarTail);

        return q < 0.0 ? -magnitude : magnitude;
    }

    /// <summary>
    /// A Weibull value, <c>scale * Exp(Log(-Log(u)) / shape)</c> with u from <see cref="OpenUnit"/>, for a finite
    /// scale above 0 and a finite shape of at least 1.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside the domain or the result overflows.</exception>
    public static double Weibull(ulong bits, double scale, double shape)
    {
        if (!(scale > 0.0 && double.IsFinite(scale)))
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "The scale must be finite and above 0.");
        }

        if (!(shape >= MinWeibullShape && double.IsFinite(shape)))
        {
            throw new ArgumentOutOfRangeException(nameof(shape), shape, "The shape must be finite and at least 1.");
        }

        double value = scale * DetMath.Exp(DetMath.Log(-DetMath.Log(OpenUnit(bits))) / shape);
        if (double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "The Weibull value overflows.");
        }

        return value;
    }

    /// <summary>
    /// A point spread evenly over the area of the ring between two radii, with 0 &lt;= minRadius &lt; maxRadius and a
    /// finite square of maxRadius (ocio F3).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The radii are outside the domain.</exception>
    public static RingOffset RingPoint(ulong angleBits, ulong radiusBits, double minRadius, double maxRadius)
    {
        if (!(minRadius >= 0.0 && minRadius < maxRadius))
        {
            throw new ArgumentOutOfRangeException(
                nameof(minRadius), minRadius, "The inner radius must be at least 0 and below the outer one.");
        }

        if (!double.IsFinite(maxRadius * maxRadius))
        {
            throw new ArgumentOutOfRangeException(nameof(maxRadius), maxRadius, "The outer radius is too large.");
        }

        double angle = DetMath.TwoPi * Unit(angleBits);
        double minSquare = minRadius * minRadius;
        double square = minSquare + (Unit(radiusBits) * ((maxRadius * maxRadius) - minSquare));
        // Rounding of the sum must not carry the radius past the outer one.
        double radius = Math.Min(DetMath.Sqrt(square), maxRadius);

        return new RingOffset(angle, radius, radius * DetMath.Cos(angle), radius * DetMath.Sin(angle));
    }

    private static double Rational(ReadOnlySpan<double> numerator, ReadOnlySpan<double> denominator, double x) =>
        DetMath.Polynomial(numerator, x) / DetMath.Polynomial(denominator, x);
}
