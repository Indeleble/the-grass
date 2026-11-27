// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
using System.Diagnostics;
using static SpikeAgua.Program;

namespace SpikeAgua;

/// <summary>
/// Part B: initial water state without simulating day after day. Priority-flood (Barnes et al. 2014) finds the depressions and
/// their spill levels; the river water level comes from the 1D steady solution at the base flow; the flooded extent is the set
/// of cells connected to the channel whose ground is under the local water level. The result is compared with the explicit 2D run.
/// </summary>
public static class Settle
{
    public sealed class Depressions { public float[] Filled = Array.Empty<float>(); public int Count; public double Volume; public int CountDeep; public double VolumeDeep; public float MaxDepth; }

    /// <summary>Priority-flood without epsilon: filled[i] = lowest level that lets the water out of the domain.</summary>
    public static Depressions PriorityFlood(Terrain t, float minDepth)
    {
        int nx = t.Nx, ny = t.Ny; long n = (long)nx * ny;
        var filled = new float[n]; var closed = new bool[n];
        var pq = new PriorityQueue<int, float>();
        for (int x = 0; x < nx; x++) { Push(x); Push((ny - 1) * nx + x); }
        for (int y = 1; y < ny - 1; y++) { Push(y * nx); Push(y * nx + nx - 1); }
        void Push(int i) { if (closed[i]) return; closed[i] = true; filled[i] = t.Z[i]; pq.Enqueue(i, t.Z[i]); }
        while (pq.TryDequeue(out int c, out float lv))
        {
            int cx = c % nx, cy = c / nx;
            if (cx > 0) Visit(c - 1, lv); if (cx + 1 < nx) Visit(c + 1, lv);
            if (cy > 0) Visit(c - nx, lv); if (cy + 1 < ny) Visit(c + nx, lv);
        }
        void Visit(int i, float lv) { if (closed[i]) return; closed[i] = true; filled[i] = MathF.Max(t.Z[i], lv); pq.Enqueue(i, filled[i]); }
        // depression components (4-connected cells with filled > ground)
        var res = new Depressions { Filled = filled };
        var seen = new bool[n]; var stack = new Stack<int>();
        double a = (double)t.Cell * t.Cell;
        for (long s = 0; s < n; s++)
        {
            if (seen[s] || filled[s] <= t.Z[s]) continue;
            double vol = 0; float maxd = 0; stack.Push((int)s); seen[s] = true;
            while (stack.Count > 0)
            {
                int c = stack.Pop(); float d = filled[c] - t.Z[c]; vol += d * a; if (d > maxd) maxd = d;
                int cx = c % nx, cy = c / nx;
                if (cx > 0) Try(c - 1); if (cx + 1 < nx) Try(c + 1); if (cy > 0) Try(c - nx); if (cy + 1 < ny) Try(c + nx);
            }
            void Try(int i) { if (!seen[i] && filled[i] > t.Z[i]) { seen[i] = true; stack.Push(i); } }
            res.Count++; res.Volume += vol; if (maxd > res.MaxDepth) res.MaxDepth = maxd;
            if (maxd >= minDepth) { res.CountDeep++; res.VolumeDeep += vol; }
        }
        return res;
    }

