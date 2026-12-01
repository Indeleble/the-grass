// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b, ¿cubo exponencial entero con tabla de e^-x? (docs/30-investigacion/spike-humedad-acuifero-b.md)
// Fecha: 2026-12-01
// Integer tables for the exponential bucket. With coefficients frozen at the substep start, dW/dt = -lambda W + mu has the mean
// value over the substep Wbar = W phi(x) + mu dt psi(x), x = lambda dt, phi = (1 - e^-x)/x, psi = (x - 1 + e^-x)/x^2.
// Both are tabulated in Q16 with step 2^-8 on [0, 16] and read with linear interpolation (same integer code on the GPU).
// DetExp stands in for DetMath.Exp of ADR-0004 (not in src/ yet): OwnMath.Exp of spike-numeros-deterministas (+ - * /, Round, ScaleB).
namespace Base;

public static class DetExp
{
    private const double Ln2Hi = 6.93147180369123816490e-01;
    private const double Ln2Lo = 1.90821492927058770002e-10;
    private const double InvLn2 = 1.44269504088896338700e+00;

    public static double Exp(double x)
    {
        if (x > 709.0) return double.PositiveInfinity;
        if (x < -745.0) return 0.0;
        double n = Math.Round(x * InvLn2);
        double r = (x - n * Ln2Hi) - n * Ln2Lo;
        double p = 1.0 + r / 13.0;
        p = 1.0 + r / 12.0 * p; p = 1.0 + r / 11.0 * p; p = 1.0 + r / 10.0 * p; p = 1.0 + r / 9.0 * p;
        p = 1.0 + r / 8.0 * p; p = 1.0 + r / 7.0 * p; p = 1.0 + r / 6.0 * p; p = 1.0 + r / 5.0 * p;
        p = 1.0 + r / 4.0 * p; p = 1.0 + r / 3.0 * p; p = 1.0 + r / 2.0 * p; p = 1.0 + r * p;
        return Math.ScaleB(p, (int)n);
    }

    /// <summary>phi(x) = (1 - e^-x)/x; series below 1 to avoid the cancellation of 1 - e^-x.</summary>
    public static double Phi(double x)
    {
        if (x < 1.0) { double s = 0, t = 1; for (int k = 0; k < 30; k++) { s += t / Fact(k + 1); t *= -x; } return s; }
        return (1.0 - Exp(-x)) / x;
    }

    /// <summary>psi(x) = (x - 1 + e^-x)/x^2 = sum (-x)^k / (k+2)!.</summary>
    public static double Psi(double x)
    {
        if (x < 2.0) { double s = 0, t = 1; for (int k = 0; k < 40; k++) { s += t / Fact(k + 2); t *= -x; } return s; }
        return (x - 1.0 + Exp(-x)) / (x * x);
    }

    private static double Fact(int n) { double f = 1; for (int i = 2; i <= n; i++) f *= i; return f; }
}

public static class Tablas
{
    public const int Paso = 8;                 // x step = 2^-8 (x in Q16: index = x >> 8)
    public const int Entradas = (16 << Paso) + 2; // [0, 16] plus one guard entry
    public const uint XMax = 16u << 16;        // beyond: closed forms without the e^-x term (e^-16 < 2^-23)
    public static readonly uint[] Phi = Build(DetExp.Phi), Psi = Build(DetExp.Psi);

    private static uint[] Build(Func<double, double> f)
    {
        var t = new uint[Entradas];
        for (int i = 0; i < Entradas; i++) t[i] = (uint)Math.Round(f(i / (double)(1 << Paso)) * 65536.0);
        return t;
    }

    /// <summary>Kept branch-for-branch identical to look() in godot/humedad.glsl. x in Q16.</summary>
    public static uint Mirar(uint[] t, uint x, bool psi)
    {
        if (x >= XMax)
        {
            uint y = 0xFFFFFFFFu / x; // Q16 of 1/x (phi = 1/x; psi = (x - 1)/x^2 = 1/x - 1/x^2; the e^-x terms < 2^-23)
            return psi ? y - ((y * y) >> 16) : y;
        }
        uint i = x >> Paso, fr = x & ((1u << Paso) - 1);
        uint a = t[i], b = t[i + 1];
        return a >= b ? a - (((a - b) * fr) >> Paso) : a + (((b - a) * fr) >> Paso);
    }

    /// <summary>Uniform list of 32-bit words for the GPU buffer: phi then psi.</summary>
    public static uint[] ParaGpu() => Phi.Concat(Psi).ToArray();
}
