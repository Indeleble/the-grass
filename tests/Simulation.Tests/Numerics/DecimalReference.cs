using System;
using System.Globalization;

namespace TheGrass.Simulation.Tests.Numerics;

/// <summary>
/// High-precision exp, log, power, sine and cosine in <see cref="decimal"/> (ADR-0004 D5: decimal only in tests).
/// It shares no code or constant with <c>DetMath</c>: plain Taylor and atanh series run until the terms vanish.
/// </summary>
internal static class DecimalReference
{
    private const int MantissaBits = 52;
    private const int ExponentBias = 1023;
    private const long MantissaMask = (1L << MantissaBits) - 1;

    private static readonly decimal Ln2 = 2m * Atanh(1m / 3m);

    /// <summary>The exact binary value of the double, to the 28 places of decimal; a cast keeps only 15 digits.</summary>
    public static decimal FromDouble(double value)
    {
        long bits = BitConverter.DoubleToInt64Bits(value);
        int biased = BiasedExponent(bits);
        long mantissa = (bits & MantissaMask) | (biased == 0 ? 0L : 1L << MantissaBits);
        int power = Math.Max(biased, 1) - ExponentBias - MantissaBits;

        decimal magnitude = mantissa;
        for (; power > 0; power--)
        {
            magnitude *= 2m;
        }

        for (; power < 0; power++)
        {
            magnitude /= 2m;
        }

        return bits < 0 ? -magnitude : magnitude;
    }

    /// <summary>A number written with a decimal point, whatever the culture of the machine.</summary>
    public static decimal Parse(string digits) => decimal.Parse(digits, CultureInfo.InvariantCulture);

    public static decimal Exp(double x) => Exp(FromDouble(x));

    /// <summary>e^x for a decimal argument: halved until the Taylor series converges fast, then squared back.</summary>
    public static decimal Exp(decimal x)
    {
        decimal reduced = Math.Abs(x);
        int halvings = 0;
        for (; reduced > 0.5m; halvings++)
        {
            reduced /= 2m;
        }

        decimal result = TaylorExp(reduced);
        for (; halvings > 0; halvings--)
        {
            result *= result;
        }

        return x < 0 ? 1m / result : result;
    }

    /// <summary>x^y for a positive normal base, without rounding y ln x to double.</summary>
    public static decimal Pow(double x, double y) => Exp(FromDouble(y) * Log(x));

    public static decimal Sin(double radians)
    {
        decimal x = FromDouble(radians);

        return AlternatingSeries(x, x, 2);
    }

    public static decimal Cos(double radians) => AlternatingSeries(1m, FromDouble(radians), 1);

    // Taylor series of sin and cos: each term is the previous one times -x^2 / (n (n + 1)), from n = first.
    private static decimal AlternatingSeries(decimal firstTerm, decimal x, int first)
    {
        decimal sum = firstTerm;
        decimal term = firstTerm;
        for (int n = first; term != 0m; n += 2)
        {
            term = -term * x * x / (n * (n + 1));
            sum += term;
        }

        return sum;
    }

    /// <summary>Positive normal arguments only.</summary>
    public static decimal Log(double x)
    {
        long bits = BitConverter.DoubleToInt64Bits(x);
        int exponent = BiasedExponent(bits) - ExponentBias;
        double mantissa = BitConverter.Int64BitsToDouble((bits & MantissaMask) | ((long)ExponentBias << MantissaBits));

        // Centred on 1 so that arguments next to 1 do not cancel exponent * ln 2 against the series.
        if (mantissa >= 1.5)
        {
            mantissa /= 2.0;
            exponent++;
        }

        decimal m = FromDouble(mantissa);

        return (exponent * Ln2) + (2m * Atanh((m - 1m) / (m + 1m)));
    }

    /// <summary>ln x for a positive decimal argument: the rounding of x to double is corrected to first order.</summary>
    public static decimal Log(decimal x)
    {
        double rounded = (double)x;

        return Log(rounded) + ((x - FromDouble(rounded)) / x);
    }

    private static int BiasedExponent(long bits) => (int)((bits >> MantissaBits) & 0x7FF);

    private static decimal TaylorExp(decimal x)
    {
        decimal sum = 1m;
        decimal term = 1m;
        for (int n = 1; term != 0m; n++)
        {
            term = term * x / n;
            sum += term;
        }

        return sum;
    }

    private static decimal Atanh(decimal s)
    {
        decimal sum = s;
        decimal power = s;
        decimal term = s;
        for (int k = 3; term != 0m; k += 2)
        {
            power *= s * s;
            term = power / k;
            sum += term;
        }

        return sum;
    }
}
