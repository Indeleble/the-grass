// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-4 ¿qué tipo real y qué funciones son deterministas y a qué coste? / Fecha: 2026-11-30
namespace Base;

/// <summary>
/// Option D: Q32.32 fixed point in a long (resolution 2^-32 ~ 2.3e-10, range +-2^31).
/// Transcendentals run internally in Q2.61 so their own rounding stays far below the Q32.32 step.
/// Only integer operations; Math.Sqrt is used solely as a starting guess that is then corrected exactly.
/// </summary>
public static class Fixed
{
    public const int FracBits = 32;
    public const long One = 1L << FracBits;
    private const long One61 = 1L << 61;

    private static readonly long Ln2_61 = Q61("0.6931471805599453094172321215");
    private static readonly long InvLn2_61 = Q61("1.4426950408889634073599246810");
    private static readonly long Pio2_61 = Q61("1.5707963267948966192313216916");
    private static readonly long TwoOverPi_61 = Q61("0.6366197723675813430755350535");
    private static readonly long Sqrt2_61 = Q61("1.4142135623730950488016887242");
    private static readonly long[] InvOdd = Enumerable.Range(0, 12).Select(k => One61 / (2 * k + 1)).ToArray();

    // decimal is software arithmetic: the constants are the same on every machine.
    private static long Q61(string s) => (long)Math.Round(decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture) * (decimal)One61);

    public static long FromDouble(double d) => (long)Math.Round(d * One);
    public static double ToDouble(long q) => q / (double)One;
    public static long FromInt(long i) => i << FracBits;

    /// <summary>Q32.32 product, rounded to nearest.</summary>
    public static long Mul(long a, long b)
    {
        long hi = Math.BigMul(a, b, out long lo);
        ulong lo2 = (ulong)lo + (1UL << 31);
        if (lo2 < (ulong)lo) hi++;
        return (hi << 32) | (long)(lo2 >> 32);
    }

    public static long Div(long a, long b) => (long)(((Int128)a << FracBits) / b);

    private static long Mul61(long a, long b)
    {
        long hi = Math.BigMul(a, b, out long lo);
        return (hi << 3) | (long)((ulong)lo >> 61);
    }

    private static long Round61To32(Int128 v) => (long)((v + (1L << 28)) >> 29);

    public static long Exp(long x)
    {
        if (x >= 21L * One) return long.MaxValue; // e^21 ~ 1.3e9 is near the Q32.32 ceiling
        long n = (long)((((Int128)x * InvLn2_61) >> 61) >> 32);
        long r = (long)(((Int128)x << 29) - (Int128)n * Ln2_61);
        long p = One61;
        for (int k = 13; k >= 1; k--) p = One61 + Mul61(r, p) / k;
        int s = 29 - (int)Math.Max(-64, n);
        if (s >= 63) return 0;
        if (s <= 0) return p << -s;
        return (p + (1L << (s - 1))) >> s;
    }

    public static long Log(long x)
    {
        if (x <= 0) return long.MinValue;
        int bit = 63 - System.Numerics.BitOperations.LeadingZeroCount((ulong)x);
        int e = bit - FracBits;
        long m = bit >= 61 ? x >> (bit - 61) : x << (61 - bit);
        if (m > Sqrt2_61) { m >>= 1; e++; }
        long s = (long)(((Int128)(m - One61) << 61) / (m + One61));
        long s2 = Mul61(s, s);
        long sum = InvOdd[11];
        for (int k = 10; k >= 0; k--) sum = InvOdd[k] + Mul61(s2, sum);
        return Round61To32((Int128)e * Ln2_61 + 2 * Mul61(s, sum));
    }

    public static long Sin(long x) => SinCos(x, 0);
    public static long Cos(long x) => SinCos(x, 1);

    private static long SinCos(long x, int shift)
    {
        Int128 t = ((Int128)x * TwoOverPi_61) >> 61;
        long k = (long)((t + (1L << 31)) >> 32);
        long r = (long)(((Int128)x << 29) - (Int128)k * Pio2_61);
        int q = (int)((k + shift) & 3);
        long v = (q & 1) == 0 ? SinPoly(r) : CosPoly(r);
        return Round61To32((q & 2) == 0 ? v : -v);
    }

    private static long SinPoly(long r)
    {
        long r2 = Mul61(r, r);
        long p = One61;
        for (int j = 8; j >= 1; j--) p = One61 - Mul61(r2, p) / ((2 * j) * (2 * j + 1));
        return Mul61(r, p);
    }

    private static long CosPoly(long r)
    {
        long r2 = Mul61(r, r);
        long p = One61;
        for (int j = 9; j >= 1; j--) p = One61 - Mul61(r2, p) / ((2 * j - 1) * (2 * j));
        return p;
    }

    /// <summary>Floor of the exact square root in Q32.32: isqrt(x * 2^32).</summary>
    public static long Sqrt(long x)
    {
        if (x <= 0) return 0;
        UInt128 v = (UInt128)(ulong)x << 32;
        ulong s = (ulong)Math.Sqrt((double)v);
        while ((UInt128)s * s > v) s--;
        while ((UInt128)(s + 1) * (s + 1) <= v) s++;
        return (long)s;
    }
}
