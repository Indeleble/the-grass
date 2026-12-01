// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Deterministic primitives: xxHash64 (ADR-0005 A-3), keyed random H, own trig series (ADR-0004 D6: no Math.Tan/Sin/Cos/Pow), quantisation to 0.1 mm (ADR-0008 D2).
using System.Runtime.CompilerServices;
using System.Text;

namespace Gen;

public static class XxHash64
{
    const ulong P1 = 11400714785074694791UL, P2 = 14029467366897019727UL, P3 = 1609587929392839161UL, P4 = 9650029242287828579UL, P5 = 2870177450012600261UL;

    [MethodImpl(MethodImplOptions.AggressiveInlining)] static ulong Rotl(ulong x, int r) => (x << r) | (x >> (64 - r));
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static ulong Round(ulong acc, ulong lane) { acc += lane * P2; acc = Rotl(acc, 31); return acc * P1; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static ulong Merge(ulong acc, ulong v) { acc ^= Round(0, v); return acc * P1 + P4; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static ulong Avalanche(ulong h) { h ^= h >> 33; h *= P2; h ^= h >> 29; h *= P3; h ^= h >> 32; return h; }

    /// <summary>xxHash64 of exactly four 64-bit little-endian words (the canonical key of ADR-0005: purpose, a, b, c).</summary>
    public static ulong Of4(ulong seed, ulong w0, ulong w1, ulong w2, ulong w3)
    {
        ulong v1 = seed + P1 + P2, v2 = seed + P2, v3 = seed, v4 = seed - P1;
        v1 = Round(v1, w0); v2 = Round(v2, w1); v3 = Round(v3, w2); v4 = Round(v4, w3);
        ulong h = Rotl(v1, 1) + Rotl(v2, 7) + Rotl(v3, 12) + Rotl(v4, 18);
        h = Merge(h, v1); h = Merge(h, v2); h = Merge(h, v3); h = Merge(h, v4);
        h += 32;
        return Avalanche(h);
    }

    /// <summary>General xxHash64 over bytes (used for texts: seed and purposes).</summary>
    public static ulong Of(ReadOnlySpan<byte> b, ulong seed)
    {
        int len = b.Length, i = 0; ulong h;
        if (len >= 32)
        {
            ulong v1 = seed + P1 + P2, v2 = seed + P2, v3 = seed, v4 = seed - P1;
            for (; i + 32 <= len; i += 32)
            {
                v1 = Round(v1, Rd64(b, i)); v2 = Round(v2, Rd64(b, i + 8)); v3 = Round(v3, Rd64(b, i + 16)); v4 = Round(v4, Rd64(b, i + 24));
            }
            h = Rotl(v1, 1) + Rotl(v2, 7) + Rotl(v3, 12) + Rotl(v4, 18);
            h = Merge(h, v1); h = Merge(h, v2); h = Merge(h, v3); h = Merge(h, v4);
        }
        else h = seed + P5;
        h += (ulong)len;
        for (; i + 8 <= len; i += 8) { h ^= Round(0, Rd64(b, i)); h = Rotl(h, 27) * P1 + P4; }
        if (i + 4 <= len) { h ^= Rd32(b, i) * P1; h = Rotl(h, 23) * P2 + P3; i += 4; }
        for (; i < len; i++) { h ^= b[i] * P5; h = Rotl(h, 11) * P1; }
        return Avalanche(h);
    }

    static ulong Rd64(ReadOnlySpan<byte> b, int i) { ulong r = 0; for (int k = 7; k >= 0; k--) r = (r << 8) | b[i + k]; return r; }
    static ulong Rd32(ReadOnlySpan<byte> b, int i) { ulong r = 0; for (int k = 3; k >= 0; k--) r = (r << 8) | b[i + k]; return r; }

    public static ulong OfText(string s) => Of(Encoding.UTF8.GetBytes(s), 0);
}

/// <summary>Stateless keyed random (ADR-0005 A-3). One instance per generation; immutable and thread safe.</summary>
public sealed class KeyedRandom
{
    public readonly ulong Seed;
    public KeyedRandom(string seedText) { Seed = XxHash64.OfText(seedText.Trim()); } // NFC is done upstream (ADR-0005)

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ulong Bits(ulong purpose, ulong a, ulong b = 0, ulong c = 0, uint index = 0)
    {
        ulong h = XxHash64.Of4(Seed, purpose, a, b, c);
        if (index == 0) return h;
        ulong z = h + (index + 1UL) * 0x9E3779B97F4A7C15UL; // SplitMix64 output on base + (j+1)·γ
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; return z ^ (z >> 31);
    }

    /// <summary>u in [0,1): (bits >> 11)·2^-53 (ADR-0004 D8).</summary>
    public double Unit(ulong purpose, ulong a, ulong b = 0, ulong c = 0, uint index = 0) => (Bits(purpose, a, b, c, index) >> 11) * (1.0 / 9007199254740992.0);

    public double Range(ulong purpose, double lo, double hi, ulong a = 0, uint index = 0) => lo + (hi - lo) * Unit(purpose, a, 0, 0, index);

    /// <summary>Integer chance num/den in 128-bit integers (ADR-0005).</summary>
    public bool Chance(ulong purpose, ulong a, ulong num, ulong den) => (UInt128)Bits(purpose, a) * den < (UInt128)num << 64;

    public static ulong Purpose(string name) => XxHash64.OfText(name);
}

/// <summary>Own maths with + − × ÷ and Sqrt only (ADR-0004 D6). Used at load to precompute tangents (TR-mapa-009).</summary>
public static class DetMath
{
    public const double Pi = 3.141592653589793;
    public static double DegToRad(double d) => d * (Pi / 180.0);

    static double SinSeries(double x) { double term = x, sum = x, x2 = x * x; for (int n = 1; n < 20; n++) { term *= -x2 / ((2 * n) * (2 * n + 1)); sum += term; } return sum; }
    static double CosSeries(double x) { double term = 1, sum = 1, x2 = x * x; for (int n = 1; n < 20; n++) { term *= -x2 / ((2 * n - 1) * (2 * n)); sum += term; } return sum; }

    /// <summary>tan for angles in [0°, 60°]; domain is checked (ADR-0004 D6 «dominio declarado»).</summary>
    /// <summary>cos for any finite x: reduction to [−π, π] then series (geometry only, never compared).</summary>
    public static double Cos(double x)
    {
        double twoPi = 2 * Pi; double k = Math.Floor((x + Pi) / twoPi); double r = x - k * twoPi; return CosSeries(r);
    }
    public static double Sin(double x)
    {
        double twoPi = 2 * Pi; double k = Math.Floor((x + Pi) / twoPi); double r = x - k * twoPi; return SinSeries(r);
    }

    public static double TanDeg(double deg)
    {
        if (!(deg >= 0 && deg <= 60)) throw new ArgumentOutOfRangeException(nameof(deg));
        double r = DegToRad(deg); return SinSeries(r) / CosSeries(r);
    }

    /// <summary>Cube root by Newton (positive x), for Manning's R^(2/3).</summary>
    public static double Cbrt(double x)
    {
        if (x <= 0) return 0;
        double y = x > 1 ? x / 3 : 1;
        for (int i = 0; i < 200; i++) { double ny = (2 * y + x / (y * y)) / 3; if (ny == y) break; y = ny; }
        return y;
    }

    public static double SmootherStep(double t) { if (t <= 0) return 0; if (t >= 1) return 1; return t * t * t * (t * (t * 6 - 15) + 10); }
    public static double SmootherStepD(double t) { if (t <= 0 || t >= 1) return 0; return 30 * t * t * (t - 1) * (t - 1); }
}

/// <summary>Height unit of ADR-0008 D2: int32 in 0.1 mm.</summary>
public static class Units
{
    public const int PerMetre = 10000;
    public static int Q(double metres)
    {
        double v = metres * PerMetre;
        if (!(v > -2.0e9 && v < 2.0e9)) throw new OverflowException($"height {metres} m out of int32 range"); // ADR-0004 D10
        return (int)Math.Round(v, MidpointRounding.ToEven);
    }
    public static double M(int u) => u / (double)PerMetre;
}
