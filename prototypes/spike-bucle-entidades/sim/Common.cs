// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Base;

public sealed class ColonosP
{
    public long velocidad_cm_s { get; set; }
    public long[] necesidades_ppm_por_s { get; set; } = [];
    public long umbral_ppm { get; set; }
    public long lleno_ppm { get; set; }
    public int puntos_servicio { get; set; }
    public int sitios { get; set; }
    public long carga_cm3 { get; set; }
    public int acarreo_cada { get; set; }
    public long trabajo_ms { get; set; }
    public double k_atributo { get; set; }
    public int horas_max_dia { get; set; }
}
public sealed class MontonesP { public long cantidad_inicial_cm3 { get; set; } public long deterioro_ppm_dia { get; set; } public long minimo_cm3 { get; set; } }
public sealed class PlantasP
{
    public int vida_media_dias { get; set; }
    public int radio_dispersion_celdas { get; set; }
    public int max_por_celda { get; set; }
    public long crecimiento_mg_dia { get; set; }
    public double c_humedad { get; set; }
    public long biomasa_semilla_mg { get; set; }
    public long hojarasca_ppm { get; set; }
    public int especies { get; set; }
}
public sealed class SueloP { public long descomposicion_ppm { get; set; } public long mineralizacion_ppm { get; set; } public int secado_shift { get; set; } public int lluvia_max { get; set; } }
public sealed class ClimaP { public int radio_celdas { get; set; } public double base_dc { get; set; } public double gradiente_dc_por_m { get; set; } }

public sealed class P
{
    public ulong seed { get; set; }
    public int dia_real_s { get; set; }
    public int fps { get; set; }
    public long k_num { get; set; }
    public long k_den { get; set; }
    public int lado_celdas { get; set; }
    public long celda_cm { get; set; }
    public long radio_colonia_cm { get; set; }
    public ColonosP colonos { get; set; } = new();
    public MontonesP montones { get; set; } = new();
    public PlantasP plantas { get; set; } = new();
    public SueloP suelo { get; set; } = new();
    public ClimaP clima { get; set; } = new();
    public int fallecidos { get; set; }
}

/// <summary>xxHash64 (public spec), own implementation as ADR-0005 A-3 says. Keyed draw = H(seed; purpose, a, b, c).</summary>
public static class XxHash
{
    private const ulong P1 = 11400714785074694791UL, P2 = 14029467366897019727UL, P3 = 1609587929392839161UL, P4 = 9650029242287828579UL, P5 = 2870177450012600261UL;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Round(ulong acc, ulong lane) => BitOperations.RotateLeft(acc + lane * P2, 31) * P1;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Merge(ulong acc, ulong v) => (acc ^ Round(0, v)) * P1 + P4;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Avalanche(ulong h) { h ^= h >> 33; h *= P2; h ^= h >> 29; h *= P3; h ^= h >> 32; return h; }

    public static ulong Hash(ReadOnlySpan<byte> data, ulong seed)
    {
        int len = data.Length, i = 0;
        ulong h;
        if (len >= 32)
        {
            ulong v1 = seed + P1 + P2, v2 = seed + P2, v3 = seed, v4 = seed - P1;
            for (; i + 32 <= len; i += 32)
            {
                v1 = Round(v1, BinaryPrimitives.ReadUInt64LittleEndian(data[i..]));
                v2 = Round(v2, BinaryPrimitives.ReadUInt64LittleEndian(data[(i + 8)..]));
                v3 = Round(v3, BinaryPrimitives.ReadUInt64LittleEndian(data[(i + 16)..]));
                v4 = Round(v4, BinaryPrimitives.ReadUInt64LittleEndian(data[(i + 24)..]));
            }
            h = BitOperations.RotateLeft(v1, 1) + BitOperations.RotateLeft(v2, 7) + BitOperations.RotateLeft(v3, 12) + BitOperations.RotateLeft(v4, 18);
            h = Merge(h, v1); h = Merge(h, v2); h = Merge(h, v3); h = Merge(h, v4);
        }
        else h = seed + P5;
        h += (ulong)len;
        for (; i + 8 <= len; i += 8) h = BitOperations.RotateLeft(h ^ Round(0, BinaryPrimitives.ReadUInt64LittleEndian(data[i..])), 27) * P1 + P4;
        if (i + 4 <= len) { h = BitOperations.RotateLeft(h ^ (BinaryPrimitives.ReadUInt32LittleEndian(data[i..]) * P1), 23) * P2 + P3; i += 4; }
        for (; i < len; i++) h = BitOperations.RotateLeft(h ^ (data[i] * P5), 11) * P1;
        return Avalanche(h);
    }

