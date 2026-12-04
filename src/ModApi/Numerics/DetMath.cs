using System;
using System.Runtime.CompilerServices;

namespace TheGrass.ModApi.Numerics;

/// <summary>
/// Real functions that give the same bits on every run (ADR-0004 D6): only + - * / and exact helpers of
/// <see cref="Math"/>, no fused multiply-add. Each function declares its domain and rejects anything outside it.
/// </summary>
public static class DetMath
{
    /// <summary>Changing a single bit of any result raises it and needs the user's approval (ADR-0004 D11).</summary>
    public const int Version = 1;

    // The constants below are mathematics and the technical limits of this library, not design values.

    // Domains start at what SP-4 measured and grow, with new golden vectors, when a caller needs it. Today they cover
    // the Weibull draw of Distributions: every OpenUnit, down to 2^-53, and a shape of at least 1.
    private const double ExpMin = -37.0; // just below ln 2^-53
    private const double ExpMax = 4.0; // just above ln(53 ln 2)
    private const double LogMin = 1.0 / 9007199254740992.0; // 2^-53
    private const double LogMax = 36.7368005696771; // 53 ln 2

    // ln 2 split so that n * Ln2High is exact for the small n of a range reduction.
    private const double Ln2High = 6.93147180369123816490e-01;
    private const double Ln2Low = 1.90821492927058770002e-10;
    private const double InverseLn2 = 1.44269504088896338700;
    private const double Sqrt2 = 1.41421356237309504880;

    internal const double TwoPi = 6.28318530717958647693;
    private const double TwoOverPi = 0.63661977236758134308;

    // pi / 2 split so that k * HalfPiHigh is exact for the small k of a range reduction.
    private const double HalfPiHigh = 1.57079632673412561417e+00;
    private const double HalfPiLow = 6.07710050650619224932e-11;

    // A bound on the work of an integer power; no specification asks for more.
    private const int MaxIntegerExponent = 64;

    // -2^63 and 2^63: the range of long, whose upper end is excluded because it is not a long.
    private const double Int64Min = -9223372036854775808.0;
    private const double Int64End = 9223372036854775808.0;

    private const int MantissaBits = 52;
    private const int ExponentBias = 1023;
    private const long MantissaMask = (1L << MantissaBits) - 1;

    // Taylor series of exp, 1/13! down to 1/0!: on |r| <= ln 2 / 2 the first dropped term is below 1e-17.
    private static ReadOnlySpan<double> ExpSeries =>
    [
        1.0 / 6227020800.0, 1.0 / 479001600.0, 1.0 / 39916800.0, 1.0 / 3628800.0, 1.0 / 362880.0,
        1.0 / 40320.0, 1.0 / 5040.0, 1.0 / 720.0, 1.0 / 120.0, 1.0 / 24.0, 1.0 / 6.0, 1.0 / 2.0, 1.0, 1.0,
    ];

    // atanh(s) / s in powers of s^2, 1/23 down to 1: on |s| <= 0.172 the first dropped term is below 1e-19.
    private static ReadOnlySpan<double> AtanhSeries =>
    [
        1.0 / 23.0, 1.0 / 21.0, 1.0 / 19.0, 1.0 / 17.0, 1.0 / 15.0, 1.0 / 13.0,
        1.0 / 11.0, 1.0 / 9.0, 1.0 / 7.0, 1.0 / 5.0, 1.0 / 3.0, 1.0,
    ];

    // sin(r) / r in powers of r^2, 1/17! down to 1: on |r| <= pi / 4 the first dropped term is below 1e-19.
    private static ReadOnlySpan<double> SinSeries =>
    [
        1.0 / 355687428096000.0, -1.0 / 1307674368000.0, 1.0 / 6227020800.0, -1.0 / 39916800.0,
        1.0 / 362880.0, -1.0 / 5040.0, 1.0 / 120.0, -1.0 / 6.0, 1.0,
    ];

    // cos(r) in powers of r^2, 1/18! down to 1: on |r| <= pi / 4 the first dropped term is below 1e-20.
    private static ReadOnlySpan<double> CosSeries =>
    [
        -1.0 / 6402373705728000.0, 1.0 / 20922789888000.0, -1.0 / 87178291200.0, 1.0 / 479001600.0,
        -1.0 / 3628800.0, 1.0 / 40320.0, -1.0 / 720.0, 1.0 / 24.0, -1.0 / 2.0, 1.0,
    ];

    /// <summary>e^x for x in [-37, 4].</summary>
    /// <exception cref="ArgumentOutOfRangeException">x is outside the domain or not a number.</exception>
    public static double Exp(double x)
    {
        CheckDomain(x, ExpMin, ExpMax);

        // x = n ln 2 + r, so e^x = 2^n e^r.
        double n = Math.Round(x * InverseLn2);
        double r = (x - (n * Ln2High)) - (n * Ln2Low);

        return Math.ScaleB(Polynomial(ExpSeries, r), (int)n);
    }

