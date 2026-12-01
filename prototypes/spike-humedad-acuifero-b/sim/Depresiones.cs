// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// Filling of disconnected depressions: explicit water (int, mr) against the non-explicit settlement. The priority-flood comes from
// prototypes/spike-agua-metodo-unico/sim/Settle.cs (catalogue: «Asentamiento no explícito», known defect: it did not fill
// disconnected depressions). Added here: a fill-and-spill pass that routes the rain of each cell down the priority-flood tree and
// pools it per depression (captured = min(capacity, inflow), the excess goes on from the pour point). Simplification: a depression
// with nested sub-basins is filled as one pool (level fill over all its cells).
using System.Diagnostics;

namespace Base;

public static class Depresiones
{
    public sealed class Pools { public float[] Filled = Array.Empty<float>(); public int[] Label = Array.Empty<int>(); public int Count; public double[] Captured = Array.Empty<double>(), Capacity = Array.Empty<double>(); public float[] Depth = Array.Empty<float>(); }

    public static Pools FillSpill(Grid g, Func<int, int, float> rainM)
    {
        int nx = g.Nx, ny = g.Ny, n = nx * ny; float[] Z = g.Z; double a = (double)g.Cell * g.Cell;
        var filled = new float[n]; var closed = new bool[n]; var parent = new int[n]; var order = new int[n]; int no = 0;
        var pq = new PriorityQueue<int, (float, int)>(); int seq = 0;
        void Push(int i, int par, float lv) { closed[i] = true; filled[i] = MathF.Max(Z[i], lv); parent[i] = par; pq.Enqueue(i, (filled[i], seq++)); }
        // the domain edge drains (outlet column and open borders, as the explicit water's outlet only on the east column: the other
        // borders are walls there, so only the east column is a drain here too)
        for (int y = 0; y < ny; y++) Push(y * nx + nx - 1, -1, float.MinValue);
        while (pq.TryDequeue(out int c, out _))
        {
            order[no++] = c; int cx = c % nx, cy = c / nx;
            if (cx > 0 && !closed[c - 1]) Push(c - 1, c, filled[c]); if (cx + 1 < nx && !closed[c + 1]) Push(c + 1, c, filled[c]);
            if (cy > 0 && !closed[c - nx]) Push(c - nx, c, filled[c]); if (cy + 1 < ny && !closed[c + nx]) Push(c + nx, c, filled[c]);
        }
        // depression components (4-connected, filled > ground)
        var label = new int[n]; Array.Fill(label, -1); int count = 0; var st = new Stack<int>();
        for (int s = 0; s < n; s++)
        {
            if (label[s] >= 0 || filled[s] <= Z[s]) continue;
            label[s] = count; st.Push(s);
            while (st.Count > 0)
            {
                int c = st.Pop(), cx = c % nx, cy = c / nx;
                void T(int i) { if (label[i] < 0 && filled[i] > Z[i] && filled[i] == filled[c]) { label[i] = count; st.Push(i); } }
                if (cx > 0) T(c - 1); if (cx + 1 < nx) T(c + 1); if (cy > 0) T(c - nx); if (cy + 1 < ny) T(c + nx);
            }
            count++;
        }
        var cap = new double[count]; var inflow = new double[count]; var first = new int[count]; Array.Fill(first, -1);
        for (int k = 0; k < no; k++) { int c = order[k]; int l = label[c]; if (l >= 0) { cap[l] += (filled[c] - Z[c]) * a; if (first[l] < 0) first[l] = c; } }
        var acc = new double[n];
        for (int k = no - 1; k >= 0; k--)
        {
            int c = order[k]; double w = acc[c] + rainM(c % nx, c / nx) * a; int l = label[c];
            if (l < 0) { if (parent[c] >= 0) acc[parent[c]] += w; continue; }
            inflow[l] += w;
            if (c == first[l])
            {
                double captured = Math.Min(cap[l], inflow[l]), over = inflow[l] - captured; inflow[l] = captured;
                if (parent[c] >= 0) acc[parent[c]] += over;
            }
        }
        // level fill of each pool with its captured volume
        var depth = new float[n]; var cells = new List<int>[count]; for (int l = 0; l < count; l++) cells[l] = new List<int>();
        for (int i = 0; i < n; i++) if (label[i] >= 0) cells[label[i]].Add(i);
        for (int l = 0; l < count; l++)
        {
            var cl = cells[l]; cl.Sort((p, q) => Z[p] != Z[q] ? Z[p].CompareTo(Z[q]) : p.CompareTo(q));
            double vol = inflow[l] / a, sum = 0, level = Z[cl[0]];
            for (int m = 1; m <= cl.Count; m++) { sum += Z[cl[m - 1]]; double lv = (vol + sum) / m; level = lv; if (m == cl.Count || lv <= Z[cl[m]]) break; }
            foreach (int i in cl) depth[i] = (float)Math.Max(0, level - Z[i]);
        }
        return new Pools { Filled = filled, Label = label, Count = count, Captured = inflow, Capacity = cap, Depth = depth };
    }

