// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿subrejilla (8/4 m sobre relieve de 2 m) y embalses de nivel horizontal automáticos? / Fecha: 2026-11-27
// Scenario runners copied from prototypes/spike-agua-render-paso-local/sim/Escenarios.cs (catalogue: «Escenarios de fidelidad»,
// «Escenarios de tormenta»; known defects there apply). Changes for this spike:
//  - NO wall-clock results (another session measures time on this machine): cost is counted (substeps, cells·substep, strips·substep)
//    and turned into an ESTIMATE with G's measured throughput (Estimate);
//  - storm spread over hours (exact integer schedule per cell), steady flows, diagonal meander, edits and obstacles.
using Base.Valle;

namespace Base;

/// <summary>A coarse single-resolution IntWater seen on the fine raster (depth by a volume-preserving level fill per coarse cell).</summary>
public sealed class Upscaled : IWater
{
    private readonly IntWater _w; private readonly Grid _fine; private readonly int _f;
    public Upscaled(IntWater w, Grid fine, int f) { _w = w; _fine = fine; _f = f; }
    public IntWater Inner => _w;
    public string Name => _w.Name; public int Threads { get => _w.Threads; set => _w.Threads = value; }
    public void InitChannel(float q) => _w.InitChannel(q);
    public void Advance(float dt, float q) => _w.Advance(dt, q);
    public double QAt(int k) => _w.QAt(k);
    public double TotalVolumeM3() => _w.TotalVolumeM3();
    public long Imbalance() => _w.Imbalance();
    public ulong Hash() => _w.Hash();
    public string Info() => _w.Info();
    public void Rain(Func<int, int, float> f)
    {
        _w.Rain((x, y) => { float s = 0; for (int j = 0; j < _f; j++) for (int i = 0; i < _f; i++) s += f(x * _f + i, y * _f + j); return s / (_f * _f); });
    }
    public float DepthAt(int x, int y)
    {
        int cx = x / _f, cy = y / _f; float d = _w.DepthAt(cx, cy); if (d <= 0) return 0;
        var z = new float[_f * _f]; for (int j = 0; j < _f; j++) for (int i = 0; i < _f; i++) z[j * _f + i] = _fine.Z[(cy * _f + j) * _fine.Nx + cx * _f + i];
        Array.Sort(z); double vol = d * _f * _f, sum = 0, level = z[^1];
        for (int m = 1; m <= z.Length; m++) { sum += z[m - 1]; double l = (vol + sum) / m; if (m == z.Length || l <= z[m]) { level = l; break; } }
        return (float)Math.Max(0, level - _fine.Z[y * _fine.Nx + x]);
    }
}

public static class Escenarios
{
    public static string F(double v, string fmt = "0.###") => Registro.F(v, fmt);

    public static IWater Make(string spec, Grid g, Cfg c, int th, float[] ctlFacesX)
    {
        int[] Ctl(float cell) => ctlFacesX.Length == 0 ? Array.Empty<int>() : Water2.ControlColumns(cell, ctlFacesX);
        SubWater Sub(string name, int f, bool lakes) => new(name, g, c.agua, f, th, Ctl(g.Cell * f), lakes ? c.lagos : null);
        // spike-agua-refinado-local: rl<coarse m>[e][g][all][x] or rlx<factor>[...] (factor on the given grid, e.g. on 0.5 m for the meander);
        // sgx<factor>: plain subgrid with that factor on the given grid. e = also refine on steps; g = no two-level stepping;
        // all = refine every interior cell (framework); x = refine nothing (framework: must equal sg).
        if (spec.StartsWith("rl") || spec.StartsWith("sgx"))
        {
            string rest = spec[2..]; int f;
            if (rest.StartsWith('x')) { f = rest[1] - '0'; rest = rest[2..]; }
            else { int nd = 0; while (nd < rest.Length && char.IsDigit(rest[nd])) nd++; f = (int)MathF.Round(int.Parse(rest[..nd]) / g.Cell); rest = rest[nd..]; }
            var s = Sub(spec, f, false);
            if (spec.StartsWith("sgx")) return s;
            var rc = new SubWater.RefineCfg
            {
                Barrier = rest.Contains('x') ? float.PositiveInfinity : c.refinado.umbral_barrera_m,
                Step = rest.Contains('e') ? c.refinado.umbral_escalon_m : float.PositiveInfinity,
                Global = rest.Contains('g'),
                All = rest.Contains("all"),
            };
            s.EnableRefinement(rc);
            return s;
        }
        switch (spec)
        {
            case "ref": return new RefWater("ref", g, c.agua, th, Ctl(g.Cell));
            case "int": return new IntWater("int", g, c.agua, th, Ctl(g.Cell));
            case "int8":
                {
                    int f = (int)MathF.Round(8f / g.Cell); var gc = g.Aggregate(f);
                    return new Upscaled(new IntWater("int8", gc, c.agua, th, Ctl(gc.Cell)), g, f);
                }
            case "sg2": return Sub("sg2", 1, false);   // F = 1: must equal int
            case "sg4": return Sub("sg4", 2, false);   // A, 4 m
            case "sg8": return Sub("sg8", 4, false);   // A, 8 m
            case "lag2": return Sub("lag2", 1, true);  // B on 2 m
            case "lag4": return Sub("lag4", 2, true);  // C (A 4 m + B)
            case "lag8": return Sub("lag8", 4, true);  // C (A 8 m + B)
            // variant added after the first storm measurement: friction/path depth along the strip (Volp-like)
            case "sg8v": { var s = Sub("sg8v", 4, false); s.FrictionDepth = true; return s; }
            case "sg4v": { var s = Sub("sg4v", 2, false); s.FrictionDepth = true; return s; }
            case "lag8v": { var s = Sub("lag8v", 4, true); s.FrictionDepth = true; return s; }
            case "lag4v": { var s = Sub("lag4v", 2, true); s.FrictionDepth = true; return s; }
            // mitigation 1 of the subgrid risk (2026-11-28): obstacles also raise the crest of the nearest coarse face strips
            case "sg8s": { var s = Sub("sg8s", 4, false); s.SnapWalls = true; return s; }
            case "sg4s": { var s = Sub("sg4s", 2, false); s.SnapWalls = true; return s; }
            case "sg8vs": { var s = Sub("sg8vs", 4, false); s.FrictionDepth = true; s.SnapWalls = true; return s; }
            case "sg4vs": { var s = Sub("sg4vs", 2, false); s.FrictionDepth = true; s.SnapWalls = true; return s; }
            // mitigation 1b (2026-11-28, after the diagonal wall leaked with snapping): coarse cells holding an obstacle are sealed
            case "sg8w": { var s = Sub("sg8w", 4, false); s.SealCells = true; return s; }
            case "sg4w": { var s = Sub("sg4w", 2, false); s.SealCells = true; return s; }
            default: throw new ArgumentException(spec);
        }
    }

    public static Grid Valley(float side, float cell, uint seed, ValleParams v, int th) => Grid.From(new Terrain(side, cell, seed, v, th));

    // ------------------------------------------------------------------ algorithmic cost and its GPU ESTIMATE
    /// <summary>Work of one step: substeps, cells·substep the kernel visits (tiles × T², minus node-interior cells), strips per face.</summary>
    public readonly record struct Work(int Substeps, long Cells, long Open, int F, float Hmax, string Extra, bool Fric = false, long Fine = 0, long Strips = 0, int R = 1)
    {
        /// <summary>Local refinement (fixed before measuring): + refined fine cells·substep × 1 + interface strips·substep × 1/3.</summary>
        public double EquivalentRl => Equivalent + Fine + Strips / 3.0;
        /// <summary>Equivalent 2 m cells·substep of G: a coarse cell does 2F strip faces + 1 volume + 1 table look-up against 2 + 1 of a
        /// 2 m cell, so k = (2F + 3)/3 (1 for F = 1). Fixed before measuring. The path-depth variant adds F fine reads per strip:
        /// k = (2F + 2F² + 3)/3.</summary>
        public double Equivalent => F == 0 ? Cells : F == 1 ? Open : Open * (2.0 * F + (Fric ? 2.0 * F * F : 0) + 3.0) / 3.0;
    }