    /// <summary>Steady river surface from the 1D solution and its connected flooded extent. Returns the depth field.</summary>
    public static float[] SteadyMap(Terrain t, Params p, SectionTable tab, float q, out int sections, out long wetCells, out double volume)
    {
        int stride = p.acoplado.zancada_columnas;
        var river = new River1D(t, tab, stride);
        river.SeedSteady(q);
        sections = river.N;
        long n = (long)t.Nx * t.Ny; var depth = new float[n];
        var queue = new Queue<int>(); var seen = new bool[n];
        float Wse(int x) { int i = Math.Min(river.N - 1, x / stride); return t.BedAt((x + 0.5f) * t.Cell) + river.DepthAt(i); }
        for (int x = 0; x < t.Nx; x++) for (int y = 0; y < t.Ny; y++) if (t.IsChannel(x, y)) { int i = y * t.Nx + x; seen[i] = true; queue.Enqueue(i); depth[i] = MathF.Max(0f, Wse(x) - t.Z[i]); }
        while (queue.Count > 0)
        {
            int c = queue.Dequeue(); int cx = c % t.Nx, cy = c / t.Nx;
            void Nb(int i, int x) { if (seen[i]) return; float d = Wse(x) - t.Z[i]; if (d <= 0f) return; seen[i] = true; depth[i] = d; queue.Enqueue(i); }
            if (cx > 0) Nb(c - 1, cx - 1); if (cx + 1 < t.Nx) Nb(c + 1, cx + 1);
            if (cy > 0) Nb(c - t.Nx, cx); if (cy + 1 < t.Ny) Nb(c + t.Nx, cx);
        }
        wetCells = 0; volume = 0;
        for (long i = 0; i < n; i++) if (depth[i] > p.agua.profundidad_visible_min_m) wetCells++;
        for (long i = 0; i < n; i++) volume += depth[i];
        volume *= (double)t.Cell * t.Cell;
        return depth;
    }

