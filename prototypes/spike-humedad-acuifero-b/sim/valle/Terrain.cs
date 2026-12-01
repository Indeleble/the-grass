// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
namespace Base.Valle;

/// <summary>
/// Minimal valley generator (from spike-agua-metodo-unico, the version with the monotone bed).
/// The channel bed is flat across the channel and strictly monotone along x: it does not depend on the sampled
/// distance to the centreline, so no cell retains water by a sampling artefact. Optional pond (bowl) and wall (embankment).
/// Deterministic: seed and parameters in, same heights out (rows are independent, so threads do not change the result).
/// </summary>
public sealed class Terrain
{
    public readonly int Nx, Ny;
    public readonly float Cell;
    public readonly float[] Z;
    public readonly float[] CentreY;
    public readonly float[] CentreSlope;
    public readonly ValleParams P;
    public readonly uint Seed;
    public readonly PondFeature? Pond;
    public readonly WallFeature? Wall;
    public readonly float ChannelHalf;

    public Terrain(float sizeM, float cell, uint seed, ValleParams p, int threads, PondFeature? pond = null, WallFeature? wall = null)
    {
        P = p; Seed = seed; Cell = cell; Pond = pond; Wall = wall;
        ChannelHalf = MathF.Max(p.ancho_cauce_m * 0.5f, cell * 0.75f);
        Nx = (int)MathF.Round(sizeM / cell);
        Ny = Nx;
        Z = new float[(long)Nx * Ny];
        CentreY = new float[Nx];
        CentreSlope = new float[Nx];
        BuildCentreline(sizeM);
        var opt = new ParallelOptions { MaxDegreeOfParallelism = threads <= 0 ? Environment.ProcessorCount : threads };
        Parallel.For(0, Ny, opt, FillRow);
    }

    /// <summary>Bed height at world x (monotone decreasing).</summary>
    public float BedAt(float px) => P.cota_origen_m - P.pendiente_cauce * px - P.profundidad_cauce_m;

    private void BuildCentreline(float sizeM)
    {
        var r = new Rng(Seed ^ 0x9E3779B9u);
        float phi1 = r.NextFloat() * 6.2831853f, phi2 = r.NextFloat() * 6.2831853f;
        float y0 = sizeM * 0.5f + (r.NextFloat() - 0.5f) * P.jitter_centro_m;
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

    public bool IsChannel(int x, int y) => MathF.Abs(SignedDistance(x, y)) <= ChannelHalf;

    private void FillRow(int y)
    {
        long row = (long)y * Nx;
        for (int x = 0; x < Nx; x++)
        {
            float px = (x + 0.5f) * Cell, py = (y + 0.5f) * Cell;
            float s = MathF.Abs(SignedDistance(x, y));
            float zc = P.cota_origen_m - P.pendiente_cauce * px;
            float z = s <= ChannelHalf ? zc - P.profundidad_cauce_m : zc + Profile(P, s) + NoiseAt(px, py, s);
            if (Pond != null)
            {
                float dx = px - Pond.X, dy = py - (CentreY[x] + Pond.Dy);
                float r2 = (dx * dx + dy * dy) / (Pond.R * Pond.R);
                if (r2 < 1f) z -= Pond.Depth * (1f - r2);
            }
            if (Wall != null && MathF.Abs(px - Wall.X) < Wall.Width * 0.5f)
                z = MathF.Max(z, BedAt(Wall.X) + Wall.Height);
            Z[row + x] = z;
        }
    }

    /// <summary>Height above the valley floor as a function of the distance to the centreline (channel excluded).</summary>
    public static float Profile(ValleParams P, float s)
    {
        float tanEsc = MathF.Tan(P.pendiente_escarpe_grados * MathF.PI / 180f);
        float drain = MathF.Tan(P.pendiente_drenaje_min_grados * MathF.PI / 180f);
        float h = 0f;
        float lechoEdge = P.ancho_lecho_seco_m * 0.5f;
        float llanuraEdge = lechoEdge + P.ancho_llanura_aluvial_m;
        float rampStep = P.altura_llanura_sobre_cauce_m / tanEsc;
        h += Ramp(s, lechoEdge, rampStep, P.altura_llanura_sobre_cauce_m);
        float cursor = llanuraEdge;
        for (int i = 0; i < P.niveles_terraza; i++)
        {
            float run = P.altura_escalon_terraza_m / tanEsc;
            h += Ramp(s, cursor, run, P.altura_escalon_terraza_m);
            cursor += run + P.ancho_terraza_m;
        }
        h += drain * MathF.Min(s, cursor);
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

    // The noise shapes (12 m / 20 m mask, 420/300 m hill band, 150 m / 6 m hills) are generator internals of the minimal valley, not design values.
    private float NoiseAt(float px, float py, float s)
    {
        float mask = Smooth01((s - 12f) / 20f);
        if (mask <= 0f || P.ruido_amplitud_m <= 0f) return 0f;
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
        float a = Rng.Lattice(xi, yi, seed), b = Rng.Lattice(xi + 1, yi, seed), c = Rng.Lattice(xi, yi + 1, seed), d = Rng.Lattice(xi + 1, yi + 1, seed);
        float u = fx * fx * (3f - 2f * fx), v = fy * fy * (3f - 2f * fy);
        return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v;
    }
}
