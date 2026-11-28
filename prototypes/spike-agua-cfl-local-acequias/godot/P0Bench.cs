// SPIKE — NO PARA PRODUCCIÓN / Pregunta (P0 del estado del arte): ¿qué celda fija la lámina máxima (y los subpasos) en pico y en
// tormenta, y su agua está quieta? / Fecha: 2026-11-27
// Runs G on a LOCAL RenderingDevice (submit + sync per step, same kernels and same lagged substep rule as the render bench, R = 3) and
// reads V, Qx, Qy back at chosen steps. Clock-free: it only reports state, never times.
//   scenario=pico     : pico from the normal-depth channel, `steps` world steps
//   scenario=storm    : estiaje + 20 mm on the runoff patches of `frac`; storm-h=0 puts it in the initial state (as spikes 2–4),
//                       storm-h>0 spreads it as a block hyetogram from step 0
// "Quiet" cell: its fastest face speed |q|/h is below ε_v (and, for the second criterion, its largest free-surface slope towards a wet
// neighbour is below ε_s). The ε are measurement thresholds of this probe, not design values (several are reported).
using Base;
using Base.Valle;

namespace SpikeGodot;

public static class P0Bench
{
    private static string F(double v, string f = "0.###") => Registro.F(v, f);
    private static readonly double[] SpeedEps = { 0.01, 0.03, 0.1 };
    private const double SlopeEps = 2e-4; // below the valley slope (8e-4): a flowing reach does not pass as flat
    private static readonly double[] Bins = { 0.05, 0.1, 0.3, 1, 2, 4, double.MaxValue };

    public static void Run(Args a, Cfg c, Action<string> log)
    {
        uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        string sc = a.Str("scenario", "pico"); int steps = a.Int("steps", sc == "pico" ? 840 : 180); int lag = a.Int("lag", 3);
        var every = new HashSet<int>(a.Str("at", sc == "pico" ? "1,60,120,240,480,840" : "1,2,3,5,10,15,20,30,45,60,90,120,180").Split(',').Select(int.Parse));
        var g = Grid.From(new Terrain(c.coste.lado_m, c.coste.celda_m, seed, c.valle, 16));
        double unit = c.agua.UnitM3, area = (double)g.Cell * g.Cell;
        float q = sc == "pico" ? c.agua.QPico : c.agua.QEstiaje;
        var twin = new IntWater("twin", g, c.agua, 16, Array.Empty<int>()); twin.InitChannel(q);
        double h = a.Dbl("storm-h", 0); float frac = (float)a.Dbl("frac", 1);
        int rainTotal = (int)Math.Round(c.agua.lamina_tormenta_mm * 1e-3 * area / unit), rainSteps = Water2.StormSteps(h, dt);
        Func<int, int, bool>? mask = sc == "storm" ? Water2.RunoffMask(g.Cell, frac, c.tormenta.escala_parche_m, seed) : null;
        if (mask != null && h <= 0) twin.Rain((x, y) => mask(x, y) ? (float)(rainTotal * unit / area) : 0f);
        using var w = new GpuWaterRender(null, g, c.agua, twin.V, lag);
        if (mask != null && h > 0) w.SetRainMask(mask);
        GpuIntWater.GroupsFactor = 0; // launch every tile: the probe is not about cost
        log($"P0 scenario={sc} map={c.coste.lado_m} m cell={g.Cell} q={F(q)} storm_h={(sc == "storm" ? h : -1)} frac={(sc == "storm" ? frac : 0)} rain_units_per_cell={rainTotal} lag={lag} steps={steps} quiet: speed<eps_v (eps_v={string.Join('/', SpeedEps)} m/s); +slope<{SlopeEps} for the 2nd criterion");
        for (int s = 0; s < steps; s++)
        {
            int ru = mask != null && h > 0 ? Water2.HyetoUnits(rainTotal, rainSteps, s) : 0;
            w.RecordStep(dt, q, ru);
            if (every.Contains(s + 1)) Analyze($"step {s + 1}", w, g, c.agua, dt, unit, area, log);
        }
        log($"P0 END steps={w.StepIndex} imbalance_units={w.Imbalance()}");
    }