    public static void Run(Args a, Cfg c, Registro log, int th)
    {
        var d = c.depresiones; var f = c.fidelidad; uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var g = Escenarios.Valley(d.lado_m, d.celda_m, seed, v, th).Clone();
        var terrain = new Base.Valle.Terrain(d.lado_m, d.celda_m, seed, v, th);
        var centres = new List<int>();
        for (int k = 0; k < d.x_charcas_m.Length; k++)
        {
            int cx = (int)(d.x_charcas_m[k] / g.Cell); float cyM = terrain.CentreY[cx] + d.dy_charcas_m[k]; float rr = d.radio_charcas_m[k];
            for (int y = 0; y < g.Ny; y++) for (int x = 0; x < g.Nx; x++)
            {
                float px = (x + 0.5f) * g.Cell, py = (y + 0.5f) * g.Cell, r2 = ((px - d.x_charcas_m[k]) * (px - d.x_charcas_m[k]) + (py - cyM) * (py - cyM)) / (rr * rr);
                if (r2 < 1f) g.Z[y * g.Nx + x] -= d.profundidad_charcas_m[k] * (1f - r2);
            }
            centres.Add((int)(cyM / g.Cell) * g.Nx + cx);
        }
        var specs = a.Str("methods", "int,mr").Split(',');
        foreach (float mm in d.lluvias_mm)
        {
            float rain = mm * 1e-3f;
            var sw = Stopwatch.StartNew(); var pools = FillSpill(g, (x, y) => rain); double msFs = sw.Elapsed.TotalMilliseconds;
            double capTot = 0, capturedTot = 0; int deep = 0;
            for (int l = 0; l < pools.Count; l++) { capTot += pools.Capacity[l]; capturedTot += pools.Captured[l]; }
            var poolOf = centres.Select(cc => pools.Label[cc]).ToArray();
            foreach (var dp in pools.Depth) if (dp > c.agua.profundidad_visible_min_m) deep++;
            log.Line($"DEP 1 km cell={d.celda_m} m rain={mm} mm (100 % runoff, inflow estiaje, {d.horas_drenaje} h): non-explicit fill-spill {F(msFs, "0")} ms, {pools.Count} depressions, capacity {F(capTot, "0")} m3, captured {F(capturedTot, "0")} m3, wet>5cm cells {deep}");
            for (int k = 0; k < poolOf.Length; k++) { int l = poolOf[k]; log.Line($"  pond {k} (r={d.radio_charcas_m[k]} m, depth {d.profundidad_charcas_m[k]} m): pool={l} capacity={F(l >= 0 ? pools.Capacity[l] : 0, "0.0")} m3 captured_nonexplicit={F(l >= 0 ? pools.Captured[l] : 0, "0.0")} m3"); }
            foreach (var spec in specs)
            {
                var m = Escenarios.Make(spec, g, c, th, Array.Empty<float>());
                m.InitChannel(c.agua.QEstiaje);
                m.Rain((x, y) => rain);
                sw.Restart(); int steps = (int)(d.horas_drenaje * 3600 / dt);
                for (int s = 0; s < steps; s++) m.Advance(dt, c.agua.QEstiaje);
                double msE = sw.Elapsed.TotalMilliseconds;
                // per-pond comparison over the pool cells
                double totE = 0, totN = 0; long inter = 0, uni = 0;
                var perPool = new double[pools.Count]; var perPoolN = new double[pools.Count];
                for (int i = 0; i < g.Nx * g.Ny; i++)
                {
                    int l = pools.Label[i]; if (l < 0) continue;
                    float de = m.DepthAt(i % g.Nx, i / g.Nx), dn = pools.Depth[i];
                    perPool[l] += de * g.Cell * g.Cell; perPoolN[l] += dn * g.Cell * g.Cell;
                    bool we = de > c.agua.profundidad_visible_min_m, wn = dn > c.agua.profundidad_visible_min_m; if (we && wn) inter++; if (we || wn) uni++;
                }
                for (int l = 0; l < pools.Count; l++) { totE += perPool[l]; totN += perPoolN[l]; }
                log.Line($"  {spec}: explicit {F(msE / 1000, "0.0")} s; water in all depressions explicit={F(totE, "0")} m3 vs non-explicit={F(totN, "0")} m3 (ratio {F(totE / Math.Max(1e-9, totN), "0.000")}); IoU(>5 cm) over depression cells={F(uni == 0 ? 1 : (double)inter / uni, "0.000")}; imbalance={m.Imbalance()}");
                for (int k = 0; k < poolOf.Length; k++)
                {
                    int l = poolOf[k]; if (l < 0) continue;
                    double lvE = 0, lvN = 0; int ne = 0, nn = 0;
                    for (int i = 0; i < g.Nx * g.Ny; i++) if (pools.Label[i] == l)
                    {
                        float de = m.DepthAt(i % g.Nx, i / g.Nx); if (de > c.agua.profundidad_visible_min_m) { lvE += g.Z[i] + de; ne++; }
                        if (pools.Depth[i] > c.agua.profundidad_visible_min_m) { lvN += g.Z[i] + pools.Depth[i]; nn++; }
                    }
                    log.Line($"    pond {k}: volume explicit={F(perPool[l], "0.0")} non-explicit={F(perPoolN[l], "0.0")} m3 (diff {F(100 * (perPool[l] - perPoolN[l]) / Math.Max(1e-9, perPoolN[l]), "0")} %); level explicit={(ne > 0 ? F(lvE / ne, "0.000") : "dry")} non-explicit={(nn > 0 ? F(lvN / nn, "0.000") : "dry")}");
                }
            }
        }
    }

    private static string F(double v, string f) => Registro.F(v, f);
}
