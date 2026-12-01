// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7 humedad y acuífero. Fecha: 2026-12-01
// Hydrology default parameters (especificación de hidrología, Parámetros) in kernel units, and a seeded synthetic field.
// Shared with godot/ so both start from the same bytes. Not the terrain generator: the field is a cost/equivalence load.
namespace Base;

public static class Sustratos
{
    public const int Mm = 40; // 1 mm on a 2 m cell = 4 L = 40 u
    public static readonly string[] Nombre = { "grava", "arena", "limo", "arcilla", "roca" };
    // with espesor_capa_m = 1 m: retencion_mm_por_m, k_infiltracion, k_percolacion, k_lateral (mm or mm/day)
    public static readonly double[] Ret = { 40, 60, 180, 200, 5 };
    public static readonly double[] Kinf = { 500, 300, 50, 10, 1 };
    public static readonly double[] Kperc = { 20, 15, 5, 1, 0.5 };
    public static readonly double[] Klat = { 10, 10, 10, 5, 0 };
    public const double CampoFrac = 0.5, SecoFrac = 0.15;
    public static readonly double[] Et0 = { 4, 7, 3, 1 };           // spring, summer, autumn, winter (mm per natural day)
    public static readonly double[] Lluvia = { 80, 18, 120, 80 };   // mm per season
    public static readonly int[] TormentasCa28 = { 5, 2, 5, 5 };    // at most 5 (CA-28) so 10 days per season are valid

    public static void Poner(Celdas c, int i, int s)
    {
        c.Wmax[i] = (uint)(Ret[s] * Mm);
        c.Wc[i] = (uint)(Ret[s] * Mm * CampoFrac);
        c.Wsec[i] = (uint)(Ret[s] * Mm * SecoFrac);
        c.Kinf[i] = F(Kinf[s]);
        c.Kperc[i] = F(Kperc[s]);
        c.Klat[i] = F(Klat[s]);
        c.Fcam[i] = Nucleo.Q;
    }

    /// <summary>mm (per natural day) to fine units f.</summary>
    public static uint F(double mm) => (uint)Math.Round(mm * Mm * Nucleo.Q);

    public static Globales Globales(int estacion) => new()
    {
        Et0 = (int)(Et0[estacion] * Mm), SombraQ = 26214, FtrQ = 52429, MejoraQ = 32768,
    };
}

public static class Campo
{
    /// <summary>Synthetic map: substrate patches of 64 cells, cover patches, a 6-cell river with 0.5 m of water, puddles,
    /// initial moisture 10-60 %, and optionally a storm of rainMm on every cell (whole map wet: the worst day).</summary>
    public static Celdas Crear(int w, int h, uint seed, int rainMm)
    {
        var c = new Celdas(w, h);
        var rng = new Rng(seed);
        for (int y = 0; y < h; y++)
        {
            int rio = w / 2 + (int)(w / 8 * Math.Sin(y * 0.01));
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float n = Rng.Lattice(x / 64, y / 64, seed);
                int s = n < -0.9f ? 4 : n < -0.4f ? 0 : n < 0.1f ? 1 : n < 0.6f ? 2 : 3;
                Sustratos.Poner(c, i, s);
                float v = (Rng.Lattice(x / 32, y / 32, seed ^ 0x9E3779B9u) + 1) * 0.5f;
                c.Cob[i] = (uint)(v * Nucleo.Q);
                c.CobOr[i] = Nucleo.Q / 2;
                c.Tpl[i] = Sustratos.F(v * 3);
                c.Ws[i] = (uint)(c.Wmax[i] * (0.1 + 0.5 * (rng.Next() & 0xFFFF) / 65536.0)) << 16;
                bool enRio = Math.Abs(x - rio) < 3;
                bool charco = (rng.Next() & 0x3FF) == 0;
                c.Lam[i] = enRio ? 500 * Sustratos.Mm : charco ? 20 * Sustratos.Mm : 0;
                c.Lam[i] += rainMm * Sustratos.Mm;
                if (enRio) c.Cob[i] = 0;
            }
        }
        return c;
    }

    public static string HashEstado(Celdas c) => Hash.Combine(Hash.Of(c.Ws), Hash.Of(c.Lam), Hash.Of(c.Pday));

    /// <summary>Per-chunk (16x16) percolation sums, what the aquifer needs from the GPU (61 KB at 4 km).</summary>
    public static long[] SumasPorTrozo(Celdas c)
    {
        int cw = (c.W + 15) / 16, ch = (c.H + 15) / 16;
        var s = new long[cw * ch];
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++) s[(y / 16) * cw + x / 16] += c.Pday[y * c.W + x];
        return s;
    }
}