    private static void Analyze(string tag, GpuWaterRender w, Grid g, AguaP p, float dt, double unit, double area, Action<string> log)
    {
        var v = w.ReadV(); var qx = w.ReadQx(); var qy = w.ReadQy(); int nx = g.Nx, ny = g.Ny; var z = g.Z;
        long n = v.Length; double uToD = unit / area; float hmin = p.profundidad_min_flujo_m; int activeU = (int)Math.Ceiling(p.profundidad_activa_m / uToD);
        var speed = new float[n]; var slope = new float[n];
        int iMax = 0;
        for (long i = 0; i < n; i++)
        {
            if (v[i] > v[iMax]) iMax = (int)i;
            if (v[i] <= 0) continue;
            int x = (int)(i % nx), y = (int)(i / nx); double d = v[i] * uToD, eta = z[i] + d;
            double qm = Math.Abs(qx[i]); if (x > 0) qm = Math.Max(qm, Math.Abs(qx[i - 1])); qm = Math.Max(qm, Math.Abs(qy[i])); if (y > 0) qm = Math.Max(qm, Math.Abs(qy[i - nx]));
            speed[i] = (float)(qm / Math.Max(d, hmin));
            double sm = 0;
            void Nb(long j) { if (v[j] > 0) sm = Math.Max(sm, Math.Abs(z[j] + v[j] * uToD - eta) / g.Cell); }
            if (x > 0) Nb(i - 1); if (x + 1 < nx) Nb(i + 1); if (y > 0) Nb(i - nx); if (y + 1 < ny) Nb(i + nx);
            slope[i] = (float)sm;
        }
        int Sub(double depth) { int k = p.Substeps(dt, g.Cell, (float)depth); return k + (k & 1); }
        double hMax = v[iMax] * uToD;
        log($"P0 {tag}: substeps_used={w.LastN} h_max={F(hMax)} m at ({iMax % nx},{iMax / nx}) bed={F(z[iMax], "0.00")} speed={F(speed[iMax])} m/s slope={slope[iMax]:0.0e+0} -> substeps(h_max)={Sub(hMax)}");
        // the deepest 0.1 % of wet cells: how many of them are quiet
        var wet = new List<int>(); for (long i = 0; i < n; i++) if (v[i] > activeU) wet.Add((int)i);
        var deep = wet.OrderByDescending(i => v[i]).Take(Math.Max(1, wet.Count / 1000)).ToList();
        foreach (double ev in SpeedEps)
        {
            int jm = -1, jm2 = -1; long quietDeepCells = 0, quietDeep1 = 0; double quietDeepVol = 0, totVol = 0;
            for (long i = 0; i < n; i++)
            {
                if (v[i] <= 0) continue; totVol += v[i];
                bool quiet = speed[i] < ev, quiet2 = quiet && slope[i] < SlopeEps;
                if (!quiet && (jm < 0 || v[i] > v[jm])) jm = (int)i;
                if (!quiet2 && (jm2 < 0 || v[i] > v[jm2])) jm2 = (int)i;
                double d = v[i] * uToD;
                if (quiet && d > 0.3) { quietDeepCells++; quietDeepVol += v[i]; if (d > 1) quietDeep1++; }
            }
            double h1 = jm < 0 ? 0 : v[jm] * uToD, h2 = jm2 < 0 ? 0 : v[jm2] * uToD;
            int deepQuiet = deep.Count(i => speed[i] < ev);
            log($"  eps_v={ev}: h_max of moving cells={F(h1)} m at ({(jm < 0 ? "-" : $"{jm % nx},{jm / nx}")}) -> substeps={Sub(h1)} (x{F((double)Sub(hMax) / Sub(h1), "0.00")}) | criterion speed+slope: h_max={F(h2)} -> substeps={Sub(h2)} (x{F((double)Sub(hMax) / Sub(h2), "0.00")}) | quiet & deep (>0.3 m): cells={quietDeepCells:N0} (>1 m: {quietDeep1:N0}) volume={F(100 * quietDeepVol / Math.Max(1, totVol), "0.0")} % | deepest 0.1 % of wet cells quiet: {deepQuiet}/{deep.Count}");
        }
        var cnt = new long[Bins.Length]; var vol = new double[Bins.Length]; double tv = 0;
        foreach (int i in wet) { double d = v[i] * uToD; int b = 0; while (d > Bins[b]) b++; cnt[b]++; vol[b] += v[i]; tv += v[i]; }
        string lab(int b) => b == Bins.Length - 1 ? $">{Bins[b - 1]}" : $"<={Bins[b]}";
        log($"  wet cells (> {p.profundidad_activa_m} m) = {wet.Count:N0}; depth histogram cells/vol%: {string.Join(' ', Enumerable.Range(0, Bins.Length).Select(b => $"{lab(b)}:{cnt[b]:N0}/{F(100 * vol[b] / Math.Max(1, tv), "0.0")}"))}");
        // speed of the cells deeper than 1 m and of those that fix the CFL band (h > 0.8 h_max)
        // the face flow depth the momentum update sees, hf = max(η_i, η_j) − max(z_i, z_j) (same as the kernel); the CFL of the
        // scheme is about sqrt(g·hf) at the faces, while Substeps uses the deepest CELL. A pit full of water behind a rim has hf < h.
        double hfMax = 0; long hfAt = 0;
        void Face(long i, long j)
        {
            if (v[i] <= 0 && v[j] <= 0) return;
            double hf = Math.Max(z[i] + v[i] * uToD, z[j] + v[j] * uToD) - Math.Max(z[i], z[j]);
            if (hf > hfMax) { hfMax = hf; hfAt = i; }
        }
        for (long i = 0; i < n; i++) { int x = (int)(i % nx), y = (int)(i / nx); if (x + 1 < nx) Face(i, i + 1); if (y + 1 < ny) Face(i, i + nx); }
        log($"  face flow depth: hf_max={F(hfMax)} m at ({hfAt % nx},{hfAt / nx}) -> substeps={Sub(hfMax)} (x{F((double)Sub(hMax) / Sub(hfMax), "0.00")} vs cell h_max)");
        // how few cells fix the CFL: depth of the wet cells at high percentiles
        var ds = wet.Select(i => v[i]).OrderBy(u => u).ToArray();
        string Pc(double pc) { double d = ds[Math.Min(ds.Length - 1, (int)(pc * ds.Length))] * uToD; return $"p{pc * 100}={F(d)} m (substeps {Sub(d)})"; }
        if (ds.Length > 0) log($"  wet-cell depth percentiles: {Pc(0.99)} {Pc(0.999)} {Pc(0.9999)} | cells deeper than 1/2/3 m: {ds.Count(u => u * uToD > 1)}/{ds.Count(u => u * uToD > 2)}/{ds.Count(u => u * uToD > 3)}");
        var band = wet.Where(i => v[i] * uToD > 0.8 * hMax).Select(i => (double)speed[i]).OrderBy(x => x).ToList();
        if (band.Count > 0) log($"  CFL band (h > 0.8 h_max): cells={band.Count:N0} speed p10={F(band[band.Count / 10])} median={F(band[band.Count / 2])} p90={F(band[band.Count * 9 / 10])} max={F(band[^1])} m/s");
    }
}
