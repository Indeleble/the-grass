// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 ¿qué algoritmo, vecindad y caché sostienen las rutas de 1.000 colonos en 4 M y 16 M de celdas? / Fecha: 2026-12-02
// Routing grid: per-cell slowness, walls on faces, integer directional step cost (Tobler by table).
using Gen;

namespace Rutas;

public sealed class RP
{
    public double velocidad_base_m_s { get; set; } = 1.2;
    public double factor_camino_tierra { get; set; } = 1.25;
    public double[] factor_sustrato { get; set; } = [0.9, 0.8, 0.9, 0.7, 0.9, 0.85]; // index = Gen.Sub (0 unknown, roca, grava, arena, limo, arcilla)
    public double pendiente_max_transitable_grados { get; set; } = 30;
    public double profundidad_vadeable_max_m { get; set; } = 0.5;
    public double profundidad_visible_min_m { get; set; } = 0.02;
    public double factor_vado { get; set; } = 0.4;
    public double freno_veg_max { get; set; } = 0.3;
    public int colonos { get; set; } = 1000;
    public int casas { get; set; } = 250;
    public int puestos { get; set; } = 60;
    public int comedores { get; set; } = 2;
    public int almacenes { get; set; } = 4;
    public double radio_casas_m { get; set; } = 240;
    public double radio_puestos_min_m { get; set; } = 150;
    public double radio_puestos_max_m { get; set; } = 700;
    public int caminos_radiales { get; set; } = 8;
    public double largo_radial_m { get; set; } = 900;
    public int porteador_cada { get; set; } = 7;
    public double paseo_radio_min_m { get; set; } = 30;
    public double paseo_radio_max_m { get; set; } = 250;
    public double monton_suelto_radio_m { get; set; } = 400;
    public int paso_tormenta { get; set; } = 600;
    public int paso_fin_tormenta { get; set; } = 900;
}

public sealed class Nav
{
    public static readonly int[] DX = [1, 1, 0, -1, -1, -1, 0, 1], DY = [0, 1, 1, 1, 0, -1, -1, -1]; // E, SE, S, SW, W, NW, N, NE
    public readonly int W, N;
    public readonly int[] H;            // 0.1 mm (generator units)
    public readonly int[] WaterDepth;   // 0.1 mm
    public readonly ushort[] Slow;      // Q10: 1024 / (f_surface * f_water * f_veg); 0 = cell cannot be entered
    public readonly ushort[] SlowDry;   // Slow before the storm (to restore)
    public readonly byte[] Wall;        // bit0: wall on the east face, bit1: wall on the south face
    public readonly byte[] Road;        // 0 none, 1 dirt road, 2 footbridge deck
    public readonly byte[] Occ;         // 1 building, 2 reserved (door)
    public readonly int[] Off = new int[8];
    public readonly int[] TobInv = new int[2001];
    public readonly long[] K = new long[2];
    public readonly int MaxS, HOrth, HDiag;
    public readonly ushort SlowRoad;
    public readonly RP Rp;
    public bool Storm;

