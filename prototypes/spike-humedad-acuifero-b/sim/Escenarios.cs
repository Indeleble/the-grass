// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// Scenario runners. Fidelity, charca/embalse logic and storm patches follow prototypes/spike-agua-metodo-unico/sim/Scenarios.cs and
// StormScenarios.cs (catalogue: «Escenarios de fidelidad», «Escenarios de tormenta»; known defects there apply).
using System.Diagnostics;
using Base.Valle;

namespace Base;

/// <summary>A coarse single-resolution IntWater seen on the fine raster (depth by a volume-preserving level fill per coarse cell).</summary>
public sealed class Upscaled : IWater
{
    private readonly IntWater _w; private readonly Grid _fine; private readonly int _f;
    public Upscaled(IntWater w, Grid fine, int f) { _w = w; _fine = fine; _f = f; }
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
        // rain is given per fine cell: the coarse cell gets the mean of its fine cells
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
        switch (spec)
        {
            case "ref": return new RefWater("ref", g, c.agua, th, Ctl(g.Cell));
            case "int": return new IntWater("int", g, c.agua, th, Ctl(g.Cell));
            case "intpar": return new IntWater("intpar", g, c.agua, th, Ctl(g.Cell)) { EvenSubsteps = true }; // twin of the fused GPU kernel
            case "mr": return new MultiResWater("mr", g, c.agua, c.multires, th, Ctl(g.Cell));
            // spike-agua-render-paso-local: twin of G with the asynchronous read-back lag, and local time stepping (S5)
            case "intlag": return new IntWater("intlag", g, c.agua, th, Ctl(g.Cell)) { EvenSubsteps = true, SubstepLag = c.lts.retardo_subpasos_gpu };
            case "lts": return new LtsWater("lts", g, c.agua, c.lts.niveles_max, th, Ctl(g.Cell));
            case "lts-m1": return new LtsWater("lts-m1", g, c.agua, c.lts.niveles_max, th, Ctl(g.Cell), c.lts.margen_nivel_sensibilidad_m); // sensitivity
            case "int8":
                {
                    int f = (int)MathF.Round(8f / g.Cell); var gc = g.Aggregate(f);
                    return new Upscaled(new IntWater("int8", gc, c.agua, th, Ctl(gc.Cell)), g, f);
                }
            default:
                // spike-agua-cfl-local-acequias: cfl<m>[-fi][-r1][@alpha] = CflWater with local CFL factor m (1 = plain twin of G),
                // fully implicit friction (-fi), substep lag 1 instead of R (-r1) and its own alpha
                if (spec.StartsWith("cfl"))
                {
                    string s = spec; float? alpha = null;
                    int at = s.IndexOf('@'); if (at > 0) { alpha = float.Parse(s[(at + 1)..], System.Globalization.CultureInfo.InvariantCulture); s = s[..at]; }
                    var parts = s[3..].Split('-');
                    int m = int.Parse(parts[0]);
                    bool fi = parts.Contains("fi"); int lag = parts.Contains("r1") ? 1 : c.lts.retardo_subpasos_gpu;
                    var kp = parts.FirstOrDefault(x => x.StartsWith("k")); // -k50 = velocity rule margin 0.50
                    return new CflWater(spec, g, c.agua, th, Ctl(g.Cell), m, lag, alpha, fi) { Kappa = kp == null ? 1f : int.Parse(kp[1..]) / 100f, Interleave = parts.Contains("i") };
                }
                throw new ArgumentException(spec);
        }
    }

    public static Grid Valley(float side, float cell, uint seed, ValleParams v, int th) => Grid.From(new Terrain(side, cell, seed, v, th));

    // ------------------------------------------------------------------ cost on the 4 km map
    public static void Coste(Args a, Cfg c, Registro log, int th)
    {
        var k = c.coste; uint seed = a.UInt("seed", 42);
        var specs = a.Str("methods", "int,mr").Split(',');
        var flows = a.Str("flows", "estiaje,primavera,pico").Split(',');
        int reps = a.Int("reps", k.repeticiones), steps = a.Int("steps", k.pasos_medidos);
        double warmH = a.Dbl("warm-h", k.horas_calentamiento);
        float side = (float)a.Dbl("lado", k.lado_m), cell = (float)a.Dbl("celda", k.celda_m), dt = c.agua.paso_mundo_s;
        var g = Valley(side, cell, seed, c.valle, th);
        double steps1x = c.tiempo.PasosPorSegundo(dt, 1), budget = c.presupuesto.CpuMsPorSegundo;
        log.Line($"COSTE map={side} m cell={cell} m cells={(long)g.Nx * g.Ny:N0} seed={seed} step={dt}s warm={warmH}h measured={steps}x{reps} threads={th} budget_cpu={budget} ms per real s -> ms_per_step at 10x <= {F(budget / (steps1x * 10), "0.00")}");
        foreach (var spec in specs)
            foreach (var flow in flows)
            {
                float q = c.agua.Flow(flow);
                var m = Make(spec, g, c, th, Array.Empty<float>());
                m.InitChannel(q);
                var sw = Stopwatch.StartNew(); int warm = (int)(warmH * 3600 / dt);
                for (int s = 0; s < warm; s++) m.Advance(dt, q);
                double warmMs = sw.Elapsed.TotalMilliseconds;
                var ms = new List<double>();
                for (int r = 0; r < reps; r++) for (int s = 0; s < steps; s++) { var t0 = Stopwatch.GetTimestamp(); m.Advance(dt, q); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); }
                double med = Banco.Mediana(ms), max = ms.Max();
                log.Line($"COSTE {spec} {flow} q={F(q, "0.000")}: ms_per_step median={F(med, "0.00")} max={F(max, "0.00")} warm_s={F(warmMs / 1000, "0.0")} | max_speed median={F(budget / (med * steps1x), "0.00")}x with_max={F(budget / (max * steps1x), "0.00")}x | {m.Info()}");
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

    public sealed class Run { public double[][] Q = Array.Empty<double[]>(); public bool[] WetA = Array.Empty<bool>(), WetB = Array.Empty<bool>(); public List<double> Ms = new(); public double V1; public string Info = ""; public long Imbalance; }

    /// <summary>Wet raster on the candidate grid (2 m): a coarse cell of the comparison grid is wet if at least half of its sub-cells are.</summary>
    public static bool[] Raster(IWater m, int r, int nx, int ny, int x0, int x1, float thr)
    {
        var ras = new bool[(x1 - x0) * ny];
        Parallel.For(0, ny, y =>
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

    public static void Fidelidad(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; uint seed = a.UInt("seed", 42);
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var specs = a.Str("methods", "int,mr,int8").Split(',');
        float dt = c.agua.paso_mundo_s;
        int steps = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600 / dt);
        int warm = (int)Math.Round(f.horas_calentamiento * 3600 / dt), platEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600 / dt);
        var gc = Valley(f.lado_m, f.celda_cand_m, seed, v, th);
        int r = (int)MathF.Round(f.celda_cand_m / f.celda_ref_m), cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((f.lado_m - f.margen_borde_m) / f.celda_cand_m);
        log.Line($"FID 1 km valley ref={f.celda_ref_m} m cand={f.celda_cand_m} m faces={string.Join('/', f.caras_control_x_m)} m Qlow={F(c.agua.QEstiaje, "0.000")} Qpeak={F(c.agua.QPico, "0.000")} steps={steps} criteria: IoU>={f.iou_min} peak_err<={f.error_pico_max * 100}%");
        Run RunOne(IWater m, int rr, int nx, int ny)
        {
            var res = new Run { Q = f.caras_control_x_m.Select(_ => new double[steps]).ToArray() };
            m.InitChannel(c.agua.QEstiaje);
            for (int s = 0; s < steps; s++)
            {
                float q = Hydro(f, c.agua, (s + 0.5) * dt / 3600.0);
                var t0 = Stopwatch.GetTimestamp(); m.Advance(dt, q); res.Ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
                for (int k = 0; k < res.Q.Length; k++) res.Q[k][s] = m.QAt(k);
                if (s == platEnd - 1) res.WetA = Raster(m, rr, nx, ny, cx0, cx1, c.agua.profundidad_visible_min_m);
            }
            res.WetB = Raster(m, rr, nx, ny, cx0, cx1, c.agua.profundidad_visible_min_m);
            res.V1 = m.TotalVolumeM3(); res.Info = m.Info(); res.Imbalance = m.Imbalance();
            return res;
        }
        string cache = Path.Combine("resultados", "cache", $"ref-fid-{seed}-{f.celda_ref_m}-{f.ruido_amplitud_m}-{dt}.json");
        Run rr;
        var jo = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        string refSpec = a.Str("ref", "ref"); // spike-agua-render-paso-local: another method on the 2 m grid as reference (S5: int)
        if (refSpec != "ref") { rr = RunOne(Make(refSpec, gc, c, th, f.caras_control_x_m), 1, gc.Nx, gc.Ny); log.Line($"(reference = {refSpec} on the {f.celda_cand_m} m grid)"); }
        else if (File.Exists(cache) && !a.Flag("no-cache")) { rr = System.Text.Json.JsonSerializer.Deserialize<Run>(File.ReadAllText(cache), jo)!; log.Line($"(reference from cache {cache})"); }
        else
        {
            var gr = Valley(f.lado_m, f.celda_ref_m, seed, v, th);
            rr = RunOne(Make("ref", gr, c, th, f.caras_control_x_m), r, gc.Nx, gc.Ny);
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!); File.WriteAllText(cache, System.Text.Json.JsonSerializer.Serialize(rr, jo));
        }
        log.Line($"REF ms_per_step median={F(Banco.Mediana(rr.Ms), "0")} wet_plateau={Count(rr.WetA)} wet_end={Count(rr.WetB)} {rr.Info}");
        var baseQ = rr.Q.Select(q => q.Skip(warm - 5).Take(5).Average()).ToArray(); var peakQ = rr.Q.Select(q => q.Max()).ToArray();
        int Cross(double[] q, double lv) { for (int i = 0; i < q.Length; i++) if (q[i] >= lv) return i; return -1; }
        for (int k = 0; k < rr.Q.Length; k++) log.Line($"REF face x={f.caras_control_x_m[k]}: base={F(baseQ[k], "0.000")} peak={F(peakQ[k], "0.000")} t50_min={F((Cross(rr.Q[k], baseQ[k] + 0.5 * (peakQ[k] - baseQ[k])) - warm) * dt / 60, "0")}");
        foreach (var spec in specs)
        {
            var m = Make(spec, gc, c, th, f.caras_control_x_m);
            var cr = RunOne(m, 1, gc.Nx, gc.Ny);
            double worst = 0;
            log.Line($"CAND {spec}: ms_per_step median={F(Banco.Mediana(cr.Ms), "0.00")} max={F(cr.Ms.Max(), "0.00")} imbalance_units={cr.Imbalance} {cr.Info}");
            for (int k = 0; k < cr.Q.Length; k++)
            {
                double pk = cr.Q[k].Max(), err = (pk - peakQ[k]) / peakQ[k]; worst = Math.Max(worst, Math.Abs(err));
                int cs = Cross(cr.Q[k], baseQ[k] + 0.5 * (peakQ[k] - baseQ[k]));
                log.Line($"  face x={f.caras_control_x_m[k]}: peak_err={F(100 * err, "0.0")}% t50_min={F(cs < 0 ? double.NaN : (cs - warm) * dt / 60, "0")}");
            }
            double iouA = Iou(cr.WetA, rr.WetA), iouB = Iou(cr.WetB, rr.WetB);
            log.Line($"  extent plateau IoU={F(iouA, "0.000")} (cand {Count(cr.WetA)} / ref {Count(rr.WetA)} cells) | after recession IoU={F(iouB, "0.000")} (cand {Count(cr.WetB)} / ref {Count(rr.WetB)} cells; volume cand {F(cr.V1, "0")} / ref {F(rr.V1, "0")} m3) | max|peak_err|={F(100 * worst, "0.0")}% -> {(iouA >= f.iou_min && worst <= f.error_pico_max ? "MEETS" : "FAILS")} the fidelity criteria");
        }
    }

    // ------------------------------------------------------------------ storm: cost on 4 km
    public static void TormentaCoste(Args a, Cfg c, Registro log, int th)
    {
        var k = c.coste; var s0 = c.tormenta; uint seed = a.UInt("seed", 42);
        var specs = a.Str("methods", "int,mr,int8").Split(',');
        var fracs = a.Str("fracs", string.Join(',', s0.fracciones_escorrentia.Select(x => F(x)))).Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        int steps = a.Int("steps", s0.pasos_coste); float dt = c.agua.paso_mundo_s, side = (float)a.Dbl("lado", k.lado_m);
        var g = Valley(side, k.celda_m, seed, c.valle, th);
        double steps1x = c.tiempo.PasosPorSegundo(dt, 1), budget = c.presupuesto.CpuMsPorSegundo;
        float rain = c.agua.lamina_tormenta_mm * 1e-3f;
        log.Line($"TORMENTA-COSTE map={side} m rain={c.agua.lamina_tormenta_mm} mm in one step, inflow=estiaje, steps={steps}, threads={th}");
        foreach (var spec in specs)
            foreach (var frac in fracs)
            {
                var m = Make(spec, g, c, th, Array.Empty<float>());
                m.InitChannel(c.agua.QEstiaje);
                var mask = Water2.RunoffMask(g.Cell, frac, s0.escala_parche_m, seed);
                m.Rain((x, y) => mask(x, y) ? rain : 0f);
                var ms = new List<double>(); string infoMax = ""; double mx = 0;
                for (int s = 0; s < steps; s++)
                {
                    var t0 = Stopwatch.GetTimestamp(); m.Advance(dt, c.agua.QEstiaje); double e = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; ms.Add(e);
                    if (e > mx) { mx = e; infoMax = m.Info(); }
                }
                double med = Banco.Mediana(ms);
                log.Line($"TORMENTA {spec} runoff={frac}: ms_per_step first10_median={F(Banco.Mediana(ms.Take(10).ToList()), "0.0")} median={F(med, "0.0")} max={F(mx, "0.0")} | max_speed median={F(budget / (med * steps1x), "0.00")}x worst_step={F(budget / (mx * steps1x), "0.00")}x | at_worst: {infoMax} | end: {m.Info()}");
            }
    }

    // ------------------------------------------------------------------ storm: fidelity on 1 km against 0.5 m
    public static void TormentaFidelidad(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; var s0 = c.tormenta; uint seed = a.UInt("seed", 42);
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var specs = a.Str("methods", "int,mr,int8").Split(',');
        float dt = c.agua.paso_mundo_s, rain = c.agua.lamina_tormenta_mm * 1e-3f;
        // spike-agua-optimizacion-tormenta (S9): rain spread over `--horas` (block hyetogram; 0 = one step, the old scenario). The
        // run lasts horas + horas_fidelidad; the "1 h" extent is taken 1 h after the end of the rain, and also at the end of the rain.
        double hours = a.Dbl("horas", 0), refHours = a.Dbl("ref-horas", hours);
        int Steps(double h) => (int)Math.Round((h + s0.horas_fidelidad) * 3600 / dt);
        int steps = Steps(Math.Max(hours, refHours));
        float[] faces = f.caras_control_x_m.Concat(new[] { s0.lado_fidelidad_m - 8 }).ToArray();
        var gc = Valley(s0.lado_fidelidad_m, f.celda_cand_m, seed, v, th);
        int r = (int)MathF.Round(f.celda_cand_m / f.celda_ref_m), cx0 = (int)(f.margen_borde_m / f.celda_cand_m), cx1 = (int)((s0.lado_fidelidad_m - f.margen_borde_m) / f.celda_cand_m);
        var thr = new[] { c.agua.profundidad_visible_min_m, 0.01f };
        double frac = a.Dbl("frac", s0.fraccion_fidelidad);
        log.Line($"TORMENTA-FID 1 km rain={c.agua.lamina_tormenta_mm} mm over {hours} h (reference over {refHours} h; 0 = one step) runoff={frac} run_steps={steps} faces={string.Join('/', faces)} thresholds={string.Join('/', thr)} m");
        (double[][] q, bool[][] w1h, bool[][] wEnd, double v1, string info, List<double> ms, bool[] wRainEnd) RunOne(IWater m, int rr, double h)
        {
            var q = faces.Select(_ => new double[steps]).ToArray(); bool[][] w1 = Array.Empty<bool[]>(); bool[] wr = Array.Empty<bool>(); var ms = new List<double>();
            m.InitChannel(c.agua.QEstiaje);
            float cell = rr == 1 ? f.celda_cand_m : f.celda_ref_m;
            var mask = Water2.RunoffMask(cell, (float)frac, s0.escala_parche_m, seed);
            double area = (double)cell * cell; int total = (int)Math.Round(rain * area / c.agua.UnitM3);
            int nRain = Water2.StormSteps(h, dt);
            // snapshots at the same absolute times for candidate and reference (those of the candidate's rain)
            int candRain = Water2.StormSteps(hours, dt), at1h = (hours > 0 ? candRain : 0) + (int)(3600 / dt) - 1;
            for (int s = 0; s < steps; s++)
            {
                int u = h > 0 ? Water2.HyetoUnits(total, nRain, s) : (s == 0 ? total : 0);
                if (u > 0) { float d = (float)(u * c.agua.UnitM3 / area); m.Rain((x, y) => mask(x, y) ? d : 0f); }
                var t0 = Stopwatch.GetTimestamp(); m.Advance(dt, c.agua.QEstiaje); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
                for (int k = 0; k < faces.Length; k++) q[k][s] = m.QAt(k);
                if (s == at1h) w1 = thr.Select(t => Raster(m, rr, gc.Nx, gc.Ny, cx0, cx1, t)).ToArray();
                if (hours > 0 && s == candRain - 1) wr = Raster(m, rr, gc.Nx, gc.Ny, cx0, cx1, thr[0]);
            }
            var we = thr.Select(t => Raster(m, rr, gc.Nx, gc.Ny, cx0, cx1, t)).ToArray();
            return (q, w1, we, m.TotalVolumeM3(), m.Info() + $" rain_units_per_cell={total} rain_steps={nRain}", ms, wr);
        }
        string refSpec = a.Str("ref", "ref"); // spike-agua-render-paso-local: S2/S5 measure the storm against the 2 m global (int)
        if (refSpec != "ref") r = 1;
        var gr = refSpec == "ref" ? Valley(s0.lado_fidelidad_m, f.celda_ref_m, seed, v, th) : gc;
        var rf = RunOne(Make(refSpec, gr, c, th, faces), r, refHours);
        log.Line($"(reference = {refSpec} on a {gr.Cell} m grid, rain over {refHours} h)");
        log.Line($"REF ms_per_step median={F(Banco.Mediana(rf.ms), "0")} volume_end_m3={F(rf.v1, "0")} {rf.info}");
        for (int k = 0; k < faces.Length; k++) log.Line($"REF face x={faces[k]}: peak={F(rf.q[k].Max(), "0.000")} at_min={Array.IndexOf(rf.q[k], rf.q[k].Max())}");
        foreach (var spec in specs)
        {
            var cr = RunOne(Make(spec, gc, c, th, faces), 1, hours);
            log.Line($"CAND {spec}: ms_per_step median={F(Banco.Mediana(cr.ms), "0.0")} max={F(cr.ms.Max(), "0.0")} volume_end_m3={F(cr.v1, "0")} {cr.info}");
            if (hours > 0) log.Line($"  extent >{thr[0]} m at the end of the rain: IoU={F(Iou(cr.wRainEnd, rf.wRainEnd), "0.000")} (cand {Count(cr.wRainEnd)} / ref {Count(rf.wRainEnd)})");
            double worst = 0;
            for (int k = 0; k < faces.Length; k++)
            {
                double pk = cr.q[k].Max(), pr = rf.q[k].Max(), err = (pk - pr) / pr; worst = Math.Max(worst, Math.Abs(err));
                log.Line($"  face x={faces[k]}: peak={F(pk, "0.000")} err={F(100 * err, "0.0")}% at_min={Array.IndexOf(cr.q[k], pk)}");
            }
            for (int t = 0; t < thr.Length; t++)
                log.Line($"  extent >{thr[t]} m: IoU_1h={F(Iou(cr.w1h[t], rf.w1h[t]), "0.000")} (cand {Count(cr.w1h[t])} / ref {Count(rf.w1h[t])}) IoU_end={F(Iou(cr.wEnd[t], rf.wEnd[t]), "0.000")} (cand {Count(cr.wEnd[t])} / ref {Count(rf.wEnd[t])})");
            double iou = Iou(cr.w1h[0], rf.w1h[0]);
            log.Line($"  -> max|peak_err|={F(100 * worst, "0.0")}% IoU_1h(visible)={F(iou, "0.000")}: {(iou >= f.iou_min && worst <= f.error_pico_max ? "MEETS" : "FAILS")}");
        }
    }

    // ------------------------------------------------------------------ determinism: runs and threads
    public static void Determinismo(Args a, Cfg c, Registro log, int th)
    {
        uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s, rain = c.agua.lamina_tormenta_mm * 1e-3f;
        var g = Valley(1000, 2, seed, c.valle, th);
        var mask = Water2.RunoffMask(g.Cell, 0.25f, c.tormenta.escala_parche_m, seed);
        foreach (var spec in a.Str("methods", "int,mr").Split(','))
        {
            var res = new List<string>();
            foreach (var (label, t) in new[] { ("16t_a", 16), ("16t_b", 16), ("8t", 8), ("1t", 1) })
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
}
