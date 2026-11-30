// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-4 ¿qué tipo real y qué funciones son deterministas y a qué coste? / Fecha: 2026-11-30
namespace Base;

/// <summary>Double-valued math backend. Structs + generic constraint so the JIT inlines each option in the cost loops.</summary>
public interface IRealMath
{
    double Exp(double x);
    double Log(double x);
    double Sin(double x);
    double Cos(double x);
    double Sqrt(double x);
}

/// <summary>Option A: System.Math (UCRT on Windows x64; may pick an FMA3 code path at run time).</summary>
public readonly struct SysMath : IRealMath
{
    public double Exp(double x) => Math.Exp(x);
    public double Log(double x) => Math.Log(x);
    public double Sin(double x) => Math.Sin(x);
    public double Cos(double x) => Math.Cos(x);
    public double Sqrt(double x) => Math.Sqrt(x);
}

/// <summary>
/// Option B: own functions using only IEEE + - * / (correctly rounded), Math.Round (exact) and Math.ScaleB (exact),
/// plus Math.Sqrt (IEEE correctly rounded). No FMA: RyuJIT does not contract a*b+c by itself.
/// </summary>
public readonly struct OwnMath : IRealMath
{
    // fdlibm split constants: the high parts have trailing zero bits, so n*HI is exact for |n| < 2^20.
    private const double Ln2Hi = 6.93147180369123816490e-01;
    private const double Ln2Lo = 1.90821492927058770002e-10;
    private const double InvLn2 = 1.44269504088896338700e+00;
    private const double Pio2_1 = 1.57079632673412561417e+00;
    private const double Pio2_2 = 6.07710050630396597660e-11;
    private const double Pio2_3 = 2.02226624871116645580e-21;
    private const double TwoOverPi = 6.36619772367581382433e-01;
    private const double Sqrt2 = 1.41421356237309504880;

    public double Exp(double x)
    {
        if (x > 709.0) return double.PositiveInfinity;
        if (x < -745.0) return 0.0;
        double n = Math.Round(x * InvLn2);
        double r = (x - n * Ln2Hi) - n * Ln2Lo;
        // Taylor to r^13 on |r| <= ln2/2: truncation ~1e-18.
        double p = 1.0 + r / 13.0;
        p = 1.0 + r / 12.0 * p; p = 1.0 + r / 11.0 * p; p = 1.0 + r / 10.0 * p; p = 1.0 + r / 9.0 * p;
        p = 1.0 + r / 8.0 * p; p = 1.0 + r / 7.0 * p; p = 1.0 + r / 6.0 * p; p = 1.0 + r / 5.0 * p;
        p = 1.0 + r / 4.0 * p; p = 1.0 + r / 3.0 * p; p = 1.0 + r / 2.0 * p; p = 1.0 + r * p;
        return Math.ScaleB(p, (int)n);
    }

    public double Log(double x)
    {
        if (!(x > 0.0)) return x == 0.0 ? double.NegativeInfinity : double.NaN;
        long bits = BitConverter.DoubleToInt64Bits(x);
        int e = (int)((bits >> 52) & 0x7FF) - 1023;
        double m = BitConverter.Int64BitsToDouble((bits & 0x000FFFFFFFFFFFFFL) | 0x3FF0000000000000L);
        if (m > Sqrt2) { m *= 0.5; e++; }
        double s = (m - 1.0) / (m + 1.0);
        double s2 = s * s;
        // 2 atanh(s) = 2 (s + s^3/3 + ...), |s| <= 0.1716: 12 terms reach ~1e-19.
        double sum = 1.0 / 23.0;
        sum = 1.0 / 21.0 + s2 * sum; sum = 1.0 / 19.0 + s2 * sum; sum = 1.0 / 17.0 + s2 * sum;
        sum = 1.0 / 15.0 + s2 * sum; sum = 1.0 / 13.0 + s2 * sum; sum = 1.0 / 11.0 + s2 * sum;
        sum = 1.0 / 9.0 + s2 * sum; sum = 1.0 / 7.0 + s2 * sum; sum = 1.0 / 5.0 + s2 * sum;
        sum = 1.0 / 3.0 + s2 * sum; sum = 1.0 + s2 * sum;
        return (e * Ln2Hi + 2.0 * s * sum) + e * Ln2Lo;
    }

    public double Sin(double x) => SinCos(x, 0);
    public double Cos(double x) => SinCos(x, 1);
    public double Sqrt(double x) => Math.Sqrt(x);

    private static double SinCos(double x, int shift)
    {
        double k = Math.Round(x * TwoOverPi);
        double r = ((x - k * Pio2_1) - k * Pio2_2) - k * Pio2_3;
        int q = ((int)(long)k + shift) & 3;
        double v = (q & 1) == 0 ? SinPoly(r) : CosPoly(r);
        return (q & 2) == 0 ? v : -v;
    }

    private static double SinPoly(double r)
    {
        double r2 = r * r;
        double p = 1.0 - r2 / (16.0 * 17.0);
        p = 1.0 - r2 / (14.0 * 15.0) * p; p = 1.0 - r2 / (12.0 * 13.0) * p; p = 1.0 - r2 / (10.0 * 11.0) * p;
        p = 1.0 - r2 / (8.0 * 9.0) * p; p = 1.0 - r2 / (6.0 * 7.0) * p; p = 1.0 - r2 / (4.0 * 5.0) * p;
        p = 1.0 - r2 / (2.0 * 3.0) * p;
        return r * p;
    }

    private static double CosPoly(double r)
    {
        double r2 = r * r;
        double p = 1.0 - r2 / (17.0 * 18.0);
        p = 1.0 - r2 / (15.0 * 16.0) * p; p = 1.0 - r2 / (13.0 * 14.0) * p; p = 1.0 - r2 / (11.0 * 12.0) * p;
        p = 1.0 - r2 / (9.0 * 10.0) * p; p = 1.0 - r2 / (7.0 * 8.0) * p; p = 1.0 - r2 / (5.0 * 6.0) * p;
        p = 1.0 - r2 / (3.0 * 4.0) * p;
        return 1.0 - r2 / 2.0 * p;
    }
}