    public static void Run(Args a, Params p0, int th)
    {
        uint seed = (uint)a.Int("seed", 42);
        var p = p0; var ag = p.agua;
        var tab = new SectionTable(p.valle, ag, p.acoplado);
        float q = ag.QPrimavera; // spring base flow without the peak (hidrología, regla 16)
        // ---- B1: time at 4 km (cost map: noise 0.6 m as in the first spike, plus the pond used for the depression test)
        var c = p.coste;
        var sw = Stopwatch.StartNew();
        var pond = new PondFeature { X = c.lado_m * 0.5f, Dy = p.charca.dy_m, R = p.charca.radio_m, Depth = p.charca.profundidad_m };
        var t = new Terrain(c.lado_m, c.celda_m, seed, p.valle, th, pond);
        double tGen = sw.Elapsed.TotalMilliseconds; sw.Restart();
        var dep = PriorityFlood(t, ag.profundidad_visible_min_m);
        double tPf = sw.Elapsed.TotalMilliseconds; sw.Restart();
        var depth = SteadyMap(t, p, tab, q, out int sections, out long wet, out double vol);
        double tMap = sw.Elapsed.TotalMilliseconds;
        Log($"SETTLE-B1 map={c.lado_m} m cell={c.celda_m} m cells={(long)t.Nx * t.Ny:N0} q={F(q, "0.000")} m3/s");
        Log($"  phase generate_terrain_ms={F(tGen, "0")} (not part of the settlement; the generator of this spike is a lower bound)");
        Log($"  phase priority_flood_ms={F(tPf, "0")} depressions={dep.Count:N0} deeper_than_{ag.profundidad_visible_min_m}m={dep.CountDeep:N0} volume_deep_m3={F(dep.VolumeDeep, "0")} max_depth_m={F(dep.MaxDepth, "0.00")}");
        Log($"  phase base_flow_1d_and_flood_map_ms={F(tMap, "0")} sections={sections} wet_cells={wet:N0} wet_area_m2={F(wet * c.celda_m * c.celda_m, "0")} water_volume_m3={F(vol, "0")}");
        Log($"  TOTAL settlement (priority-flood + base flow) = {F((tPf + tMap) / 1000.0, "0.00")} s on 1 thread for the flood-fill and priority-flood (sequential code); criterion <= 60 s (TR-agua-010)");
        // pond: spill level of the depression containing the pond centre vs the geometric rim
        int pcx = (int)(pond.X / t.Cell), pcy = (int)((t.CentreY[pcx] + pond.Dy) / t.Cell); long pi = (long)pcy * t.Nx + pcx;
        Log($"  pond: bottom={F(t.Z[pi], "0.000")} spill_level_from_priority_flood={F(dep.Filled[pi], "0.000")} depth_to_spill_m={F(dep.Filled[pi] - t.Z[pi], "0.000")} (bowl depth {pond.Depth} m on a ground that rises {F(Terrain.Profile(p.valle, MathF.Abs(pond.Dy)) , "0.000")} m)");

        // ---- B2: comparison with the explicit settlement on the 1 km domain (fidelity terrain)
        var f = p.fidelidad;
        var pf = p.WithValle(p.valle.With(f.ruido_amplitud_m, f.jitter_centro_m));
        var tc = new Terrain(f.lado_m, f.celda_cand_m, seed, pf.valle, th);
        sw.Restart();
        var dB = SteadyMap(tc, pf, tab, q, out _, out long wetB, out double volB);
        double msB = sw.Elapsed.TotalMilliseconds;
        var ctl = Helpers.ControlColumns(tc, f.puntos_control_x_m);
        var m = new ExplicitMethod("exp", tc, pf, th, ctl);
        m.Init(q);
        int hours = a.Int("hours", 8); float dt = ag.paso_mundo_s; var series = new List<string>();
        sw.Restart();
        double prevVol = m.TotalVolume();
        for (int s = 1; s <= hours * 3600 / dt; s++)
        {
            m.Advance(dt, q);
            if (s % (int)(3600 / dt) == 0)
            {
                double v = m.TotalVolume();
                series.Add($"t={s * dt / 3600:0}h V={F(v, "0")} dV_h={F(v - prevVol, "0")} Q750={F(m.QAt(2, dt), "0.000")}");
                prevVol = v;
            }
        }
        double msE = sw.Elapsed.TotalMilliseconds;
        foreach (var l in series) Log("  explicit " + l);
        long inter = 0, uni = 0; double absd = 0; long nU = 0; int x0 = (int)(f.margen_borde_m / tc.Cell), x1 = (int)((f.lado_m - f.margen_borde_m) / tc.Cell);
        double vE = 0, vBd = 0;
        for (int y = 0; y < tc.Ny; y++) for (int x = x0; x < x1; x++)
        {
            bool wb = dB[(long)y * tc.Nx + x] > ag.profundidad_visible_min_m, we = m.DepthAt(x, y) > ag.profundidad_visible_min_m;
            if (wb && we) inter++; if (wb || we) { uni++; absd += Math.Abs(dB[(long)y * tc.Nx + x] - m.DepthAt(x, y)); nU++; }
            vE += m.DepthAt(x, y); vBd += dB[(long)y * tc.Nx + x];
        }
        double cellA = (double)tc.Cell * tc.Cell;
        Log($"SETTLE-B2 1 km, {hours} h of explicit water at q={F(q, "0.000")} vs non-explicit map: explicit_ms={F(msE, "0")} map_ms={F(msB, "0.0")} IoU_wet={F(uni == 0 ? 1 : (double)inter / uni, "0.000")} mean_abs_depth_diff_on_union_m={F(nU == 0 ? 0 : absd / nU, "0.000")} volume_map_m3={F(vBd * cellA, "0")} volume_explicit_m3={F(vE * cellA, "0")} ratio={F(vBd / Math.Max(1e-9, vE), "0.000")} wet_area_map_m2={F(wetB * cellA, "0")}");
        // water level along the channel at the control points
        foreach (int cx in ctl)
        {
            var chan = new List<int>(); for (int y = 0; y < tc.Ny; y++) if (tc.IsChannel(cx, y)) chan.Add(y);
            double lE = chan.Average(y => tc.Z[(long)y * tc.Nx + cx] + m.DepthAt(cx, y)), lB = chan.Average(y => tc.Z[(long)y * tc.Nx + cx] + dB[(long)y * tc.Nx + cx]);
            Log($"  level at x={cx * tc.Cell} m: explicit={F(lE, "0.000")} map={F(lB, "0.000")} diff_cm={F(100 * (lB - lE), "0.0")}");
        }
        Log($"SETTLE-B2 explicit cost reference: 4 km explicit settlement needs one day = 1440 steps x ms_per_step (see COST exp primavera); the criterion of regla 16 needs at least dias_estables_asentamiento = 5 days.");
    }
}