    /// <summary>Natural logarithm of x for x in [2^-53, 53 ln 2].</summary>
    /// <exception cref="ArgumentOutOfRangeException">x is outside the domain or not a number.</exception>
    public static double Log(double x)
    {
        CheckDomain(x, LogMin, LogMax);

        // x = 2^e m with m in [sqrt 2 / 2, sqrt 2]; ln m = 2 atanh((m - 1) / (m + 1)).
        long bits = BitConverter.DoubleToInt64Bits(x);
        int exponent = (int)(bits >> MantissaBits) - ExponentBias;
        double mantissa = BitConverter.Int64BitsToDouble((bits & MantissaMask) | ((long)ExponentBias << MantissaBits));
        if (mantissa > Sqrt2)
        {
            mantissa *= 0.5;
            exponent++;
        }

        double s = (mantissa - 1.0) / (mantissa + 1.0);
        double logMantissa = 2.0 * s * Polynomial(AtanhSeries, s * s);

        return ((exponent * Ln2High) + logMantissa) + (exponent * Ln2Low);
    }

    /// <summary>Sine of an angle in [0, 2 pi] radians.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The angle is outside the domain or not a number.</exception>
    public static double Sin(double radians)
    {
        CheckDomain(radians, 0.0, TwoPi);

        return SinShifted(radians, 0);
    }

    /// <summary>Cosine of an angle in [0, 2 pi] radians.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The angle is outside the domain or not a number.</exception>
    public static double Cos(double radians)
    {
        CheckDomain(radians, 0.0, TwoPi);

        // cos x = sin(x + pi / 2): one quadrant ahead.
        return SinShifted(radians, 1);
    }

    /// <summary>Square root of a finite x &gt;= 0, exactly rounded by IEEE 754.</summary>
    /// <exception cref="ArgumentOutOfRangeException">x is negative, infinite or not a number.</exception>
    public static double Sqrt(double x)
    {
        CheckDomain(x, 0.0, double.MaxValue);

        return Math.Sqrt(x);
    }

    /// <summary>
    /// x^y as <c>Exp(y * Log(x))</c>. The base x must be in the domain of <see cref="Log"/> and the product
    /// y * ln x in the domain of <see cref="Exp"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Either condition does not hold.</exception>
    public static double Pow(double x, double y) => Exp(y * Log(x));

    /// <summary>
    /// x multiplied by itself from left to right, for a finite x and an exponent in [0, 64]. An int exponent picks
    /// this overload, whose bits need not match those of the real power.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside the domain or the result overflows.</exception>
    public static double Pow(double x, int exponent)
    {
        CheckDomain(x, double.MinValue, double.MaxValue);
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(exponent, MaxIntegerExponent);

        // Not by squaring: the order of the products is part of the result bits (ADR-0004 D6).
        double product = 1.0;
        for (int i = 0; i < exponent; i++)
        {
            product *= x;
        }

        if (double.IsInfinity(product))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, $"The power {exponent} of the argument overflows.");
        }

        return product;
    }

    /// <summary>
    /// The one conversion from double to integer (ADR-0004 D10): truncates toward zero, for x in [-2^63, 2^63).
    /// Callers that want the floor apply <see cref="Math.Floor(double)"/> first.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">x is outside the range of long or not a number.</exception>
    public static long ToInt64Checked(double x)
    {
        if (!(x >= Int64Min && x < Int64End))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "The value does not fit in a long.");
        }

        return (long)x;
    }

    private static void CheckDomain(
        double x, double min, double max, [CallerArgumentExpression(nameof(x))] string? name = null)
    {
        // Written as a negation so that NaN, which compares false with everything, is rejected too.
        if (!(x >= min && x <= max))
        {
            throw new ArgumentOutOfRangeException(name, x, $"The argument must be in [{min:R}, {max:R}].");
        }
    }

    // sin(radians + shift * pi / 2): radians = k pi / 2 + r, and the quadrant k + shift picks the series and sign.
    private static double SinShifted(double radians, int shift)
    {
        double k = Math.Round(radians * TwoOverPi);
        double r = (radians - (k * HalfPiHigh)) - (k * HalfPiLow);
        int quadrant = ((int)k + shift) & 3;
        double r2 = r * r;
        double value = (quadrant & 1) == 0 ? r * Polynomial(SinSeries, r2) : Polynomial(CosSeries, r2);

        return (quadrant & 2) == 0 ? value : -value;
    }

    // Horner's rule, highest degree first. The order of operations is part of the result bits.
    internal static double Polynomial(ReadOnlySpan<double> coefficients, double x)
    {
        double sum = coefficients[0];
        for (int i = 1; i < coefficients.Length; i++)
        {
            sum = coefficients[i] + (x * sum);
        }

        return sum;
    }
}
