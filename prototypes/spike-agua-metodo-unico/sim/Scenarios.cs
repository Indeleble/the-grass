// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
using System.Diagnostics;
using static SpikeAgua.Program;

namespace SpikeAgua;

public static class Scenarios
{
    public static IMethod Make(string spec, Terrain t, Params p, int th, int[] ctl, IEnumerable<(float, float)>? zones = null)
    {
        if (spec == "exp" || spec == "ref") return new ExplicitMethod(spec, t, p, th, ctl);
        if (spec == "imp") return new ImplicitMethod(spec, t, p, th, ctl);
        if (spec == "int") return new IntMethod(spec, t, p, th);
        if (spec.StartsWith("c1:")) return new CoupledMethod(spec, t, p, th, float.Parse(spec[3..], System.Globalization.CultureInfo.InvariantCulture), ctl, zones);
        throw new ArgumentException(spec);
    }

    private static float Hydro(FidelidadParams f, AguaParams a, double hours)
    {
        double t1 = f.horas_calentamiento, t2 = t1 + f.horas_subida, t3 = t2 + f.horas_meseta, t4 = t3 + f.horas_bajada;
        float lo = a.QEstiaje, hi = a.QPico;
        if (hours < t1) return lo;
        if (hours < t2) return lo + (hi - lo) * (float)((hours - t1) / f.horas_subida);
        if (hours < t3) return hi;
        if (hours < t4) return hi - (hi - lo) * (float)((hours - t3) / f.horas_bajada);
        return lo;
    }

    private sealed class FidResult
    {
        public double[][] Q = Array.Empty<double[]>();
        public bool[] WetPlateau = Array.Empty<bool>(), WetEnd = Array.Empty<bool>();
        public List<double> Ms = new();
        public double Closure, Vin, Vout, V0, V1;
        public string Info = "";
    }

    private static bool[] Raster(IMethod m, int r, int cNx, int cNy, int cx0, int cx1, float thr)
    {
        var ras = new bool[(cx1 - cx0) * cNy];
        Parallel.For(0, cNy, cy =>
        {
            for (int cx = cx0; cx < cx1; cx++)
            {
                bool wet;
                if (r == 1) wet = m.DepthAt(cx, cy) > thr;
                else
                {
                    int n = 0;
                    for (int j = 0; j < r; j++) for (int i = 0; i < r; i++) if (m.DepthAt(cx * r + i, cy * r + j) > thr) n++;
                    wet = n * 2 >= r * r;
                }
                ras[cy * (cx1 - cx0) + (cx - cx0)] = wet;
            }
        });
        return ras;
    }

