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
    // SP-6b (synthetic world changes of the day)
    public double factor_barro { get; set; } = 0.6;
    public int paso_crecida { get; set; } = 600;
    public int paso_pico_crecida { get; set; } = 750;
    public int paso_fin_crecida { get; set; } = 900;
    public int crecida_nivel_max_mm { get; set; } = 600;
    public int crecida_orilla_celdas { get; set; } = 30;
    public int crecida_caida_orilla_mm { get; set; } = 20;
    public int crecida_corte_pasarela_mm { get; set; } = 400;
    public int road_sheet_cadence_steps { get; set; } = 15;
    public int paso_camino_terminado { get; set; } = 500;
    public double camino_nuevo_angulo_grados { get; set; } = 32.5;
    public double camino_nuevo_desde_m { get; set; } = 240;
    public double camino_nuevo_largo_m { get; set; } = 400;
    public int flow_field_delay_steps { get; set; } = 30;
    public int flow_field_radius_m { get; set; } = 1000;
    public int routes_max_per_step { get; set; } = 200;
    public int route_work_max_per_step { get; set; } = 0;        // 0 = no work cap
    public int route_work_unit_lower_bound_ms { get; set; } = 0;  // >0: O(1) nominal work = ceil(lower bound / unit)
    public int batch_block_size { get; set; } = 8;
    public int crecida_general_min_sectores { get; set; } = 64;
    public int path_cost_requests_per_round { get; set; } = 4;
    public int path_cost_rounds_max { get; set; } = 3;
    public int path_cost_requests_per_step_max { get; set; } = 32;
    public int puestos_total { get; set; } = 3000;
    public int clases_puesto { get; set; } = 60;
    public int niveles_prioridad { get; set; } = 3;
    public int almacenamientos { get; set; } = 300;
    public int recursos { get; set; } = 10;
    public int plantas { get; set; } = 100000;
    public int zonas_explotacion { get; set; } = 20;
    public int[] pasos_turno { get; set; } = [420, 840];
    public int[] pasos_franja { get; set; } = [360, 420, 780, 840, 1080, 1200, 1260];
    public bool control_vaciado_solo_transitabilidad { get; set; } = false;
    // SP-6c: the stagger of R1 (SP-6d: house-local fields removed, R25)
    public int shift_stagger_steps { get; set; } = 15;       // colonos/trabajo rule 20 (1 = no stagger)
    // SP-6d: leisure chosen around where the colonist is (R25)
    public int leisure_pick { get; set; } = 1;               // 0 ring (F3 with the anchor at the position), 1 N nearest walk points (index per chunk)
    public int leisure_radius_m { get; set; } = 200;         // R
    public int leisure_candidates { get; set; } = 4;         // N
    public int leisure_rmin_m { get; set; } = 30;
    public double leisure_bound_factor { get; set; } = 1.5;  // the bounded search stays within bound_factor * R of the origin
    public int leisure_retries_max { get; set; } = 2;        // after a rejection, choose again (excluding it) up to this many times; then back to the anchor
    public int leisure_legs_max { get; set; } = 4;
    public int leisure_start_step { get; set; } = 1080;
    public int leisure_end_step { get; set; } = 1200;        // the canteen of 20:00 ends the leisure band
    public int leisure_stop_min_steps { get; set; } = 8;     // next leg after delivery: min + u * span
    public int leisure_stop_span_steps { get; set; } = 18;
    public double puesto_dispersion_m { get; set; } = 40;    // each colonist works at a cell within this distance of the door of its workplace
    public int leisure_stagger_steps { get; set; } = 15;     // colonos/ocio rule 8 (1 = no stagger)
    public bool validar_cache { get; set; } = false;   // every cache hit is compared with a fresh search (D7, D12 rule 1)   // negative control: the SP-6 rule (cache kept on cost-only changes)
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

    // ---------------------------------------------------------------- SP-6b: world state that changes the route grid
    public byte[] Sub = [], Veg = [], DistWet = [], Band = [];
    public int[] Floodable = [];
    public bool Mud; public int FloodLevel;          // level in 0.1 mm added to the water depth (flood)
    public long KPerMm1000;                          // ms per 1000 mm at the base speed
    int visU, fordU;

    /// <summary>Prepares the per-cell inputs of the route grid (substrate, vegetation, distance to water) after the colony is painted.</summary>
    public void InitWorld(World w)
    {
        Sub = new byte[N]; Veg = new byte[N]; Band = new byte[N]; DistWet = new byte[N];
        for (int k = 0; k < N; k++) Sub[k] = (byte)Math.Min((int)w.Capa[k], Rp.factor_sustrato.Length - 1);
        foreach (var pl in w.Plants) Veg[pl.Cell] = 1;
        visU = (int)(Rp.profundidad_visible_min_m * 10000); fordU = (int)(Rp.profundidad_vadeable_max_m * 10000);
        KPerMm1000 = (long)Math.Round(1000 / Rp.velocidad_base_m_s);
        // distance (cells, 8-neighbourhood) to the nearest wet cell, capped at the bank width
        int maxD = Rp.crecida_orilla_celdas; Array.Fill(DistWet, (byte)255); var q = new Queue<int>();
        for (int k = 0; k < N; k++) if (WaterDepth[k] > 0) { DistWet[k] = 0; q.Enqueue(k); }
        while (q.Count > 0)
        {
            int c = q.Dequeue(); int x = c % W, y = c / W; int d = DistWet[c]; if (d >= maxD) continue;
            for (int dd = 0; dd < 8; dd++)
            {
                int nx = x + DX[dd], ny = y + DY[dd]; if ((uint)nx >= (uint)W || (uint)ny >= (uint)W) continue;
                int n = ny * W + nx; if (DistWet[n] != 255) continue; DistWet[n] = (byte)(d + 1); q.Enqueue(n);
            }
        }
        var fl = new List<int>(); for (int k = 0; k < N; k++) if (DistWet[k] != 255) fl.Add(k); Floodable = fl.ToArray();
        for (int k = 0; k < N; k++) Band[k] = BandOf(k, 0);
        // sanity: the recomputed grid must equal the grid painted by the generator and the colony
        for (int k = 0; k < N; k++) if (CellSlow(k) != Slow[k]) throw new InvalidOperationException($"route grid recomputation differs at {k}: {CellSlow(k)} vs {Slow[k]}");
    }

    public byte BandOf(int c, int level)
    {
        int dep = DistWet[c] == 0 ? WaterDepth[c] + level : DistWet[c] == 255 ? 0 : level - Rp.crecida_caida_orilla_mm * 10 * DistWet[c];
        return dep > fordU ? (byte)2 : dep >= visU ? (byte)1 : (byte)0;
    }

    /// <summary>Slowness (Q10) of a cell from its inputs: building, footbridge, road, substrate, mud, vegetation and water band.</summary>
    public ushort CellSlow(int c)
    {
        if (Occ[c] == 1) return 0;
        if (Road[c] == 2) return FloodLevel >= Rp.crecida_corte_pasarela_mm * 10 ? (ushort)0 : SlowRoad;
        if (Road[c] == 1) return SlowRoad;
        int b = Band[c]; if (b == 2) return 0;
        double f = Rp.factor_sustrato[Sub[c]];
        if (Mud && (Sub[c] == 4 || Sub[c] == 5)) f *= Rp.factor_barro;
        if (Veg[c] != 0) f *= 1 - Rp.freno_veg_max;
        if (b == 1) f *= Rp.factor_vado;
        return (ushort)Math.Round(1024 / f);
    }

    /// <summary>Load: rebuilds the whole route grid from its inputs (derived data, ADR-0014 D3).</summary>
    public void RebuildAll() { for (int k = 0; k < N; k++) Slow[k] = CellSlow(k); }

    /// <summary>Daily cost change (roads.daily, phase 3): mud on or off. Touches the whole map; returns the number of changed cells.</summary>
    public int SetMud(bool on)
    {
        Mud = on; int n = 0;
        for (int k = 0; k < N; k++) { ushort v = CellSlow(k); if (v != Slow[k]) { Slow[k] = v; n++; } }
        return n;
    }

    /// <summary>Applies changed inputs to the listed cells and returns the changed cells (D3 list 3) in index order.</summary>
    public List<int> Refresh(IEnumerable<int> cells, List<int>? lost = null, List<int>? regained = null)
    {
        var ch = new List<int>();
        foreach (int c in cells)
        {
            ushort v = CellSlow(c); ushort old = Slow[c]; if (v == old) continue;
            Slow[c] = v; ch.Add(c);
            // only the slowness changes here (no walls, no heights): a step stops existing iff its destination cell closes
            if (v == 0) lost?.Add(c); else if (old == 0) regained?.Add(c);
        }
        ch.Sort(); lost?.Sort(); regained?.Sort(); return ch;
    }

    /// <summary>Reading of the water sheet (every road_sheet_cadence_steps): new bands for the floodable cells and the footbridges.
    /// Returns the cells whose route-grid bytes changed, in index order.</summary>
    public List<int> FloodReading(int level, List<int> footbridges, List<int> lost, List<int> regained)
    {
        FloodLevel = level; var touched = new List<int>();
        foreach (int c in Floodable) { byte b = BandOf(c, level); if (b != Band[c]) { Band[c] = b; touched.Add(c); } }
        touched.AddRange(footbridges);
        return Refresh(touched, lost, regained);
    }

    /// <summary>Resets the inputs to the start of the synthetic day (mud from the previous close, no flood, new road unfinished).</summary>
    public void ResetDay(List<int> newRoad, bool mud)
    {
        foreach (int c in newRoad) Road[c] = 0;
        FloodLevel = 0; Mud = mud; foreach (int c in Floodable) Band[c] = BandOf(c, 0);
        RebuildAll();
    }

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