    /// <summary>Fixed-shape key of four 64-bit words (purpose, a, b, c), inlined: same result as Hash over their 32 little-endian bytes.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ulong Key(ulong seed, ulong purpose, ulong a, ulong b, ulong c)
    {
        ulong v1 = Round(seed + P1 + P2, purpose), v2 = Round(seed + P2, a), v3 = Round(seed, b), v4 = Round(seed - P1, c);
        ulong h = BitOperations.RotateLeft(v1, 1) + BitOperations.RotateLeft(v2, 7) + BitOperations.RotateLeft(v3, 12) + BitOperations.RotateLeft(v4, 18);
        h = Merge(h, v1); h = Merge(h, v2); h = Merge(h, v3); h = Merge(h, v4);
        return Avalanche(h + 32);
    }

    public static bool SelfTest()
    {
        // Official vector: XXH64("", 0) = EF46DB3751D8E999.
        if (Hash(ReadOnlySpan<byte>.Empty, 0) != 0xEF46DB3751D8E999UL) return false;
        Span<byte> b = stackalloc byte[32];
        BinaryPrimitives.WriteUInt64LittleEndian(b, 1); BinaryPrimitives.WriteUInt64LittleEndian(b[8..], 2);
        BinaryPrimitives.WriteUInt64LittleEndian(b[16..], 3); BinaryPrimitives.WriteUInt64LittleEndian(b[24..], 4);
        return Hash(b, 99) == Key(99, 1, 2, 3, 4);
    }
}

/// <summary>Purposes of the keyed draws (stable constants of the bench).</summary>
public static class Purp
{
    public const ulong Home = 1, Spot = 2, Service = 3, PlantInit = 4, PlantDeath = 5, PlantSeed = 6, PlantClaim = 7, PlantTarget = 8, Rain = 9, Hours = 10, Elev = 11, Moist = 12, Species = 13;
}

/// <summary>SP-4 option B: own exp with only + - * / and exact ScaleB (copied from spike-numeros-deterministas).</summary>
public static class OwnMath
{
    private const double Ln2Hi = 6.93147180369123816490e-01, Ln2Lo = 1.90821492927058770002e-10, InvLn2 = 1.44269504088896338700e+00;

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
}

public enum CmdKind : byte { Serve = 1, Pick = 2, Drop = 3, Work = 4 }

/// <summary>A system command emitted in phase 2 of step k and applied in phase 1 of k + 1. Key = (emitter, seq).</summary>
public struct Cmd
{
    public long Emitter; public int Seq; public CmdKind Kind; public byte Need; public int Cell;
}

public sealed class CmdKeyComparer : IComparer<Cmd>
{
    public static readonly CmdKeyComparer I = new();
    public int Compare(Cmd a, Cmd b) => a.Emitter != b.Emitter ? a.Emitter.CompareTo(b.Emitter) : a.Seq.CompareTo(b.Seq);
}

/// <summary>Grids live in own arrays in every option (hypothesis of pending decision 1).</summary>
public sealed class Grids
{
    public readonly int N; public readonly int Cells;
    public readonly ushort[] Moist; public readonly int[] Organic; public readonly int[] Nutrient; public readonly int[] Litter;
    public readonly byte[] PlantCount; public readonly int[] Elev; public readonly short[] Temp; public readonly long[] Sat;

    public Grids(int n)
    {
        N = n; Cells = n * n;
        Moist = new ushort[Cells]; Organic = new int[Cells]; Nutrient = new int[Cells]; Litter = new int[Cells];
        PlantCount = new byte[Cells]; Elev = new int[Cells]; Temp = new short[Cells]; Sat = new long[(n + 1) * (n + 1)];
    }