/// <summary>
/// Option C: tables with linear interpolation, built with OwnMath (building them with System.Math would inherit its risk).
/// exp: 2^n * T(r), r in [0, ln2). log: e*ln2 + T(m), m in [1,2). sin/cos: one turn.
/// </summary>
public readonly struct TableMath : IRealMath
{
    public const int Size = 65536; // intervals; technical choice of the spike (error h^2/8)
    private static readonly double[] ExpT = Build(i => new OwnMath().Exp(i * Ln2 / Size));
    private static readonly double[] LogT = Build(i => new OwnMath().Log(1.0 + (double)i / Size));
    private static readonly double[] SinT = Build(i => new OwnMath().Sin(i * TwoPi / Size));
    private static readonly double[] CosT = Build(i => new OwnMath().Cos(i * TwoPi / Size));
    private const double Ln2 = 0.693147180559945309417232121458;
    private const double TwoPi = 6.28318530717958647692528676656;

    private static double[] Build(Func<int, double> f)
    {
        var t = new double[Size + 1];
        for (int i = 0; i <= Size; i++) t[i] = f(i);
        return t;
    }

    private static double Lerp(double[] t, double pos)
    {
        int i = (int)pos;
        double f = pos - i;
        return t[i] + (t[i + 1] - t[i]) * f;
    }

    public double Exp(double x)
    {
        if (x > 709.0) return double.PositiveInfinity;
        if (x < -745.0) return 0.0;
        double n = Math.Floor(x / Ln2);
        double r = x - n * Ln2;
        if (r < 0) r = 0;
        return Math.ScaleB(Lerp(ExpT, Math.Min(r / Ln2 * Size, Size - 1e-9)), (int)n);
    }

    public double Log(double x)
    {
        long bits = BitConverter.DoubleToInt64Bits(x);
        int e = (int)((bits >> 52) & 0x7FF) - 1023;
        double m = BitConverter.Int64BitsToDouble((bits & 0x000FFFFFFFFFFFFFL) | 0x3FF0000000000000L);
        return e * Ln2 + Lerp(LogT, (m - 1.0) * Size);
    }

    public double Sin(double x) => Lerp(SinT, Turn(x));
    public double Cos(double x) => Lerp(CosT, Turn(x));
    public double Sqrt(double x) => Math.Sqrt(x);

    private static double Turn(double x)
    {
        double t = x / TwoPi;
        t -= Math.Floor(t);
        return Math.Min(t * Size, Size - 1e-9);
    }
}