    public static Work WorkOf(IWater m) => m switch
    {
        IntWater w => new Work(w.SubstepsLastStep, w.CellSubstepsLastStep, w.CellSubstepsLastStep, 0, w.DepthOfUnits(w.MaxUnits()), ""),
        Upscaled u => new Work(u.Inner.SubstepsLastStep, u.Inner.CellSubstepsLastStep, u.Inner.CellSubstepsLastStep, 0, 0, "(8 m aggregated: 1 coarse cell = 1 unit of work)"),
        SubWater s => new Work(s.SubstepsLastStep, s.CellSubstepsLastStep, s.OpenCellSubstepsLastStep, s.F, s.HmaxLastStep,
            s.St.Nodes > 0 || s.Name.StartsWith("lag") ? $"nodes={s.St.Nodes} node_cells={s.St.NodeCells} transitions={s.St.Transitions} broken={s.St.Broken} hmax_all={F(s.St.HmaxIfAllCells, "0.00")} node_ops={s.St.NodeOpsLastStep}"
            : s.Rf != null ? $"r={s.RfR} n_fine={s.RfNf} h_fine={F(s.RfHf, "0.00")} fine_cs={s.FineCellSubstepsLastStep:N0} strip_cs={s.StripSubstepsLastStep:N0}" : "",
            s.FrictionDepth, s.FineCellSubstepsLastStep, s.StripSubstepsLastStep, s.RfR),
        _ => default
    };

    /// <summary>ESTIMATE, not measured: G ≈ 5·10⁹ cells·substep/s (storm, spike 3/4); band ×1–×1.5 for table look-ups and strips.</summary>
    public static string Estimate(double equivalent)
    {
        double ms = equivalent / 5e9 * 1000, msHi = ms * 1.5;
        return $"EST_gpu_ms={F(ms, "0.00")}-{F(msHi, "0.00")} EST_speed={F(40 / msHi, "0.0")}-{F(40 / ms, "0.0")}x";
    }

    public static string SummOf(List<Work> w) => Summ(w, "");

    private static string Summ(List<Work> w, string label)
    {
        if (w.Count == 0) return "";
        var eq = w.Select(x => x.EquivalentRl).ToList(); var ss = w.Select(x => (double)x.Substeps).ToList();
        int iMax = eq.IndexOf(eq.Max());
        return $"{label}: substeps median={F(Banco.Mediana(ss), "0")} max={F(ss.Max(), "0")} | cells·substep median={F(Banco.Mediana(w.Select(x => (double)x.Cells).ToList()), "0")} | equivalent G work median={F(Banco.Mediana(eq) / 1e6, "0.00")} M max={F(eq.Max() / 1e6, "0.00")} M | median {Estimate(Banco.Mediana(eq))} | worst {Estimate(eq.Max())} | at_worst: substeps={w[iMax].Substeps} hmax={F(w[iMax].Hmax, "0.000")} {w[iMax].Extra}"
            + (w.Any(x => x.Fine > 0) ? $" | coarse open·substep median={F(Banco.Mediana(w.Select(x => (double)x.Open).ToList()) / 1e6, "0.00")} M fine·substep median={F(Banco.Mediana(w.Select(x => (double)x.Fine).ToList()) / 1e6, "0.00")} M strips·substep median={F(Banco.Mediana(w.Select(x => (double)x.Strips).ToList()) / 1e6, "0.00")} M r median={F(Banco.Mediana(w.Select(x => (double)x.R).ToList()), "0")} max={w.Max(x => x.R)}" : "");
    }

    public static void Coste(Args a, Cfg c, Registro log, int th)
    {
        var k = c.coste; uint seed = a.UInt("seed", 42);
        var specs = a.Str("methods", "sg8,sg4").Split(',');
        var flows = a.Str("flows", "estiaje,primavera,pico").Split(',');
        int steps = a.Int("steps", k.pasos_medidos);
        double warmH = a.Dbl("warm-h", k.horas_calentamiento);
        float side = (float)a.Dbl("lado", k.lado_m), dt = c.agua.paso_mundo_s;
        var g = Valley(side, k.celda_m, seed, c.valle, th);
        log.Line($"COSTE map={side} m fine cell={k.celda_m} m cells={(long)g.Nx * g.Ny:N0} seed={seed} step={dt}s warm={warmH}h measured={steps} threads={th} (counts, no wall clock)");
        foreach (var spec in specs)
            foreach (var flow in flows)
            {
                float q = c.agua.Flow(flow);
                var m = Make(spec, g, c, th, Array.Empty<float>());
                if (m is SubWater sw0) log.Line($"  tables {spec}: cpu_bytes={sw0.MemoryBytes():N0} gpu_bytes(sorted beds + strip beds)={sw0.TableBytesGpu():N0}");
                m.InitChannel(q);
                int warm = (int)(warmH * 3600 / dt);
                for (int s = 0; s < warm; s++) m.Advance(dt, q);
                var w = new List<Work>();
                for (int s = 0; s < steps; s++) { if (s == steps - 1 && m is SubWater sd && a.Flag("diag")) sd.Diag = true; m.Advance(dt, q); w.Add(WorkOf(m)); }
                log.Line($"COSTE {spec} {flow} q={F(q, "0.000")} " + Summ(w, "") + $" | balance={m.Imbalance()} hash=0x{m.Hash():X16}");
                if (m is SubWater sp && sp.Diag) log.Line($"  few-cells CFL {spec} {flow} last step: {sp.St.DiagPct}");
            }
    }

    // ------------------------------------------------------------------ hydrograph fidelity against the 0.5 m reference (1 km valley)
    private static float Hydro(FidelidadP f, AguaP a, double h)
    {
        double t1 = f.horas_calentamiento, t2 = t1 + f.horas_subida, t3 = t2 + f.horas_meseta, t4 = t3 + f.horas_bajada;
        float lo = a.QEstiaje, hi = a.QPico;
        if (h < t1) return lo; if (h < t2) return lo + (hi - lo) * (float)((h - t1) / f.horas_subida);
        if (h < t3) return hi; if (h < t4) return hi - (hi - lo) * (float)((h - t3) / f.horas_bajada);
        return lo;
    }

    public sealed class Run { public double[][] Q = Array.Empty<double[]>(); public bool[] WetA = Array.Empty<bool>(), WetB = Array.Empty<bool>(), WetA1 = Array.Empty<bool>(); public double V1, VA; public string Info = ""; public long Imbalance; public ulong Hash; }

    public static bool[] Raster(IWater m, int r, int nx, int ny, int x0, int x1, float thr)
    {
        var ras = new bool[(x1 - x0) * ny];
        Parallel.For(0, ny, new ParallelOptions { MaxDegreeOfParallelism = 4 }, y =>
        {
            for (int x = x0; x < x1; x++)
            {
                int n = 0; for (int j = 0; j < r; j++) for (int i = 0; i < r; i++) if (m.DepthAt(x * r + i, y * r + j) > thr) n++;
                ras[y * (x1 - x0) + x - x0] = n * 2 >= r * r;
            }
        });
        return ras;
    }

    public static double Iou(bool[] a, bool[] b) { long i = 0, u = 0; for (int k = 0; k < a.Length; k++) { if (a[k] && b[k]) i++; if (a[k] || b[k]) u++; } return u == 0 ? 1 : (double)i / u; }
    public static long Count(bool[] a) => a.LongCount(x => x);

    private static ValleParams FidValley(Args a, Cfg c, out string tag)
    {
        var f = c.fidelidad; float? amp = a.Flag("amp") ? (float)a.Dbl("amp", 0) : null, lam = a.Flag("lambda") ? (float)a.Dbl("lambda", 0) : null;
        float jit = (float)a.Dbl("jitter", f.jitter_centro_m);
        tag = (amp.HasValue ? $"-a{amp}" : "") + (lam.HasValue ? $"-l{lam}" : "") + (jit != f.jitter_centro_m ? $"-j{jit}" : "");
        return c.valle.With(f.ruido_amplitud_m, jit, amp, lam);
    }