    public void Generate(ulong seed)
    {
        // Smooth-ish field: hash on a coarse 16-cell lattice, bilinear; integers only.
        int n = N;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int i = y * n + x;
                ulong h = XxHash.Key(seed, Purp.Elev, (ulong)(x >> 4), (ulong)(y >> 4), 0);
                Elev[i] = (int)(x * 4L + y * 2L) * 10 + (int)(h % 3000);
                ulong m = XxHash.Key(seed, Purp.Moist, (ulong)(x >> 3), (ulong)(y >> 3), 0);
                Moist[i] = (ushort)(m % 65536);
            }
    }

    private static void ForRows(int rows, int threads, Action<int, int> body)
    {
        const int Parts = 64; // fixed partitions: same result with 1 and N threads
        int per = (rows + Parts - 1) / Parts;
        if (threads <= 1) { for (int p = 0; p < Parts; p++) body(p * per, Math.Min(rows, (p + 1) * per)); return; }
        Parallel.For(0, Parts, new ParallelOptions { MaxDegreeOfParallelism = threads }, p => body(p * per, Math.Min(rows, (p + 1) * per)));
    }

    /// <summary>Daily soil: litter from plants decomposes into organic matter, which mineralises; moisture dries and gets the day's rain.</summary>
    public void SoilDaily(P p, int day, int threads)
    {
        long dec = p.suelo.descomposicion_ppm, min = p.suelo.mineralizacion_ppm; int shift = p.suelo.secado_shift;
        int rain = (int)(XxHash.Key(p.seed, Purp.Rain, (ulong)day, 0, 0) % (ulong)p.suelo.lluvia_max);
        int n = N;
        ForRows(n, threads, (y0, y1) =>
        {
            for (int i = y0 * n, e = y1 * n; i < e; i++)
            {
                long org = Organic[i] + Litter[i];
                long d = org * dec / 1_000_000;
                org -= d;
                Organic[i] = (int)org;
                Nutrient[i] = (int)(Nutrient[i] + d - Nutrient[i] * min / 1_000_000);
                Litter[i] = 0;
                int m = Moist[i] - (Moist[i] >> shift) + rain;
                Moist[i] = (ushort)Math.Min(65535, m);
            }
        });
    }

    /// <summary>Daily climate photo: mean elevation in a square radius via a summed-area table, then a lapse-rate temperature per cell.</summary>
    public void ClimatePhoto(P p, int threads)
    {
        int n = N, w = n + 1, r = p.clima.radio_celdas;
        // Row prefix sums (independent rows), then column prefix sums (independent columns).
        ForRows(n, threads, (y0, y1) =>
        {
            for (int y = y0; y < y1; y++) { long acc = 0; int row = (y + 1) * w; Sat[row] = 0; for (int x = 0; x < n; x++) { acc += Elev[y * n + x]; Sat[row + x + 1] = acc; } }
        });
        ForRows(w, threads, (x0, x1) =>
        {
            for (int x = x0; x < x1; x++) { long acc = 0; for (int y = 1; y <= n; y++) { acc += Sat[y * w + x]; Sat[y * w + x] = acc; } }
        });
        double baseDc = p.clima.base_dc, grad = p.clima.gradiente_dc_por_m;
        ForRows(n, threads, (y0, y1) =>
        {
            for (int y = y0; y < y1; y++)
            {
                int ya = Math.Max(0, y - r), yb = Math.Min(n, y + r + 1);
                for (int x = 0; x < n; x++)
                {
                    int xa = Math.Max(0, x - r), xb = Math.Min(n, x + r + 1);
                    long sum = Sat[yb * w + xb] - Sat[ya * w + xb] - Sat[yb * w + xa] + Sat[ya * w + xa];
                    long mean = sum / ((long)(yb - ya) * (xb - xa));
                    Temp[y * n + x] = (short)(baseDc - grad * (Elev[y * n + x] - mean) / 100.0);
                }
            }
        });
    }

    public void Export(BinaryWriter wr)
    {
        wr.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes<ushort>(Moist));
        wr.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(Organic));
        wr.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(Nutrient));
        wr.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(Litter));
        wr.Write(PlantCount);
        wr.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes<short>(Temp));
    }

    public void Import(BinaryReader rd)
    {
        rd.Read(System.Runtime.InteropServices.MemoryMarshal.AsBytes<ushort>(Moist));
        rd.Read(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(Organic));
        rd.Read(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(Nutrient));
        rd.Read(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(Litter));
        rd.Read(PlantCount);
        rd.Read(System.Runtime.InteropServices.MemoryMarshal.AsBytes<short>(Temp));
    }
}
