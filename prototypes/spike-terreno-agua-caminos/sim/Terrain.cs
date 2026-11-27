// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
namespace Spike;

/// <summary>Minimal valley generator (centreline, terraces, hillsides, noise) used only to feed the water and road tests.</summary>
public sealed class Terrain
{
    public readonly int Nx, Ny;
    public readonly float Cell;
    public readonly float[] Z;
    public readonly float[] CentreY; // per column, metres
    public readonly float[] CentreSlope;
    public readonly ValleParams P;
    public readonly uint Seed;

    public Terrain(float sizeM, float cell, uint seed, ValleParams p, int threads)
    {
        P = p; Seed = seed; Cell = cell;
        Nx = (int)MathF.Round(sizeM / cell);
        Ny = Nx;
        Z = new float[(long)Nx * Ny];
        CentreY = new float[Nx];
        CentreSlope = new float[Nx];
        BuildCentreline(sizeM);
        var opt = new ParallelOptions { MaxDegreeOfParallelism = threads <= 0 ? Environment.ProcessorCount : threads };
        Parallel.For(0, Ny, opt, y => FillRow(y));
    }

    private void BuildCentreline(float sizeM)
    {
        var r = new Rng(Seed ^ 0x9E3779B9u);
        float phi1 = r.NextFloat() * 6.2831853f, phi2 = r.NextFloat() * 6.2831853f;
        float y0 = sizeM * 0.5f + (r.NextFloat() - 0.5f) * 800f;
        float a = P.sinuosidad_amplitud_m, lam = P.sinuosidad_longitud_onda_m;
        float k1 = 6.2831853f / lam, k2 = 6.2831853f / (lam * 0.37f);
        for (int x = 0; x < Nx; x++)
        {
            float px = (x + 0.5f) * Cell;
            CentreY[x] = y0 + a * MathF.Sin(k1 * px + phi1) + 0.3f * a * MathF.Sin(k2 * px + phi2);
            CentreSlope[x] = a * k1 * MathF.Cos(k1 * px + phi1) + 0.3f * a * k2 * MathF.Cos(k2 * px + phi2);
        }
    }

    public float SignedDistance(int x, int y)
    {
        float py = (y + 0.5f) * Cell;
        float s = CentreSlope[x];
        return (py - CentreY[x]) / MathF.Sqrt(1f + s * s);
    }

    private void FillRow(int y)
    {
        long row = (long)y * Nx;
        for (int x = 0; x < Nx; x++)
        {
            float px = (x + 0.5f) * Cell, py = (y + 0.5f) * Cell;
            float s = MathF.Abs(SignedDistance(x, y));
            float zc = 40f - P.pendiente_cauce * px;
            Z[row + x] = zc + Profile(s) + NoiseAt(px, py, s);
        }
    }

    // Height above the valley floor as a function of distance to the centreline.
    private float Profile(float s)
    {
        float halfW = P.ancho_cauce_m * 0.5f;
        if (s < halfW)
        {
            float t = s / halfW;
            return -P.profundidad_cauce_m * (1f - t * t);
        }
        float tanEsc = MathF.Tan(P.pendiente_escarpe_grados * MathF.PI / 180f);
        float drain = MathF.Tan(0.3f * MathF.PI / 180f); // pendiente_drenaje_min_grados
        float h = 0f;
        float lechoEdge = P.ancho_lecho_seco_m * 0.5f;
        float llanuraEdge = lechoEdge + P.ancho_llanura_aluvial_m;
        float rampStep = P.altura_llanura_sobre_cauce_m / tanEsc;
        // lecho (flat) -> ramp -> llanura
        float edge = lechoEdge;
        h += Ramp(s, edge, rampStep, P.altura_llanura_sobre_cauce_m);
        edge = llanuraEdge;
        float cursor = edge;
        for (int i = 0; i < P.niveles_terraza; i++)
        {
            float run = P.altura_escalon_terraza_m / tanEsc;
            h += Ramp(s, cursor, run, P.altura_escalon_terraza_m);
            cursor += run + P.ancho_terraza_m;
        }
        h += drain * MathF.Min(s, cursor); // caida neta hacia el cauce
        if (s > cursor)
        {
            float tanLad = MathF.Tan(P.pendiente_ladera_grados * MathF.PI / 180f);
            h += MathF.Min((s - cursor) * tanLad, P.altura_max_m);
        }
        return h;
    }

    private static float Ramp(float s, float start, float run, float height)
    {
        if (s <= start) return 0f;
        if (s >= start + run) return height;
        float t = (s - start) / run;
        return height * t * t * (3f - 2f * t);
    }

    private float NoiseAt(float px, float py, float s)
    {
        float mask = Smooth01((s - 12f) / 20f);
        if (mask <= 0f) return 0f;
        float n = Value2(px / P.ruido_escala_m, py / P.ruido_escala_m, Seed)
                + 0.5f * Value2(px / (P.ruido_escala_m * 0.5f), py / (P.ruido_escala_m * 0.5f), Seed + 1u);
        float hill = Smooth01((s - 420f) / 300f);
        return mask * (n * P.ruido_amplitud_m + hill * Value2(px / 150f, py / 150f, Seed + 7u) * 6f);
    }

    private static float Smooth01(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }

    private static float Value2(float x, float y, uint seed)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        float a = Lat(xi, yi, seed), b = Lat(xi + 1, yi, seed), c = Lat(xi, yi + 1, seed), d = Lat(xi + 1, yi + 1, seed);
        float u = fx * fx * (3f - 2f * fx), v = fy * fy * (3f - 2f * fy);
        return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v;
    }

    private static float Lat(int x, int y, uint seed)
    {
        uint h = seed + (uint)x * 0x27D4EB2Du + (uint)y * 0x165667B1u;
        h ^= h >> 15; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; h ^= h >> 16;
        return (h & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f;
    }

    public bool IsChannel(int x, int y) => MathF.Abs(SignedDistance(x, y)) <= MathF.Max(P.ancho_cauce_m * 0.5f, Cell * 0.75f);
}

public struct Rng
{
    private uint _s;
    public Rng(uint seed) { _s = seed == 0 ? 0x1234567u : seed; }
    public uint Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
    public float NextFloat() => (Next() & 0xFFFFFF) / (float)0x1000000;
}