    public Nav(World w, RP rp)
    {
        Rp = rp; W = w.W; N = w.N; H = w.H; WaterDepth = w.WaterDepth.Length == N ? w.WaterDepth : new int[N];
        Slow = new ushort[N]; SlowDry = new ushort[N]; Wall = new byte[N]; Road = new byte[N]; Occ = new byte[N];
        for (int d = 0; d < 8; d++) Off[d] = DY[d] * W + DX[d];
        // Tobler by table (load-time conversion; production would build it with DetMath, ADR-0004)
        int tobMin = int.MaxValue;
        for (int i = 0; i <= 2000; i++)
        {
            double s = (i - 1000) / 1000.0, f = Math.Exp(-3.5 * Math.Abs(s + 0.05)) / Math.Exp(-3.5 * 0.05);
            TobInv[i] = (int)Math.Round(1024 / f); tobMin = Math.Min(tobMin, TobInv[i]);
        }
        K[0] = (long)Math.Round(2000 / rp.velocidad_base_m_s); K[1] = (long)Math.Round(2828 / rp.velocidad_base_m_s);
        MaxS = (int)Math.Floor(Math.Tan(rp.pendiente_max_transitable_grados * Math.PI / 180) * 1000);
        SlowRoad = (ushort)Math.Round(1024 / rp.factor_camino_tierra);
        var veg = new bool[N]; foreach (var pl in w.Plants) veg[pl.Cell] = true;
        int visU = (int)(rp.profundidad_visible_min_m * 10000), fordU = (int)(rp.profundidad_vadeable_max_m * 10000);
        double fmax = rp.factor_camino_tierra;
        for (int k = 0; k < N; k++)
        {
            double f = rp.factor_sustrato[Math.Min((int)w.Capa[k], rp.factor_sustrato.Length - 1)];
            fmax = Math.Max(fmax, f);
            if (veg[k]) f *= 1 - rp.freno_veg_max;
            int dep = WaterDepth[k];
            if (dep > fordU) { Slow[k] = 0; continue; }
            if (dep >= visU) f *= rp.factor_vado;
            Slow[k] = (ushort)Math.Round(1024 / f);
        }
        int sMin = (int)Math.Floor(1024 / fmax);
        HOrth = (int)((K[0] * sMin * tobMin) >> 20); HDiag = (int)((K[1] * sMin * tobMin) >> 20);
    }

    public void Freeze() => Array.Copy(Slow, SlowDry, N);

    /// <summary>Cost in ms of the step from c (x, y) in direction d, or 0 if the step does not exist.</summary>
    public int Step(int c, int x, int y, int d)
    {
        int nx = x + DX[d], ny = y + DY[d];
        if ((uint)nx >= (uint)W || (uint)ny >= (uint)W) return 0;
        int n = ny * W + nx; int s = Slow[n]; if (s == 0) return 0;
        int sp;
        if ((d & 1) == 0)
        {
            switch (d)
            {
                case 0: if ((Wall[c] & 1) != 0) return 0; break;
                case 4: if ((Wall[n] & 1) != 0) return 0; break;
                case 2: if ((Wall[c] & 2) != 0) return 0; break;
                default: if ((Wall[n] & 2) != 0) return 0; break;
            }
            sp = (H[n] - H[c]) / 20;
        }
        else
        {
            int a = Math.Min(y, ny) * W + Math.Min(x, nx);   // top-left cell of the 2x2 block around the corner
            if ((Wall[a] & 3) != 0 || (Wall[a + W] & 1) != 0 || (Wall[a + 1] & 2) != 0) return 0;
            sp = (H[n] - H[c]) * 100 / 2828;
        }
        if (sp > MaxS || sp < -MaxS)
        {
            if (Road[c] == 0 || Road[n] == 0) return 0;
            sp = Math.Clamp(sp, -1000, 1000);
        }
        return (int)((K[d & 1] * s * TobInv[sp + 1000]) >> 20);
    }

    public int Octile(int a, int b)
    {
        int dx = Math.Abs(a % W - b % W), dy = Math.Abs(a / W - b / W);
        return dx > dy ? HOrth * (dx - dy) + HDiag * dy : HOrth * (dy - dx) + HDiag * dx;
    }

    /// <summary>Storm: every cell with visible water becomes impassable and footbridges are cut. Returns the changed cells.</summary>
    public List<int> SetStorm(bool on)
    {
        var ch = new List<int>(); Storm = on;
        for (int k = 0; k < N; k++)
        {
            if (WaterDepth[k] <= 0 && Road[k] != 2) continue;
            ushort v = on ? (ushort)0 : SlowDry[k];
            if (Slow[k] != v) { Slow[k] = v; ch.Add(k); }
        }
        return ch;
    }

    public long Bytes => (long)N * (2 + 2 + 1 + 1 + 1);   // Slow, SlowDry, Wall, Road, Occ (H and WaterDepth belong to terrain and water)
}

public struct Xs
{
    ulong s;
    public Xs(ulong seed) { s = seed * 0x9E3779B97F4A7C15UL + 1; }
    public ulong Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return s; }
    public int Int(int n) => (int)(Next() % (ulong)n);
    public double Dbl() => (Next() >> 11) * (1.0 / (1UL << 53));
}