    public static void Fidelidad(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; uint seed = a.UInt("seed", 42);
        var v = FidValley(a, c, out string tag);
        var specs = a.Str("methods", "int,int8,sg8,sg4").Split(',');
        float dt = c.agua.paso_mundo_s;
        int steps = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600 / dt);
        int warm = (int)Math.Round(f.horas_calentamiento * 3600 / dt), platEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600 / dt);
        int riseEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida) * 3600 / dt);
        var gc = Valley(f.lado_m, f.celda_cand_m, seed, v, th);
        int r = (int)MathF.Round(f.celda_cand_m / f.celda_ref_m), cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((f.lado_m - f.margen_borde_m) / f.celda_cand_m);
        log.Line($"FID 1 km valley seed={seed} amp={v.sinuosidad_amplitud_m} lambda={v.sinuosidad_longitud_onda_m} jitter={v.jitter_centro_m} ref={f.celda_ref_m} m faces={string.Join('/', f.caras_control_x_m)} m Qlow={F(c.agua.QEstiaje, "0.000")} Qpeak={F(c.agua.QPico, "0.000")} steps={steps} criteria: IoU>={f.iou_min} peak_err<={f.error_pico_max * 100}%");
        Run RunOne(IWater m, int rr, int nx, int ny)
        {
            var res = new Run { Q = f.caras_control_x_m.Select(_ => new double[steps]).ToArray() };
            m.InitChannel(c.agua.QEstiaje);
            for (int s = 0; s < steps; s++)
            {
                float q = Hydro(f, c.agua, (s + 0.5) * dt / 3600.0);
                m.Advance(dt, q);
                for (int k = 0; k < res.Q.Length; k++) res.Q[k][s] = m.QAt(k);
                if (s == riseEnd - 1) res.WetA1 = Raster(m, rr, nx, ny, cx0, cx1, c.agua.profundidad_visible_min_m);
                if (s == platEnd - 1) { res.WetA = Raster(m, rr, nx, ny, cx0, cx1, c.agua.profundidad_visible_min_m); res.VA = m.TotalVolumeM3(); }
            }
            res.WetB = Raster(m, rr, nx, ny, cx0, cx1, c.agua.profundidad_visible_min_m);
            res.V1 = m.TotalVolumeM3(); res.Info = m.Info(); res.Imbalance = m.Imbalance(); res.Hash = m.Hash();
            return res;
        }
        string cache = Path.Combine("resultados", "cache", $"ref-fid-{seed}-{f.celda_ref_m}-{f.ruido_amplitud_m}-{dt}{tag}.json");
        Run rr;
        var jo = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        string refSpec = a.Str("ref", "ref");
        if (refSpec != "ref") { rr = RunOne(Make(refSpec, gc, c, th, f.caras_control_x_m), 1, gc.Nx, gc.Ny); log.Line($"(reference = {refSpec} on the {f.celda_cand_m} m grid)"); }
        else if (File.Exists(cache) && !a.Flag("no-cache")) { rr = System.Text.Json.JsonSerializer.Deserialize<Run>(File.ReadAllText(cache), jo)!; log.Line($"(reference from cache {cache})"); }
        else
        {
            var gr = Valley(f.lado_m, f.celda_ref_m, seed, v, th);
            rr = RunOne(Make("ref", gr, c, th, f.caras_control_x_m), r, gc.Nx, gc.Ny);
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!); File.WriteAllText(cache, System.Text.Json.JsonSerializer.Serialize(rr, jo));
        }
        log.Line($"REF wet_plateau={Count(rr.WetA)} wet_end={Count(rr.WetB)} vol_plateau_m3={F(rr.VA, "0")} vol_end_m3={F(rr.V1, "0")} {rr.Info}");
        var baseQ = rr.Q.Select(q => q.Skip(warm - 5).Take(5).Average()).ToArray(); var peakQ = rr.Q.Select(q => q.Max()).ToArray();
        int Cross(double[] q, double lv) { for (int i = 0; i < q.Length; i++) if (q[i] >= lv) return i; return -1; }
        for (int k = 0; k < rr.Q.Length; k++) log.Line($"REF face x={f.caras_control_x_m[k]}: base={F(baseQ[k], "0.000")} peak={F(peakQ[k], "0.000")} t50_min={F((Cross(rr.Q[k], baseQ[k] + 0.5 * (peakQ[k] - baseQ[k])) - warm) * dt / 60, "0")}");
        foreach (var spec in specs)
        {
            // spec@cell (spike-agua-refinado-local, meander): the method on a grid of that cell, rasterised to the candidate grid
            // spec+c4: channel raster carved 4-connected (diagonal-only channel contacts get the shared side cell lowered to channel bed)
            // spec+w: channel raster widened on diagonal reaches by |cos θ| + |sin θ| (face-connected width = real width)
            Run cr; string sp = spec; bool carve = sp.EndsWith("+c4"), widen = sp.EndsWith("+w"); if (carve) sp = sp[..^3]; if (widen) sp = sp[..^2];
            float cl = sp.Contains('@') ? float.Parse(sp.Split('@')[1], System.Globalization.CultureInfo.InvariantCulture) : f.celda_cand_m;
            var gx = cl == f.celda_cand_m ? gc : Valley(f.lado_m, cl, seed, v, th);
            if (carve) { gx = Carve4(gx, out int added); log.Line($"(carve4 {spec}: {added} cells added to the channel raster)"); }
            if (widen) { gx = WidenDiagonal(new Terrain(f.lado_m, cl, seed, v, th), out int added); log.Line($"(widen {spec}: {added} cells added to the channel raster)"); }
            cr = RunOne(Make(sp.Split('@')[0], gx, c, th, f.caras_control_x_m), (int)MathF.Round(f.celda_cand_m / cl), gc.Nx, gc.Ny);
            double worst = 0;
            log.Line($"CAND {spec}: balance={cr.Imbalance} hash=0x{cr.Hash:X16} vol_plateau_m3={F(cr.VA, "0")} vol_end_m3={F(cr.V1, "0")} {cr.Info}");
            for (int k = 0; k < cr.Q.Length; k++)
            {
                double pk = cr.Q[k].Max(), err = (pk - peakQ[k]) / peakQ[k]; worst = Math.Max(worst, Math.Abs(err));
                int cs = Cross(cr.Q[k], baseQ[k] + 0.5 * (peakQ[k] - baseQ[k]));
                log.Line($"  face x={f.caras_control_x_m[k]}: peak_err={F(100 * err, "0.0")}% t50_min={F(cs < 0 ? double.NaN : (cs - warm) * dt / 60, "0")}");
            }
            double iouA = Iou(cr.WetA, rr.WetA), iouB = Iou(cr.WetB, rr.WetB);
            string rise = rr.WetA1.Length == cr.WetA1.Length && rr.WetA1.Length > 0 ? $" | end of rise IoU={F(Iou(cr.WetA1, rr.WetA1), "0.000")}" : "";
            log.Line($"  extent plateau IoU={F(iouA, "0.000")} (cand {Count(cr.WetA)} / ref {Count(rr.WetA)} cells){rise} | after recession IoU={F(iouB, "0.000")} (cand {Count(cr.WetB)} / ref {Count(rr.WetB)}) | max|peak_err|={F(100 * worst, "0.0")}% -> {(iouA >= f.iou_min && worst <= f.error_pico_max ? "MEETS" : "FAILS")} the fidelity criteria");
        }
    }

    /// <summary>
    /// Meander candidate (spike-agua-refinado-local, 2026-11-28): where two channel cells touch only at a corner, the side cell with the lower
    /// bed joins the channel at the higher of the two channel beds (so the channel conducts through faces; no new low point).
    /// </summary>
    public static Grid Carve4(Grid g, out int added)
    {
        var z = (float[])g.Z.Clone(); var ch = (byte[])g.Channel.Clone(); int nx = g.Nx, ny = g.Ny; added = 0;
        for (int y = 0; y < ny; y++) for (int x = 0; x + 1 < nx; x++)
            {
                int i = y * nx + x; if (g.Channel[i] == 0) continue;
                foreach (int dy in new[] { -1, 1 })
                {
                    int y2 = y + dy; if (y2 < 0 || y2 >= ny) continue;
                    int j = y2 * nx + x + 1, a = y * nx + x + 1, b = y2 * nx + x;
                    if (g.Channel[j] == 0 || ch[a] == 1 || ch[b] == 1) continue;
                    int s = g.Z[a] <= g.Z[b] ? a : b;
                    z[s] = MathF.Min(z[s], MathF.Max(g.Z[i], g.Z[j])); ch[s] = 1; added++;
                }
            }
        return new Grid(nx, ny, g.Cell, z, ch, g.P);
    }

    /// <summary>Meander candidate: a channel at angle θ to the grid crosses x and y faces; widen its raster half-width by |cos θ| + |sin θ| so
    /// the face-connected width matches the real width (cells added at the channel bed of their column).</summary>
    public static Grid WidenDiagonal(Terrain t, out int added)
    {
        var g = Grid.From(t); var z = (float[])g.Z.Clone(); var ch = (byte[])g.Channel.Clone(); int nx = g.Nx, ny = g.Ny; added = 0;
        for (int x = 0; x < nx; x++)
        {
            float th = MathF.Atan(MathF.Abs(t.CentreSlope[x])), half = t.ChannelHalf * (MathF.Cos(th) + MathF.Sin(th));
            float bed = t.P.cota_origen_m - t.P.pendiente_cauce * (x + 0.5f) * g.Cell - t.P.profundidad_cauce_m;
            for (int y = 0; y < ny; y++)
            {
                int i = y * nx + x; if (ch[i] == 1 || MathF.Abs(t.SignedDistance(x, y)) > half) continue;
                z[i] = MathF.Min(z[i], bed); ch[i] = 1; added++;
            }
        }
        return new Grid(nx, ny, g.Cell, z, ch, g.P);
    }

    // ------------------------------------------------------------------ steady flow (estiaje, primavera) against the 0.5 m reference
    public static void FidFlujo(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; uint seed = a.UInt("seed", 42);
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var specs = a.Str("methods", "int,int8,sg8,sg4").Split(',');
        float dt = c.agua.paso_mundo_s; float hours = (float)a.Dbl("horas", c.subrejilla.flujo_horas);
        int steps = (int)Math.Round(hours * 3600 / dt), last = (int)Math.Round(3600 / dt);
        var gc = Valley(f.lado_m, f.celda_cand_m, seed, v, th);
        int r = (int)MathF.Round(f.celda_cand_m / f.celda_ref_m), cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((f.lado_m - f.margen_borde_m) / f.celda_cand_m);
        var thr = new[] { c.agua.profundidad_visible_min_m, 0.01f };
        var jo = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        foreach (var flow in a.Str("flows", "estiaje,primavera").Split(','))
        {
            float q = c.agua.Flow(flow);
            log.Line($"FLUJO {flow} q={F(q, "0.000")} constant for {hours} h from the in-bank state, 1 km, extent at the end");
            (bool[][] wet, double vol, double[] qm, string info, long imb) RunOne(IWater m, int rr)
            {
                var acc = new double[f.caras_control_x_m.Length];
                m.InitChannel(q);
                for (int s = 0; s < steps; s++) { m.Advance(dt, q); if (s >= steps - last) for (int k = 0; k < acc.Length; k++) acc[k] += m.QAt(k) / last; }
                return (thr.Select(t => Raster(m, rr, gc.Nx, gc.Ny, cx0, cx1, t)).ToArray(), m.TotalVolumeM3(), acc, m.Info(), m.Imbalance());
            }
            string cache = Path.Combine("resultados", "cache", $"ref-flujo-{seed}-{flow}-{f.ruido_amplitud_m}-{hours}.json");
            (bool[][] wet, double vol, double[] qm, string info, long imb) rf;
            if (File.Exists(cache)) { var o = System.Text.Json.JsonSerializer.Deserialize<FlujoRef>(File.ReadAllText(cache), jo)!; rf = (o.Wet, o.Vol, o.Qm, o.Info, 0); log.Line($"(reference from cache {cache})"); }
            else
            {
                var gr = Valley(f.lado_m, f.celda_ref_m, seed, v, th);
                rf = RunOne(Make("ref", gr, c, th, f.caras_control_x_m), r);
                Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
                File.WriteAllText(cache, System.Text.Json.JsonSerializer.Serialize(new FlujoRef { Wet = rf.wet, Vol = rf.vol, Qm = rf.qm, Info = rf.info }, jo));
            }
            log.Line($"REF vol_m3={F(rf.vol, "0")} q_last_hour={string.Join('/', rf.qm.Select(x => F(x, "0.000")))} wet>5cm={Count(rf.wet[0])} wet>1cm={Count(rf.wet[1])} {rf.info}");
            foreach (var spec in specs)
            {
                var cr = RunOne(Make(spec, gc, c, th, f.caras_control_x_m), 1);
                double i5 = Iou(cr.wet[0], rf.wet[0]), i1 = Iou(cr.wet[1], rf.wet[1]);
                log.Line($"CAND {spec} {flow}: IoU>5cm={F(i5, "0.000")} ({Count(cr.wet[0])}/{Count(rf.wet[0])}) IoU>1cm={F(i1, "0.000")} ({Count(cr.wet[1])}/{Count(rf.wet[1])}) vol_m3={F(cr.vol, "0")} ({F(100 * (cr.vol - rf.vol) / rf.vol, "0.0")}%) q_last_hour={string.Join('/', cr.qm.Select(x => F(x, "0.000")))} balance={cr.imb} -> {(i5 >= f.iou_min ? "MEETS" : "FAILS")} IoU>={f.iou_min} | {cr.info}");
            }
        }
    }
    public sealed class FlujoRef { public bool[][] Wet = Array.Empty<bool[]>(); public double Vol; public double[] Qm = Array.Empty<double>(); public string Info = ""; }

    // ------------------------------------------------------------------ storm rain: in one step or spread over hours (exact integers per 2 m cell)
    /// <summary>Depth per fine cell for step s: all of it at s = 0, or an exact integer schedule of the 2 m cell's units over n steps.</summary>
    public static Func<int, int, float>? RainAt(int s, int n, float rainM, float cell, double unitM3, Func<int, int, bool> mask)
    {
        if (s >= n) return null;
        if (n == 1) return (x, y) => mask(x, y) ? rainM : 0f;
        double area = (double)cell * cell; long u = (long)Math.Round(rainM * area / unitM3);
        long du = (s + 1) * u / n - s * u / n;
        if (cell < 1f) { float d = rainM / n; return (x, y) => mask(x, y) ? d : 0f; } // the float 0.5 m reference
        float dd = (float)(du * unitM3 / area);
        return (x, y) => mask(x, y) ? dd : 0f;
    }

    public static void TormentaCoste(Args a, Cfg c, Registro log, int th)
    {
        var k = c.coste; var s0 = c.tormenta; uint seed = a.UInt("seed", 42);
        var specs = a.Str("methods", "sg8,sg4").Split(',');
        var fracs = a.Str("fracs", string.Join(',', s0.fracciones_escorrentia.Select(x => F(x)))).Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        float dt = c.agua.paso_mundo_s, side = (float)a.Dbl("lado", k.lado_m);
        double spreadH = a.Dbl("reparto-h", 0);
        int nRain = spreadH > 0 ? (int)Math.Round(spreadH * 3600 / dt) : 1;
        int steps = a.Int("steps", spreadH > 0 ? c.subrejilla.pasos_coste_reparto : s0.pasos_coste);
        var g = Valley(side, k.celda_m, seed, c.valle, th);
        float rain = c.agua.lamina_tormenta_mm * 1e-3f;
        log.Line($"TORMENTA-COSTE map={side} m rain={c.agua.lamina_tormenta_mm} mm over {nRain} step(s), inflow=estiaje, steps={steps}, threads={th} (counts, no wall clock)");
        foreach (var spec in specs)
            foreach (var frac in fracs)
            {
                var m = Make(spec, g, c, th, Array.Empty<float>());
                m.InitChannel(c.agua.QEstiaje);
                var mask = Water2.RunoffMask(g.Cell, frac, s0.escala_parche_m, seed);
                var w = new List<Work>();
                var diag = new List<string>();
                if (m is SubWater sd && a.Flag("diag")) sd.Diag = true;
                for (int s = 0; s < steps; s++)
                {
                    var rf = RainAt(s, nRain, rain, g.Cell, c.agua.UnitM3, mask); if (rf != null) m.Rain(rf);
                    m.Advance(dt, c.agua.QEstiaje); w.Add(WorkOf(m));
                    if (m is SubWater sw && sw.Diag && (s < 3 || s % 10 == 9)) diag.Add($"s{s + 1}:hmax={F(sw.St.DiagHmax, "0.00")}(u={F(sw.St.DiagUAtHmax, "0.00")})/moving={F(sw.St.DiagHmaxMoving, "0.00")}");
                    if (m is SubWater sp && sp.Diag && (s == 4 || s == 29 || s == steps - 1)) log.Line($"  few-cells CFL {spec} runoff={frac} step {s + 1}: {sp.St.DiagPct}");
                    if (a.Flag("trace") && (s < 5 || s % 10 == 9)) log.Line($"  step {s + 1}: {m.Info()}");
                }
                log.Line($"TORMENTA {spec} runoff={frac} " + Summ(w, "all") + $" | balance={m.Imbalance()} hash=0x{m.Hash():X16}");
                log.Line($"  first 10 steps: " + Summ(w.Take(10).ToList(), "first10"));
                if (diag.Count > 0) log.Line($"  P0 (deepest cell, its speed, deepest moving cell): {string.Join(' ', diag)}");
            }
    }

    // ------------------------------------------------------------------ storm fidelity on 1 km (S2: against the 2 m global int; optional 0.5 m)
    public static void TormentaFidelidad(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; var s0 = c.tormenta; uint seed = a.UInt("seed", 42);
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var specs = a.Str("methods", "int8,sg8,sg4").Split(',');
        float dt = c.agua.paso_mundo_s, rain = c.agua.lamina_tormenta_mm * 1e-3f;
        double spreadH = a.Dbl("reparto-h", 0);
        int nRain = spreadH > 0 ? (int)Math.Round(spreadH * 3600 / dt) : 1;
        double hours = a.Dbl("horas", spreadH > 0 ? spreadH + 1 : s0.horas_fidelidad);
        int steps = (int)Math.Round(hours * 3600 / dt);
        int snap = spreadH > 0 ? nRain : (int)(3600 / dt); // extent: 1 h after the burst, or at the end of the spread rain
        float frac = (float)a.Dbl("frac", s0.fraccion_fidelidad);
        float[] faces = f.caras_control_x_m.Concat(new[] { s0.lado_fidelidad_m - 8 }).ToArray();
        var gc = Valley(s0.lado_fidelidad_m, f.celda_cand_m, seed, v, th);
        int r = (int)MathF.Round(f.celda_cand_m / f.celda_ref_m), cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((s0.lado_fidelidad_m - f.margen_borde_m) / f.celda_cand_m);
        var thr = new[] { c.agua.profundidad_visible_min_m, 0.01f };
        log.Line($"TORMENTA-FID 1 km rain={c.agua.lamina_tormenta_mm} mm over {nRain} step(s) runoff={frac} hours={hours} snapshot_step={snap} faces={string.Join('/', faces)} thresholds={string.Join('/', thr)} m");
        (double[][] q, bool[][] wS, bool[][] wEnd, double v1, string info, long imb, ulong hash) RunOne(IWater m, int rr, float cell)
        {
            var q = faces.Select(_ => new double[steps]).ToArray(); bool[][] w1 = Array.Empty<bool[]>();
            m.InitChannel(c.agua.QEstiaje);
            var mask = Water2.RunoffMask(cell, frac, s0.escala_parche_m, seed);
            for (int s = 0; s < steps; s++)
            {
                var rf = RainAt(s, nRain, rain, cell, c.agua.UnitM3, mask); if (rf != null) m.Rain(rf);
                m.Advance(dt, c.agua.QEstiaje);
                for (int k = 0; k < faces.Length; k++) q[k][s] = m.QAt(k);
                if (s == snap - 1) w1 = thr.Select(t => Raster(m, rr, gc.Nx, gc.Ny, cx0, cx1, t)).ToArray();
            }
            var we = thr.Select(t => Raster(m, rr, gc.Nx, gc.Ny, cx0, cx1, t)).ToArray();
            return (q, w1, we, m.TotalVolumeM3(), m.Info(), m.Imbalance(), m.Hash());
        }
        string refSpec = a.Str("ref", "int");
        var jo = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        (double[][] q, bool[][] wS, bool[][] wEnd, double v1, string info, long imb, ulong hash) rf;
        string cache = Path.Combine("resultados", "cache", $"ref-tormenta-{refSpec}-{seed}-{frac}-{nRain}-{hours}.json");
        if (File.Exists(cache)) { var o = System.Text.Json.JsonSerializer.Deserialize<TormentaRef>(File.ReadAllText(cache), jo)!; rf = (o.Q, o.WS, o.WEnd, o.V1, o.Info, 0, 0); log.Line($"(reference from cache {cache})"); }
        else
        {
            var gr = refSpec == "ref" ? Valley(s0.lado_fidelidad_m, f.celda_ref_m, seed, v, th) : gc;
            rf = RunOne(Make(refSpec, gr, c, th, faces), refSpec == "ref" ? r : 1, gr.Cell);
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
            File.WriteAllText(cache, System.Text.Json.JsonSerializer.Serialize(new TormentaRef { Q = rf.q, WS = rf.wS, WEnd = rf.wEnd, V1 = rf.v1, Info = rf.info }, jo));
        }
        log.Line($"REF {refSpec} on {(refSpec == "ref" ? f.celda_ref_m : f.celda_cand_m)} m: volume_end_m3={F(rf.v1, "0")} {rf.info}");
        for (int k = 0; k < faces.Length; k++) log.Line($"REF face x={faces[k]}: peak={F(rf.q[k].Max(), "0.000")} at_min={Array.IndexOf(rf.q[k], rf.q[k].Max())}");
        foreach (var spec in specs)
        {
            var cr = RunOne(Make(spec, gc, c, th, faces), 1, gc.Cell);
            log.Line($"CAND {spec}: balance={cr.imb} hash=0x{cr.hash:X16} volume_end_m3={F(cr.v1, "0")} {cr.info}");
            double worst = 0;
            for (int k = 0; k < faces.Length; k++)
            {
                double pk = cr.q[k].Max(), pr = rf.q[k].Max(), err = (pk - pr) / pr; worst = Math.Max(worst, Math.Abs(err));
                log.Line($"  face x={faces[k]}: peak={F(pk, "0.000")} err={F(100 * err, "0.0")}% at_min={Array.IndexOf(cr.q[k], pk)}");
            }
            for (int t = 0; t < thr.Length; t++)
                log.Line($"  extent >{thr[t]} m: IoU_snap={F(Iou(cr.wS[t], rf.wS[t]), "0.000")} (cand {Count(cr.wS[t])} / ref {Count(rf.wS[t])}) IoU_end={F(Iou(cr.wEnd[t], rf.wEnd[t]), "0.000")} (cand {Count(cr.wEnd[t])} / ref {Count(rf.wEnd[t])})");
            double iou = Iou(cr.wS[0], rf.wS[0]);
            log.Line($"  -> max|peak_err|={F(100 * worst, "0.0")}% IoU_snap(visible)={F(iou, "0.000")}: {(iou >= f.iou_min && worst <= f.error_pico_max ? "MEETS" : "FAILS")}");
        }
    }
    public sealed class TormentaRef { public double[][] Q = Array.Empty<double[]>(); public bool[][] WS = Array.Empty<bool[]>(), WEnd = Array.Empty<bool[]>(); public double V1; public string Info = ""; }

    // ------------------------------------------------------------------ determinism: runs and threads (with lakes forming and breaking)
    public static void Determinismo(Args a, Cfg c, Registro log, int th)
    {
        uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s, rain = c.agua.lamina_tormenta_mm * 1e-3f;
        var g = Valley(1000, 2, seed, c.valle, th);
        var mask = Water2.RunoffMask(g.Cell, 0.25f, c.tormenta.escala_parche_m, seed);
        foreach (var spec in a.Str("methods", "int,sg2,sg8,sg4,lag2,lag8").Split(','))
        {
            var res = new List<string>();
            foreach (var (label, t) in new[] { ("4t_a", 4), ("4t_b", 4), ("2t", 2), ("1t", 1) })
            {
                var m = Make(spec, g, c, t, Array.Empty<float>());
                m.InitChannel(c.agua.QEstiaje);
                for (int s = 0; s < 60; s++) { if (s == 5) m.Rain((x, y) => mask(x, y) ? rain : 0f); m.Advance(dt, s < 30 ? c.agua.QPico : c.agua.QEstiaje); }
                res.Add($"{label}=0x{m.Hash():X16}(imb={m.Imbalance()})");
            }
            bool same = res.Select(x => x[(x.IndexOf('=') + 1)..x.IndexOf('(')]).Distinct().Count() == 1;
            log.Line($"DET {spec} 1 km, 60 steps (pico 30 + estiaje 30, storm 25 % at step 5): {string.Join("  ", res)} -> {(same ? "IDENTICAL" : "DIFFERENT")}");
        }
    }

    // ------------------------------------------------------------------ edits: cost of rebuilding the tables, balance and determinism with edits
    private static List<(int fx, int fy, float z)> Square(SubWater w, int fx0, int fy0, int side, Func<float, float> z)
    {
        var l = new List<(int, int, float)>();
        for (int y = fy0; y < fy0 + side && y < w.NyF; y++) for (int x = fx0; x < fx0 + side && x < w.NxF; x++) l.Add((x, y, z(w.FineZ(x, y))));
        return l;
    }

    public static void Editar(Args a, Cfg c, Registro log, int th)
    {
        uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s; var e = c.subrejilla;
        var g = Valley(1000, 2, seed, c.valle, th);
        foreach (var spec in a.Str("methods", "sg2,sg4,sg8,lag8").Split(','))
        {
            var hashes = new List<string>();
            foreach (int t in new[] { 4, 4, 1 })
            {
                var m = (SubWater)Make(spec, g, c, t, Array.Empty<float>());
                m.InitChannel(c.agua.QPico);
                var rng = new Rng(seed ^ 0xB01DFACEu);
                var lines = new List<string>();
                int side = (int)MathF.Round(e.edificio_lado_m / g.Cell);
                for (int s = 0; s < 40; s++)
                {
                    if (s == 10 || s == 11)
                        foreach (int nb in e.edificios_por_paso)
                        {
                            var all = new List<(int, int, float)>();
                            for (int b = 0; b < nb; b++)
                            {
                                int fx = (int)(rng.NextFloat() * (m.NxF - side)), fy = (int)(rng.NextFloat() * (m.NyF - side));
                                all.AddRange(Square(m, fx, fy, side, z => z + e.edificio_altura_m));
                            }
                            var cost = m.SetFine(all);
                            if (s == 10) lines.Add($"{nb} building(s) of {e.edificio_lado_m} m: coarse_tables={cost.CoarseCells} values_sorted={cost.ValuesSorted} strips={cost.Strips}");
                        }
                    if (s == 20)
                        foreach (float lado in e.terraformacion_lado_m)
                        {
                            int sd = (int)MathF.Round(lado / g.Cell);
                            var cost = m.SetFine(Square(m, m.NxF / 2 - sd / 2, m.NyF / 2 - sd / 2, sd, z => z + e.terraformacion_desnivel_m));
                            lines.Add($"terraform {lado}x{lado} m ({e.terraformacion_desnivel_m} m): coarse_tables={cost.CoarseCells} values_sorted={cost.ValuesSorted} strips={cost.Strips}");
                        }
                    m.Advance(dt, c.agua.QPico);
                }
                hashes.Add($"{t}t=0x{m.Hash():X16}(imb={m.Imbalance()})");
                if (hashes.Count == 1) foreach (var l in lines) log.Line($"EDIT {spec} (F={m.F}, cell {m.Dx} m): {l}");
            }
            bool same = hashes.Select(x => x[(x.IndexOf('=') + 1)..x.IndexOf('(')]).Distinct().Count() == 1;
            log.Line($"EDIT-DET {spec}: 40 pico steps with edits at steps 10, 11, 20: {string.Join("  ", hashes)} -> {(same ? "IDENTICAL" : "DIFFERENT")}");
        }
    }

    // ------------------------------------------------------------------ thin wall (1 fine cell, level crest) across the valley: does it hold?
    /// <summary>
    /// A wall one 2 m cell thick across the whole valley (dam), straight at each of the F positions inside a coarse cell, or diagonal
    /// (45°). Leak = water that ends downstream of the wall (stored, on the 2 m raster) plus what left the domain. Reference: sg2 (2 m).
    /// </summary>
    public static void Muro(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; var e = c.subrejilla; uint seed = a.UInt("seed", 42);
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var gc = Valley(f.lado_m, f.celda_cand_m, seed, v, th);
        float dt = c.agua.paso_mundo_s;
        int steps = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600 / dt);
        int xw = (int)MathF.Round(e.muro_x_m / gc.Cell);
        float crest = v.cota_origen_m - v.pendiente_cauce * e.muro_x_m - v.profundidad_cauce_m + e.muro_altura_m;
        var cases = new List<(string name, Func<int, int, bool> wall, Func<int, int, bool> down)>();
        foreach (int off in new[] { 0, 1, 2, 3 }) { int x = xw - xw % 4 + off; cases.Add(($"straight x={x * gc.Cell} m (fine column {x % 4} of 4)", (fx, fy) => fx == x, (fx, fy) => fx > x)); }
        cases.Add(("diagonal 45°", (fx, fy) => fx - fy == xw - gc.Ny / 2, (fx, fy) => fx - fy > xw - gc.Ny / 2));
        log.Line($"MURO 1 km, wall 1 cell thick, level crest {F(crest, "0.00")} m ({e.muro_altura_m} m above the channel bed at {e.muro_x_m} m), hydrograph rise + plateau ({steps} steps); leak = water downstream of the wall + water out");
        foreach (var (name, wall, down) in cases)
        {
            var parts = new List<string>(); double refLeak = double.NaN;
            foreach (var spec in a.Str("methods", "sg2,sg4,sg8").Split(','))
            {
                var m = (SubWater)Make(spec, gc, c, th, Array.Empty<float>());
                var cells = new List<(int, int, float)>();
                for (int fy = 0; fy < gc.Ny; fy++) for (int fx = 0; fx < gc.Nx; fx++) if (wall(fx, fy)) cells.Add((fx, fy, MathF.Max(m.FineZ(fx, fy), crest)));
                m.SetFine(cells);
                m.InitChannel(c.agua.QEstiaje);
                double down0 = DownVolume(m, down, gc);
                for (int s = 0; s < steps; s++) m.Advance(dt, Hydro(f, c.agua, (s + 0.5) * dt / 3600.0));
                double leak = DownVolume(m, down, gc) + m.UnitsOut() * c.agua.UnitM3 - down0;
                if (spec == "sg2") refLeak = leak;
                parts.Add($"{spec} leak={F(leak, "0")} m3 (in {F(m.UnitsIn * c.agua.UnitM3, "0")} m3) balance={m.Imbalance()}");
            }
            log.Line($"MURO {name}: {string.Join(" | ", parts)}");
        }
    }

    private static double DownVolume(SubWater m, Func<int, int, bool> down, Grid g)
    {
        double s = 0; for (int fy = 0; fy < g.Ny; fy++) for (int fx = 0; fx < g.Nx; fx++) if (down(fx, fy)) s += m.DepthAt(fx, fy);
        return s * g.Cell * g.Cell;
    }

    // ------------------------------------------------------------------ risk of works thinner than the coarse cell (added 2026-11-28, before measuring)
    /// <summary>
    /// agua-realismo-y-renuncias.md §2.1: a wall, a terrace step or a building inside a coarse cell. Every case against sg2 (2 m) with the
    /// same works. muro: dam 1 cell thick (leak, as Muro); bancal / bancal-pretil: terraced slope (benches 6 m, steps 0.75 m, with or without a
    /// 0.3 m parapet), 20 mm of rain on it in one step, water kept on it; casas: 4 m houses on the flooded bed; fila: a row of houses across
    /// the dry bed with a gap at the channel (backwater upstream). Methods ending in "s" carry mitigation 1 (obstacles snapped to faces).
    /// </summary>
    public static void Riesgo(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; var e = c.subrejilla; uint seed = a.UInt("seed", 42);
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var terr = new Terrain(f.lado_m, f.celda_cand_m, seed, v, th); var gc = Grid.From(terr);
        var specs = new[] { "sg2" }.Concat(a.Str("methods", "sg8,sg8s,sg4,sg4s,sg8vs").Split(',')).ToArray();
        float cell = gc.Cell, dt = c.agua.paso_mundo_s; int nx = gc.Nx, ny = gc.Ny;
        float S(int fx, int fy) => MathF.Abs(terr.SignedDistance(fx, fy));
        foreach (var cs in a.Str("casos", "muro,bancal,bancal-pretil,casas,fila").Split(','))
        {
            if (cs == "muro")
            {
                int xw = (int)MathF.Round(e.muro_x_m / cell);
                float crest = v.cota_origen_m - v.pendiente_cauce * e.muro_x_m - v.profundidad_cauce_m + e.muro_altura_m;
                var walls = new List<(string, Func<int, int, bool>, Func<int, int, bool>)>();
                foreach (int off in new[] { 0, 1, 2, 3 }) { int x = xw - xw % 4 + off; walls.Add(($"straight x={x * cell} m (fine column {x % 4} of 4)", (fx, fy) => fx == x, (fx, fy) => fx > x)); }
                walls.Add(("diagonal 45°", (fx, fy) => fx - fy == xw - ny / 2, (fx, fy) => fx - fy > xw - ny / 2));
                log.Line($"RIESGO muro: 1 fine cell thick, level crest {F(crest, "0.00")} m across the valley; hydrograph rise + plateau; leak = water downstream + water out; criterion |leak - leak_sg2| <= 5 % of inflow");
                foreach (var (name, wall, down) in walls)
                {
                    var obst = new List<(int, int, float)>();
                    for (int fy = 0; fy < ny; fy++) for (int fx = 0; fx < nx; fx++) if (wall(fx, fy)) obst.Add((fx, fy, MathF.Max(gc.Z[fy * nx + fx], crest)));
                    var parts = new List<string>(); double refLeak = 0;
                    foreach (var spec in specs)
                    {
                        var r = RunObstacleHydro(spec, gc, c, th, obst, null, down, true);
                        if (spec == "sg2") refLeak = r.Leak;
                        string verdict = spec == "sg2" ? "" : Math.Abs(r.Leak - refLeak) <= 0.05 * r.In ? " MEETS" : " FAILS";
                        parts.Add($"{spec} leak={F(r.Leak, "0")} m3 ({F(100 * r.Leak / r.In, "0.0")} % of {F(r.In, "0")}) bal={r.Imb}{verdict}{r.Ref}");
                    }
                    log.Line($"  {name}: {string.Join(" | ", parts)}");
                }
            }
            else if (cs is "bancal" or "bancal-pretil") Bancal(cs == "bancal-pretil", specs, gc, terr, v, c, log, th);
            else if (cs == "casas")
            {
                int side = (int)MathF.Round(e.casa_lado_m / cell);
                var rng = new Rng(seed ^ 0xCA5A5u); var obst = new List<(int, int, float)>(); int n = 0;
                while (n < e.casas_n)
                {
                    int fx = (int)(rng.NextFloat() * (nx - side)), fy = (int)(rng.NextFloat() * (ny - side));
                    bool ok = S(fx + side / 2, fy + side / 2) < e.casas_banda_m;
                    for (int j = 0; j < side && ok; j++) for (int i = 0; i < side && ok; i++) if (gc.IsChannel(fx + i, fy + j)) ok = false;
                    if (!ok) continue;
                    for (int j = 0; j < side; j++) for (int i = 0; i < side; i++) obst.Add((fx + i, fy + j, gc.Z[(fy + j) * nx + fx + i] + e.edificio_altura_m));
                    n++;
                }
                log.Line($"RIESGO casas: {n} houses {e.casa_lado_m} m (+{e.edificio_altura_m} m) within {e.casas_banda_m} m of the channel; full hydrograph; vs sg2 with the same houses; criterion IoU >= {f.iou_min}, peak <= {f.error_pico_max * 100} %");
                HydroCompare(specs, gc, c, th, obst, null, log, f);
            }
            else if (cs == "fila")
            {
                int thick = (int)MathF.Round(e.fila_grueso_m / cell), xr0 = (int)MathF.Round(e.fila_x_m / cell);
                log.Line($"RIESGO fila: row of houses {e.fila_grueso_m} m thick (+{e.edificio_altura_m} m) across the dry bed, |s| in [{e.fila_hueco_m / 2}, {e.fila_alcance_m}] m (gap at the channel); full hydrograph; upstream volume at the end of the plateau vs sg2");
                foreach (int off in new[] { 0, 1, 2, 3 })
                {
                    int xr = xr0 - xr0 % 4 + off;
                    var obst = new List<(int, int, float)>();
                    for (int fy = 0; fy < ny; fy++) for (int fx = xr; fx < xr + thick; fx++) { float s = S(fx, fy); if (s >= e.fila_hueco_m / 2 && s <= e.fila_alcance_m) obst.Add((fx, fy, gc.Z[fy * nx + fx] + e.edificio_altura_m)); }
                    log.Line($"  row at x={xr * cell} m (fine columns {xr % 4}-{(xr + thick - 1) % 4} of 4):");
                    HydroCompare(specs, gc, c, th, obst, (fx, fy) => fx < xr, log, f);
                }
            }
        }
    }

    public sealed class HydroOut { public double[][] Q = Array.Empty<double[]>(); public bool[] Wet = Array.Empty<bool>(); public double RegionVol, Leak, In; public long Imb; public string Ref = ""; }

    /// <summary>Hydrograph of FID with obstacle cells (SetWall). Region volume at the end of the plateau; leak = downstream gain + water out.</summary>
    public static HydroOut RunObstacleHydro(string spec, Grid gc, Cfg c, int th, List<(int, int, float)> obst, Func<int, int, bool>? region, Func<int, int, bool>? down, bool untilPlateau)
    {
        var f = c.fidelidad; float dt = c.agua.paso_mundo_s; var faces = f.caras_control_x_m;
        int platEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600 / dt);
        int steps = untilPlateau ? platEnd : (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600 / dt);
        int cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((f.lado_m - f.margen_borde_m) / f.celda_cand_m);
        var m = (SubWater)Make(spec, gc, c, th, faces);
        if (obst.Count > 0) m.SetWall(obst);
        m.InitChannel(c.agua.QEstiaje);
        var o = new HydroOut { Q = faces.Select(_ => new double[steps]).ToArray() };
        double down0 = down == null ? 0 : DownVolume(m, down, gc);
        for (int s = 0; s < steps; s++)
        {
            m.Advance(dt, Hydro(f, c.agua, (s + 0.5) * dt / 3600.0));
            for (int k = 0; k < faces.Length; k++) o.Q[k][s] = m.QAt(k);
            if (s == platEnd - 1) { o.Wet = Raster(m, 1, gc.Nx, gc.Ny, cx0, cx1, c.agua.profundidad_visible_min_m); if (region != null) o.RegionVol = DownVolume(m, region, gc); }
        }
        if (down != null) o.Leak = DownVolume(m, down, gc) + m.UnitsOut() * c.agua.UnitM3 - down0;
        o.In = m.UnitsIn * c.agua.UnitM3; o.Imb = m.Imbalance(); o.Ref = m.RefInfo();
        return o;
    }

    private static void HydroCompare(string[] specs, Grid gc, Cfg c, int th, List<(int, int, float)> obst, Func<int, int, bool>? region, Registro log, FidelidadP f)
    {
        HydroOut? rf = null, r0 = null;
        foreach (var spec in specs)
        {
            var r = RunObstacleHydro(spec, gc, c, th, obst, region, null, false);
            var n0 = RunObstacleHydro(spec, gc, c, th, new(), region, null, false);
            long changed = n0.Wet.Zip(r.Wet).LongCount(p => p.First != p.Second);
            string reg = region == null ? "" : $" upstream_vol={F(r.RegionVol, "0")} m3 (without works {F(n0.RegionVol, "0")}, rise {F(r.RegionVol - n0.RegionVol, "0")})";
            if (spec == "sg2") { rf = r; r0 = n0; log.Line($"    REF sg2: wet_plateau={Count(r.Wet)} (without works {Count(n0.Wet)}, cells changed {changed}) peaks={string.Join('/', r.Q.Select(x => F(x.Max(), "0.000")))}{reg} bal={r.Imb}"); continue; }
            double worst = 0; for (int k = 0; k < r.Q.Length; k++) worst = Math.Max(worst, Math.Abs(r.Q[k].Max() - rf!.Q[k].Max()) / rf.Q[k].Max());
            double iou = Iou(r.Wet, rf!.Wet);
            string regCmp = region == null ? "" : $" | backwater rise: ref {F(rf.RegionVol - r0!.RegionVol, "0")} cand {F(r.RegionVol - n0.RegionVol, "0")} m3";
            log.Line($"    CAND {spec}: IoU={F(iou, "0.000")} (cand {Count(r.Wet)} / ref {Count(rf.Wet)}) max|peak_err|={F(100 * worst, "0.0")}% cells changed by the works {changed} (ref {rf.Wet.Zip(r0!.Wet).LongCount(p => p.First != p.Second)}){reg}{regCmp} bal={r.Imb} -> {(iou >= f.iou_min && worst <= f.error_pico_max ? "MEETS" : "FAILS")}{r.Ref}");
        }
    }

    /// <summary>Terraced slope: benches of bancal_ancho_m along the contours (distance to the centreline), steps of bancal_escalon_m; with a
    /// parapet, every bench cell next to a lower cell is raised bancal_pretil_m (an obstacle). 20 mm of rain on the terraces in one step.</summary>
    public static (List<(int, int, float)> benches, List<(int, int, float)> lips, bool[] inR) BancalCells(bool pretil, Grid gc, Terrain terr, ValleParams v, SubrejillaP e)
    {
        float cell = gc.Cell; int nx = gc.Nx, ny = gc.Ny;
        var zb = new float[nx * ny]; var inR = new bool[nx * ny];
        for (int fy = 0; fy < ny; fy++) for (int fx = 0; fx < nx; fx++)
            {
                int i = fy * nx + fx; float px = (fx + 0.5f) * cell, s = MathF.Abs(terr.SignedDistance(fx, fy));
                zb[i] = gc.Z[i];
                if (px < e.bancal_x_m[0] || px >= e.bancal_x_m[1] || s < e.bancal_s_m[0] || s >= e.bancal_s_m[1] || gc.IsChannel(fx, fy)) continue;
                inR[i] = true;
                int k = (int)MathF.Floor((s - e.bancal_s_m[0]) / e.bancal_ancho_m);
                zb[i] = v.cota_origen_m - v.pendiente_cauce * px + Terrain.Profile(v, e.bancal_s_m[0]) + k * e.bancal_escalon_m;
            }
        var benches = new List<(int, int, float)>(); var lips = new List<(int, int, float)>();
        for (int fy = 1; fy < ny - 1; fy++) for (int fx = 1; fx < nx - 1; fx++)
            {
                int i = fy * nx + fx; if (!inR[i]) continue;
                bool lip = zb[i - 1] < zb[i] - 0.01f || zb[i + 1] < zb[i] - 0.01f || zb[i - nx] < zb[i] - 0.01f || zb[i + nx] < zb[i] - 0.01f;
                if (pretil && lip) lips.Add((fx, fy, zb[i] + e.bancal_pretil_m)); else benches.Add((fx, fy, zb[i]));
            }
        return (benches, lips, inR);
    }

    private static void Bancal(bool pretil, string[] specs, Grid gc, Terrain terr, ValleParams v, Cfg c, Registro log, int th)
    {
        var e = c.subrejilla; float cell = gc.Cell, dt = c.agua.paso_mundo_s; int nx = gc.Nx, ny = gc.Ny;
        var (benches, lips, inR) = BancalCells(pretil, gc, terr, v, e);
        float rain = c.agua.lamina_tormenta_mm * 1e-3f; int steps = (int)Math.Round(e.bancal_horas * 3600 / dt), h1 = (int)Math.Round(3600 / dt);
        double rainM3 = inR.Count(x => x) * (double)cell * cell * rain;
        bool InR(int fx, int fy) => inR[fy * nx + fx];
        log.Line($"RIESGO {(pretil ? "bancal-pretil" : "bancal")}: {inR.Count(x => x)} fine cells of terraces (benches {e.bancal_ancho_m} m, steps {e.bancal_escalon_m} m{(pretil ? $", parapet {e.bancal_pretil_m} m on {lips.Count} cells" : "")}); {c.agua.lamina_tormenta_mm} mm on them in one step = {F(rainM3, "0")} m3; estiaje inflow; {e.bancal_horas} h; criterion |kept - kept_sg2| <= 5 % of the rain and IoU(>1 cm, terraces) >= 0.9");
        bool[] Wet(SubWater m, float thr) { var w = new bool[nx * ny]; for (int fy = 0; fy < ny; fy++) for (int fx = 0; fx < nx; fx++) if (inR[fy * nx + fx]) w[fy * nx + fx] = m.DepthAt(fx, fy) > thr; return w; }
        double kept1R = 0, keptR = 0; bool[] w1R = Array.Empty<bool>(), wR = Array.Empty<bool>();
        foreach (var spec in specs)
        {
            var m = (SubWater)Make(spec, gc, c, th, Array.Empty<float>());
            m.SetFine(benches); if (lips.Count > 0) m.SetWall(lips);
            m.InitChannel(c.agua.QEstiaje);
            double v0 = DownVolume(m, InR, gc);
            m.Rain((x, y) => inR[y * nx + x] ? rain : 0f);
            double kept1 = 0; bool[] w1 = Array.Empty<bool>();
            for (int s = 0; s < steps; s++) { m.Advance(dt, c.agua.QEstiaje); if (s == h1 - 1) { kept1 = DownVolume(m, InR, gc) - v0; w1 = Wet(m, 0.01f); } }
            double kept = DownVolume(m, InR, gc) - v0; var w = Wet(m, 0.01f);
            if (spec == "sg2") { kept1R = kept1; keptR = kept; w1R = w1; wR = w; log.Line($"  REF sg2: kept 1 h {F(kept1, "0")} m3 ({F(100 * kept1 / rainM3, "0")} %), end {F(kept, "0")} m3 ({F(100 * kept / rainM3, "0")} %), wet>1cm 1 h {Count(w1)} end {Count(w)} bal={m.Imbalance()}"); continue; }
            double iou1 = Iou(w1, w1R), iou = Iou(w, wR); bool ok = Math.Abs(kept1 - kept1R) <= 0.05 * rainM3 && Math.Abs(kept - keptR) <= 0.05 * rainM3 && iou1 >= 0.9 && iou >= 0.9;
            log.Line($"  CAND {spec}: kept 1 h {F(kept1, "0")} m3 ({F(100 * kept1 / rainM3, "0")} %), end {F(kept, "0")} m3 ({F(100 * kept / rainM3, "0")} %) | IoU>1cm 1 h {F(iou1, "0.000")} end {F(iou, "0.000")} (wet {Count(w1)}/{Count(w)}) bal={m.Imbalance()} -> {(ok ? "MEETS" : "FAILS")}{m.RefInfo()}");
        }
    }

    // ------------------------------------------------------------------ obstacles: buildings on the floodplain, coarse candidates against the same buildings at 2 m
    public static void ObstFid(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; var e = c.subrejilla; uint seed = a.UInt("seed", 42);
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var terr = new Terrain(f.lado_m, f.celda_cand_m, seed, v, th); var gc = Grid.From(terr);
        int side = (int)MathF.Round(e.edificio_lado_m / gc.Cell);
        var rng = new Rng(seed ^ 0x0B57AC1Eu); var sites = new List<(int, int)>();
        while (sites.Count < e.obstaculos_n)
        {
            int fx = (int)(rng.NextFloat() * (gc.Nx - side)), fy = (int)(rng.NextFloat() * (gc.Ny - side));
            float sd = MathF.Abs(terr.SignedDistance(fx + side / 2, fy + side / 2));
            bool clear = true; for (int j = 0; j < side && clear; j++) for (int i = 0; i < side && clear; i++) if (gc.IsChannel(fx + i, fy + j)) clear = false;
            if (clear && sd < e.obstaculos_banda_m) sites.Add((fx, fy));
        }
        float[] faces = f.caras_control_x_m; float dt = c.agua.paso_mundo_s;
        int steps = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600 / dt);
        int platEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600 / dt);
        int cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((f.lado_m - f.margen_borde_m) / f.celda_cand_m);
        log.Line($"OBST {sites.Count} buildings {e.edificio_lado_m} m (+{e.edificio_altura_m} m) within {e.obstaculos_banda_m} m of the channel, hydrograph of FID; reference = sg2 (2 m) with the same buildings");
        (double[][] q, bool[] wet, double vol) RunOne(string spec, bool build)
        {
            var m = (SubWater)Make(spec, gc, c, th, faces);
            if (build) { var all = new List<(int, int, float)>(); foreach (var (fx, fy) in sites) all.AddRange(Square(m, fx, fy, side, z => z + e.edificio_altura_m)); m.SetFine(all); }
            var q = faces.Select(_ => new double[steps]).ToArray(); bool[] wet = Array.Empty<bool>();
            m.InitChannel(c.agua.QEstiaje);
            for (int s = 0; s < steps; s++)
            {
                m.Advance(dt, Hydro(f, c.agua, (s + 0.5) * dt / 3600.0));
                for (int k = 0; k < faces.Length; k++) q[k][s] = m.QAt(k);
                if (s == platEnd - 1) wet = Raster(m, 1, gc.Nx, gc.Ny, cx0, cx1, c.agua.profundidad_visible_min_m);
            }
            if (m.Imbalance() != 0) log.Line($"  !! balance {spec} = {m.Imbalance()}");
            return (q, wet, m.TotalVolumeM3());
        }
        var r0 = RunOne("sg2", false); var rb = RunOne("sg2", true);
        log.Line($"REF sg2 without buildings: wet_plateau={Count(r0.wet)}; with buildings: wet_plateau={Count(rb.wet)} (IoU between them {F(Iou(r0.wet, rb.wet), "0.000")}) peaks={string.Join('/', rb.q.Select(x => F(x.Max(), "0.000")))}");
        foreach (var spec in a.Str("methods", "sg8,sg4").Split(','))
        {
            var cr = RunOne(spec, true); var c0 = RunOne(spec, false);
            double worst = 0; for (int k = 0; k < faces.Length; k++) worst = Math.Max(worst, Math.Abs(cr.q[k].Max() - rb.q[k].Max()) / rb.q[k].Max());
            long diffRef = r0.wet.Zip(rb.wet).LongCount(p => p.First != p.Second), diffCand = c0.wet.Zip(cr.wet).LongCount(p => p.First != p.Second);
            log.Line($"CAND {spec} with buildings: IoU={F(Iou(cr.wet, rb.wet), "0.000")} (cand {Count(cr.wet)} / ref {Count(rb.wet)}) max|peak_err|={F(100 * worst, "0.0")}% | cells changed by the buildings: ref {diffRef}, cand {diffCand}");
        }
    }
}