    private static FidResult RunHydrograph(IMethod m, Params p, FidelidadParams f, int[] ctl, int r, int cNx, int cNy, int cx0, int cx1)
    {
        float dt = p.agua.paso_mundo_s;
        int steps = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600.0 / dt);
        int plateauEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600.0 / dt);
        var res = new FidResult { Q = ctl.Select(_ => new double[steps]).ToArray() };
        m.Init(p.agua.QEstiaje);
        res.V0 = m.TotalVolume();
        double vin = 0;
        for (int s = 0; s < steps; s++)
        {
            float q = Hydro(f, p.agua, (s + 0.5) * dt / 3600.0);
            var sw = Stopwatch.StartNew();
            m.Advance(dt, q);
            res.Ms.Add(sw.Elapsed.TotalMilliseconds);
            vin += (double)q * dt;
            for (int k = 0; k < ctl.Length; k++) res.Q[k][s] = m.QAt(k, dt);
            if (s == plateauEnd - 1) res.WetPlateau = Raster(m, r, cNx, cNy, cx0, cx1, p.agua.profundidad_visible_min_m);
        }
        res.WetEnd = Raster(m, r, cNx, cNy, cx0, cx1, p.agua.profundidad_visible_min_m);
        res.V1 = m.TotalVolume();
        var (li, lo) = m.Ledger();
        res.Vin = li; res.Vout = lo;
        res.Closure = Math.Abs(li - lo - (res.V1 - res.V0)) / Math.Max(1.0, li);
        res.Info = m.Info();
        return res;
    }

    private static double Iou(bool[] a, bool[] b)
    {
        long i = 0, u = 0;
        for (int k = 0; k < a.Length; k++) { if (a[k] && b[k]) i++; if (a[k] || b[k]) u++; }
        return u == 0 ? 1.0 : (double)i / u;
    }
    private static long Count(bool[] a) { long n = 0; foreach (var x in a) if (x) n++; return n; }

    private static int CrossStep(double[] q, double level)
    {
        for (int i = 0; i < q.Length; i++) if (q[i] >= level) return i;
        return -1;
    }

    // ---------------------------------------------------------------- A3 (a) and (b): hydrograph fidelity
    public static void Fidelity(Args a, Params p0, int th)
    {
        var f = p0.fidelidad;
        var p = p0.WithValle(p0.valle.With(f.ruido_amplitud_m, f.jitter_centro_m));
        uint seed = (uint)a.Int("seed", 42);
        var specs = a.Str("methods", "exp,imp,c1:0,c1:0.3,c1:1000").Split(',');
        float dt = p.agua.paso_mundo_s;
        Log($"fid domain={f.lado_m} m ref_cell={f.celda_ref_m} cand_cell={f.celda_cand_m} noise={f.ruido_amplitud_m} seed={seed} step={dt}s Qlow={F(p.agua.QEstiaje, "0.000")} Qpeak={F(p.agua.QPico, "0.000")} m3/s");
        int r = (int)Math.Round(f.celda_cand_m / f.celda_ref_m);
        var tc = new Terrain(f.lado_m, f.celda_cand_m, seed, p.valle, th);
        var tr = new Terrain(f.lado_m, f.celda_ref_m, seed, p.valle, th);
        int cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((f.lado_m - f.margen_borde_m) / f.celda_cand_m);
        var ctlC = Helpers.ControlColumns(tc, f.puntos_control_x_m);
        var ctlR = Helpers.ControlColumns(tr, f.puntos_control_x_m);
        // bed monotony check on the channel centre line of the reference
        int back = 0; float prev = float.MaxValue;
        for (int x = 0; x < tr.Nx; x++) { float z = tr.Z[(long)Math.Clamp((int)(tr.CentreY[x] / tr.Cell), 0, tr.Ny - 1) * tr.Nx + x]; if (z > prev + 1e-6f) back++; prev = z; }
        Log($"bed_check ref: counter-slope steps along the centre line = {back} of {tr.Nx}; channel cells across at 0.5 m = {F(p.valle.ancho_cauce_m / f.celda_ref_m, "0")}");

        string cache = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "resultados", "cache", $"ref-fid-{seed}-{f.celda_ref_m}-{f.ruido_amplitud_m}-{dt}.json");
        FidResult rr;
        if (a.Flag("use-cache") && File.Exists(cache))
        {
            rr = System.Text.Json.JsonSerializer.Deserialize<FidResult>(File.ReadAllText(cache), new System.Text.Json.JsonSerializerOptions { IncludeFields = true })!;
            Log($"(reference loaded from cache {Path.GetFileName(cache)})");
        }
        else
        {
            var refM = Make("ref", tr, p, th, ctlR);
            rr = RunHydrograph(refM, p, f, ctlR, r, tc.Nx, tc.Ny, cx0, cx1);
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
            File.WriteAllText(cache, System.Text.Json.JsonSerializer.Serialize(rr, new System.Text.Json.JsonSerializerOptions { IncludeFields = true }));
        }
        Log($"REF ms_per_step median={F(MedianOf(rr.Ms), "0.0")} max={F(rr.Ms.Max(), "0.0")} closure={rr.Closure:0.0e+0} wet_plateau_cells={Count(rr.WetPlateau)} wet_end_cells={Count(rr.WetEnd)} {rr.Info}");
        int warm = (int)Math.Round(f.horas_calentamiento * 3600.0 / dt);
        int plateauEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600.0 / dt);
        var baseQ = ctlR.Select((_, k) => rr.Q[k].Skip(warm - 5).Take(5).Average()).ToArray();
        var peakQ = ctlR.Select((_, k) => rr.Q[k].Max()).ToArray();
        for (int k = 0; k < ctlR.Length; k++)
            Log($"REF control x={f.puntos_control_x_m[k]} m: base={F(baseQ[k], "0.000")} peak={F(peakQ[k], "0.000")} plateau_mean={F(rr.Q[k].Skip(plateauEnd - 20).Take(20).Average(), "0.000")} t50_min_from_rise={F((CrossStep(rr.Q[k], baseQ[k] + 0.5 * (peakQ[k] - baseQ[k])) - warm) * dt / 60.0, "0.0")}");
        foreach (var spec in specs)
        {
            var m = Make(spec, tc, p, th, ctlC);
            var c = RunHydrograph(m, p, f, ctlC, 1, tc.Nx, tc.Ny, cx0, cx1);
            Log($"CAND {spec}: ms_per_step median={F(MedianOf(c.Ms), "0.00")} max={F(c.Ms.Max(), "0.00")} closure={c.Closure:0.0e+0} {c.Info}");
            for (int k = 0; k < ctlC.Length; k++)
            {
                double pk = c.Q[k].Max();
                double plat = c.Q[k].Skip(plateauEnd - 20).Take(20).Average(), platR = rr.Q[k].Skip(plateauEnd - 20).Take(20).Average();
                int cs = CrossStep(c.Q[k], baseQ[k] + 0.5 * (peakQ[k] - baseQ[k]));
                double rms = 0; for (int s = 0; s < c.Q[k].Length; s++) { double d = c.Q[k][s] - rr.Q[k][s]; rms += d * d; }
                rms = Math.Sqrt(rms / c.Q[k].Length) / Math.Max(1e-9, peakQ[k]);
                Log($"  control x={f.puntos_control_x_m[k]} m: peak_err={F(100 * (pk - peakQ[k]) / peakQ[k], "0.0")}% plateau_err={F(100 * (plat - platR) / platR, "0.0")}% t50_min_from_rise={F(cs < 0 ? double.NaN : (cs - warm) * dt / 60.0, "0.0")} rms_rel={F(rms, "0.000")}");
            }
            Log($"  extent plateau: wet_cells_cand={Count(c.WetPlateau)} wet_cells_ref={Count(rr.WetPlateau)} area_cand_m2={F(Count(c.WetPlateau) * f.celda_cand_m * f.celda_cand_m, "0")} area_ref_m2={F(Count(rr.WetPlateau) * f.celda_cand_m * f.celda_cand_m, "0")} IoU={F(Iou(c.WetPlateau, rr.WetPlateau), "0.000")}");
            Log($"  extent end (after recession): area_cand_m2={F(Count(c.WetEnd) * f.celda_cand_m * f.celda_cand_m, "0")} area_ref_m2={F(Count(rr.WetEnd) * f.celda_cand_m * f.celda_cand_m, "0")} IoU={F(Iou(c.WetEnd, rr.WetEnd), "0.000")}");
        }
    }

    // ---------------------------------------------------------------- A3 (c): pond level
    private sealed class PondRun
    {
        public float[] Z = Array.Empty<float>(), D = Array.Empty<float>();
        public int Stride, X0, Y0, W, H; public float Cell;
        public Action<float> Adv = _ => { };
        public Action<long, float> Set = (_, _) => { };
    }

    private static PondRun MakePond(string spec, Terrain t, Params p, int th)
    {
        var pd = p.charca;
        int cxP = (int)(pd.x_m / t.Cell);
        int cyP = (int)((t.CentreY[Math.Clamp(cxP, 0, t.Nx - 1)] + pd.dy_m) / t.Cell);
        int rad = (int)(pd.radio_m / t.Cell) + (int)(10 / t.Cell) + 1;
        var pr = new PondRun { Stride = t.Nx, X0 = cxP - rad, Y0 = cyP - rad, W = 2 * rad + 1, H = 2 * rad + 1, Cell = t.Cell, Z = t.Z };
        if (spec == "exp") { var w = new Water(t.Nx, t.Ny, t.Cell, t.Z, p.agua, th); pr.D = w.D; pr.Adv = s => w.Advance(s, 0); pr.Set = (i, d) => w.SetDepth(i, d); }
        else if (spec == "imp") { var w = new ImplicitWater(t.Nx, t.Ny, t.Cell, t.Z, p.agua, p.implicito, th); pr.D = w.D; pr.Adv = s => w.Advance(s, 0); pr.Set = (i, d) => w.SetDepth(i, d); }
        else if (spec == "c1" || spec == "ref")
        {
            // candidate 1 uses a 2D patch around the depression (a static zone found by the priority-flood of part B); the reference uses the whole grid
            if (spec == "ref") { var w = new Water(t.Nx, t.Ny, t.Cell, t.Z, p.agua, th); pr.D = w.D; pr.Adv = s => w.Advance(s, 0); pr.Set = (i, d) => w.SetDepth(i, d); }
            else
            {
                var z = new float[(long)pr.W * pr.H];
                for (int y = 0; y < pr.H; y++) Array.Copy(t.Z, (long)(pr.Y0 + y) * t.Nx + pr.X0, z, (long)y * pr.W, pr.W);
                var w = new Water(pr.W, pr.H, t.Cell, z, p.agua, th);
                pr.Z = z; pr.D = w.D; pr.Stride = pr.W; pr.X0 = 0; pr.Y0 = 0; pr.Adv = s => w.Advance(s, 0); pr.Set = (i, d) => w.SetDepth(i, d);
            }
        }
        return pr;
    }

    public static void Charca(Args a, Params p0, int th)
    {
        var f = p0.fidelidad; var pd = p0.charca;
        var p = p0.WithValle(p0.valle.With(f.ruido_amplitud_m, f.jitter_centro_m));
        uint seed = (uint)a.Int("seed", 42);
        var specs = a.Str("methods", "ref,exp,imp,c1").Split(',');
        float dt = p.agua.paso_mundo_s; int steps = (int)(pd.horas * 3600 / dt);
        Log($"charca radius={pd.radio_m} m depth={pd.profundidad_m} m initial_level_above_bottom={pd.nivel_inicial_m} m (west half filled) hours={pd.horas} step={dt}s");
        foreach (var spec in specs)
        {
            float cell = spec == "ref" ? f.celda_ref_m : f.celda_cand_m;
            var t = new Terrain(f.lado_m, cell, seed, p.valle, th, new PondFeature { X = pd.x_m, Dy = pd.dy_m, R = pd.radio_m, Depth = pd.profundidad_m });
            var pr = MakePond(spec, t, p, th);
            float minZ = float.MaxValue;
            for (int y = 0; y < pr.H; y++) for (int x = 0; x < pr.W; x++) minZ = MathF.Min(minZ, pr.Z[(long)(pr.Y0 + y) * pr.Stride + pr.X0 + x]);
            float L0 = minZ + pd.nivel_inicial_m;
            double cx0m = (spec == "c1" ? 0 : 0);
            // fill the west half of the bowl up to L0
            float pxCentre = pd.x_m;
            for (int y = 0; y < pr.H; y++) for (int x = 0; x < pr.W; x++)
            {
                long i = (long)(pr.Y0 + y) * pr.Stride + pr.X0 + x;
                float gx = (spec == "c1" ? (int)(pd.x_m / cell) - (pr.W / 2) + x : pr.X0 + x) * cell + cell * 0.5f;
                if (gx < pxCentre && pr.Z[i] < L0) pr.Set(i, L0 - pr.Z[i]);
            }
            double Vol() { double s = 0; for (int y = 0; y < pr.H; y++) for (int x = 0; x < pr.W; x++) s += pr.D[(long)(pr.Y0 + y) * pr.Stride + pr.X0 + x]; return s * cell * cell; }
            double V0 = Vol();
            double Level(out double sd, out long wetCells)
            {
                double s = 0, s2 = 0; long n = 0;
                for (int y = 0; y < pr.H; y++) for (int x = 0; x < pr.W; x++)
                { long i = (long)(pr.Y0 + y) * pr.Stride + pr.X0 + x; if (pr.D[i] > p.agua.profundidad_visible_min_m) { double e = pr.Z[i] + pr.D[i]; s += e; s2 += e * e; n++; } }
                wetCells = n; if (n == 0) { sd = 0; return double.NaN; }
                double m = s / n; sd = Math.Sqrt(Math.Max(0, s2 / n - m * m)); return m;
            }
            double Analytic(double vol)
            {
                double lo = minZ, hi = minZ + 5;
                for (int k = 0; k < 60; k++)
                {
                    double mid = 0.5 * (lo + hi), v = 0;
                    for (int y = 0; y < pr.H; y++) for (int x = 0; x < pr.W; x++) { double d = mid - pr.Z[(long)(pr.Y0 + y) * pr.Stride + pr.X0 + x]; if (d > 0) v += d; }
                    v *= cell * cell; if (v < vol) lo = mid; else hi = mid;
                }
                return 0.5 * (lo + hi);
            }
            var sw = Stopwatch.StartNew(); var line = new List<string>();
            for (int s = 1; s <= steps; s++)
            {
                pr.Adv(dt);
                if (s * dt % 1800 < dt - 1e-3 || s == steps) { double l = Level(out double sd, out long wc); line.Add($"t={F(s * dt / 60, "0")}min level={F(l, "0.0000")} sd={F(sd, "0.0000")} wet={wc} V={F(Vol(), "0.0")}"); }
            }
            double msTot = sw.Elapsed.TotalMilliseconds;
            double lf = Level(out double sdf, out long wcf);
            double la = Analytic(V0);
            Log($"CHARCA {spec} cell={cell} V0={F(V0, "0.0")} m3 Vend={F(Vol(), "0.0")} m3 (loss {F(100 * (V0 - Vol()) / V0, "0.00")}%) level_end={F(lf, "0.0000")} analytic_level_for_V0={F(la, "0.0000")} error_vs_analytic_cm={F(100 * (lf - la), "0.0")} sd_cm={F(100 * sdf, "0.00")} ms_per_step={F(msTot / steps, "0.00")}");
            foreach (var l in line) Log("   " + l);
        }
    }

    // ---------------------------------------------------------------- A3 (d): reservoir behind an embankment
    public static void Embalse(Args a, Params p0, int th)
    {
        var f = p0.fidelidad; var e = p0.embalse;
        var p = p0.WithValle(p0.valle.With(f.ruido_amplitud_m, f.jitter_centro_m));
        uint seed = (uint)a.Int("seed", 42);
        var specs = a.Str("methods", "ref,exp,imp,c1:0.3").Split(',');
        float dt = p.agua.paso_mundo_s; int steps = (int)(e.horas * 3600 / dt);
        float q = p.agua.QPrimavera;
        var wall = new WallFeature { X = e.x_m, Width = e.ancho_m, Height = e.altura_sobre_lecho_m };
        Log($"embalse wall x={e.x_m} m width={e.ancho_m} m crest={e.altura_sobre_lecho_m} m above bed inflow={F(q, "0.000")} m3/s hours={e.horas}; static 2D zone for candidate 1: [{e.zona_2d_x0_m},{e.zona_2d_x1_m}] m");
        foreach (var spec in specs)
        {
            float cell = spec == "ref" ? f.celda_ref_m : f.celda_cand_m;
            var t = new Terrain(f.lado_m, cell, seed, p.valle, th, null, wall);
            var m = Make(spec, t, p, th, Array.Empty<int>(), spec.StartsWith("c1:") ? new[] { (e.zona_2d_x0_m, e.zona_2d_x1_m) } : null);
            m.Init(p.agua.QEstiaje); // same in-bank initial state for every candidate; the spring inflow starts at t = 0
            int cp = (int)(e.punto_nivel_x_m / cell);
            var chan = new List<int>(); for (int y = 0; y < t.Ny; y++) if (t.IsChannel(cp, y)) chan.Add(y);
            var times = new List<double>(); var sw = Stopwatch.StartNew(); var lines = new List<string>();
            for (int s = 1; s <= steps; s++)
            {
                var s1 = Stopwatch.StartNew(); m.Advance(dt, q); times.Add(s1.Elapsed.TotalMilliseconds);
                if (s * dt % 3600 < dt - 1e-3 || s == steps)
                {
                    double lev = chan.Average(y => t.Z[(long)y * t.Nx + cp] + m.DepthAt(cp, y));
                    double extent = 0; int cx0 = (int)(100 / cell), cx1 = (int)(900 / cell);
                    long wet = 0; for (int y = 0; y < t.Ny; y++) for (int x = cx0; x < cx1; x += 1) if (m.DepthAt(x, y) > p.agua.profundidad_visible_min_m) wet++;
                    extent = wet * (double)cell * cell;
                    lines.Add($"t={F(s * dt / 3600, "0.0")}h level_at_{e.punto_nivel_x_m}m={F(lev, "0.000")} wet_area_100_900m_m2={F(extent, "0")} stored_V={F(m.TotalVolume(), "0")} m3");
                }
            }
            Log($"EMBALSE {spec} cell={cell} ms_per_step median={F(MedianOf(times), "0.00")} max={F(times.Max(), "0.00")} {m.Info()}");
            foreach (var l in lines) Log("   " + l);
        }
    }

    // ---------------------------------------------------------------- A1/A2: cost per step on a 4 km map and maximum speed
    public static void Cost(Args a, Params p0, int th)
    {
        var c = p0.coste;
        var p = p0;
        uint seed = (uint)a.Int("seed", 42);
        var specs = a.Str("methods", "exp,imp,c1:0,c1:0.3,c1:1000").Split(',');
        var flows = a.Str("flows", "estiaje,primavera,pico").Split(',');
        float paso = (float)a.Dbl("paso", p.agua.paso_mundo_s);
        int reps = a.Int("reps", 5);
        double warmH = a.Dbl("warm-h", c.horas_calentamiento);
        var pa = p.agua.WithPaso(paso);
        var pp = p.WithAgua(pa);
        var t = new Terrain(a.Int("lado", (int)c.lado_m), a.Dbl("celda", c.celda_m) is double cm ? (float)cm : c.celda_m, seed, p.valle, th);
        Log($"cost map={t.Nx * t.Cell} m cell={t.Cell} m cells={(long)t.Nx * t.Ny:N0} seed={seed} step={paso}s warm={warmH}h measured={c.pasos_medidos} steps x {reps} reps threads={th}");
        double budget = p.presupuesto.MsPorSegundoMax;
        foreach (var spec in specs)
            foreach (var flow in flows)
            {
                float q = flow switch { "estiaje" => pa.QEstiaje, "primavera" => pa.QPrimavera, "pico" => pa.QPico, _ => float.Parse(flow, System.Globalization.CultureInfo.InvariantCulture) };
                var m = Make(spec, t, pp, th, Array.Empty<int>());
                m.Init(q);
                int warm = (int)(warmH * 3600 / paso);
                var swW = Stopwatch.StartNew();
                for (int s = 0; s < warm; s++) m.Advance(paso, q);
                double warmMs = swW.Elapsed.TotalMilliseconds;
                var ms = new List<double>();
                for (int rep = 0; rep < reps; rep++)
                    for (int s = 0; s < c.pasos_medidos; s++) { var sw = Stopwatch.StartNew(); m.Advance(paso, q); ms.Add(sw.Elapsed.TotalMilliseconds); }
                double med = MedianOf(ms), max = ms.Max();
                double steps1x = p.tiempo.PasosPorSegundo(paso, 1);
                double vmax = budget / (med * steps1x), vmaxWorst = budget / (max * steps1x);
                var table = string.Join(" ", p.tiempo.velocidades.Select(v => $"{v}x={F(100 * med * p.tiempo.PasosPorSegundo(paso, v) / 1000.0, "0")}%"));
                Log($"COST {spec} {flow} q={F(q, "0.000")} step={paso}s: ms_per_step median={F(med, "0.00")} max={F(max, "0.00")} warm_ms={F(warmMs, "0")} | cpu_share_of_16_threads(median) {table} | max_speed_median={F(vmax, "0.00")}x max_speed_using_max={F(vmaxWorst, "0.00")}x | {m.Info()}");
            }
    }
}
