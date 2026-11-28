// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// GPU measurements of candidate G. Modes (user arg mode=): cost, storm, equiv, det. Budget: gpu_ms_por_fotograma at fps → ms per real s.
using System.Diagnostics;
using Base;
using Base.Valle;

namespace SpikeGodot;

public static class GpuBench
{
    private static string F(double v, string f = "0.##") => Registro.F(v, f);

    public static void Run(Args a, Cfg c, Action<string> log)
    {
        string mode = a.Str("mode", "cost");
        GpuIntWater.SeparateLists = a.Str("lists", "shared") == "separate";
        GpuIntWater.UseIndirect = a.Str("dispatch", "direct") == "indirect";
        GpuIntWater.GroupsFactor = a.Dbl("groups-factor", 0);
        Fused = a.Str("kernel", "split") == "fused";
        log($"# kernel: {(Fused ? "fused (faces + volume in one dispatch, ping-pong, even substeps)" : "split (faces, then volume)")}");
        log($"# compute lists: {(GpuIntWater.SeparateLists ? "one per dispatch" : "one per activation window")}; dispatch: {(GpuIntWater.UseIndirect ? "indirect" : $"direct, groups = {(GpuIntWater.GroupsFactor <= 0 ? "all tiles" : $"min(tiles, {GpuIntWater.GroupsFactor}*active + {GpuIntWater.GroupsMargin})")} with early exit")}");
        switch (mode)
        {
            case "cost": Cost(a, c, log); break;
            case "storm": Storm(a, c, log); break;
            case "equiv": Equiv(a, c, log); break;
            case "det": Det(a, c, log); break;
            case "debug": Debug(a, c, log); break;
            case "p0": P0Bench.Run(a, c, log); break; // spike-agua-optimizacion-tormenta
            case "equiv2": GEquiv.Run(a, c, log); break; // spike-agua-cfl-local-acequias
            default: log("modes: cost storm equiv det"); break;
        }
    }

    private static bool Fused;
    private static IGpuWater Make(Grid g, AguaP p, int[] v0) => Fused ? new GpuIntWaterFused(g, p, v0) : new GpuIntWater(g, p, v0);

    private static Grid Valley(float side, float cell, uint seed, ValleParams v) => Grid.From(new Terrain(side, cell, seed, v, 16));

    private static (double med, double max, double rec, double wait, double read) Measure(IGpuWater w, float dt, float q, int steps, int reps)
    {
        var ms = new List<double>(); var rec = new List<double>(); var wait = new List<double>(); var read = new List<double>();
        for (int r = 0; r < reps; r++) for (int s = 0; s < steps; s++)
        {
            var t0 = Stopwatch.GetTimestamp(); w.Advance(dt, q); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            rec.Add(w.LastRecordMs); wait.Add(w.LastGpuWaitMs); read.Add(w.LastReadMs);
        }
        return (Banco.Mediana(ms), ms.Max(), Banco.Mediana(rec), Banco.Mediana(wait), Banco.Mediana(read));
    }

    private static string Speed(Cfg c, double msPerStep) => F(c.presupuesto.GpuMsPorSegundo / (msPerStep * c.tiempo.PasosPorSegundo(c.agua.paso_mundo_s, 1)), "0.00") + "x";

    private static void Cost(Args a, Cfg c, Action<string> log)
    {
        var k = c.coste; uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        float side = (float)a.Dbl("lado", k.lado_m), cell = (float)a.Dbl("celda", k.celda_m);
        int steps = a.Int("steps", k.pasos_medidos), reps = a.Int("reps", k.repeticiones); double warmH = a.Dbl("warm-h", k.horas_calentamiento);
        var g = Valley(side, cell, seed, c.valle);
        log($"GPU-COSTE map={side} m cell={cell} cells={(long)g.Nx * g.Ny:N0} budget={c.presupuesto.GpuMsPorSegundo} ms GPU per real s -> ms_per_step at 10x <= {F(c.presupuesto.GpuMsPorSegundo / (c.tiempo.PasosPorSegundo(dt, 1) * 10), "0.00")} (incl. read-back of the tile summary)");
        foreach (var flow in a.Str("flows", "estiaje,primavera,pico").Split(','))
        {
            float q = c.agua.Flow(flow);
            var twin = new IntWater("twin", g, c.agua, 16, Array.Empty<int>()); twin.InitChannel(q);
            using var w = Make(g, c.agua, twin.V);
            var sw = Stopwatch.StartNew(); for (int s = 0; s < (int)(warmH * 3600 / dt); s++) w.Advance(dt, q); double warmS = sw.Elapsed.TotalSeconds;
            var m = Measure(w, dt, q, steps, reps);
            w.ReadV(out double fullMs);
            log($"GPU-COSTE {flow} q={F(q, "0.000")} device='{w.Device}': ms_per_step median={F(m.med)} max={F(m.max)} (record={F(m.rec)} submit+wait={F(m.wait)} summary_read={F(m.read)}) warm_s={F(warmS, "0.0")} substeps={w.LastN} active_tiles={w.LastActive} cells_per_substep={w.LastActive * 256:N0} | full V read-back {F(fullMs)} ms | max_speed median={Speed(c, m.med)} with_max={Speed(c, m.max)} | imbalance_units={w.Imbalance()}");
        }
    }

    private static void Storm(Args a, Cfg c, Action<string> log)
    {
        var k = c.coste; var s0 = c.tormenta; uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s, rain = c.agua.lamina_tormenta_mm * 1e-3f;
        float side = (float)a.Dbl("lado", k.lado_m); int steps = a.Int("steps", s0.pasos_coste); int agg = a.Int("agg", 1);
        var g0 = Valley(side, k.celda_m, seed, c.valle); var g = agg > 1 ? g0.Aggregate(agg) : g0;
        log($"GPU-TORMENTA map={side} m cell={g.Cell} m{(agg > 1 ? " (aggregated from 2 m)" : "")} rain={c.agua.lamina_tormenta_mm} mm in one step steps={steps}");
        foreach (var fr in a.Str("fracs", "1,0.25,0.05").Split(','))
        {
            float frac = float.Parse(fr, System.Globalization.CultureInfo.InvariantCulture);
            var twin = new IntWater("twin", g, c.agua, 16, Array.Empty<int>()); twin.InitChannel(c.agua.QEstiaje);
            var mask = Water2.RunoffMask(g0.Cell, frac, s0.escala_parche_m, seed);
            twin.Rain((x, y) => { if (agg == 1) return mask(x, y) ? rain : 0f; float s = 0; for (int j = 0; j < agg; j++) for (int i = 0; i < agg; i++) s += mask(x * agg + i, y * agg + j) ? rain : 0f; return s / (agg * agg); });
            using var w = Make(g, c.agua, twin.V);
            var ms = new List<double>(); double mx = 0; string atMax = "";
            for (int s = 0; s < steps; s++)
            {
                var t0 = Stopwatch.GetTimestamp(); w.Advance(dt, c.agua.QEstiaje); double e = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; ms.Add(e);
                if (e > mx) { mx = e; atMax = $"substeps={w.LastN} active_tiles={w.LastActive} wait={F(w.LastGpuWaitMs)} read={F(w.LastReadMs)}"; }
            }
            double med = Banco.Mediana(ms);
            log($"GPU-TORMENTA runoff={frac}: ms_per_step first10_median={F(Banco.Mediana(ms.Take(10).ToList()))} median={F(med)} max={F(mx)} | max_speed median={Speed(c, med)} worst_step={Speed(c, mx)} | at_worst {atMax} | end active_tiles={w.LastActive} imbalance_units={w.Imbalance()}");
        }
    }

    private static float Hydro(FidelidadP f, AguaP a, double h)
    {
        double t1 = f.horas_calentamiento, t2 = t1 + f.horas_subida, t3 = t2 + f.horas_meseta, t4 = t3 + f.horas_bajada;
        float lo = a.QEstiaje, hi = a.QPico;
        if (h < t1) return lo; if (h < t2) return lo + (hi - lo) * (float)((h - t1) / f.horas_subida);
        if (h < t3) return hi; if (h < t4) return hi - (hi - lo) * (float)((h - t3) / f.horas_bajada);
        return lo;
    }

    /// <summary>GPU against its CPU twin on the fidelity hydrograph (1 km): the fidelity of the method is measured on the twin (sim fid).</summary>
    private static void Equiv(Args a, Cfg c, Action<string> log)
    {
        var f = c.fidelidad; uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        var g = Valley(f.lado_m, f.celda_cand_m, seed, c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m));
        int steps = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600 / dt);
        int platEnd = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600 / dt);
        var cpu = new IntWater("twin", g, c.agua, 16, Array.Empty<int>()) { EvenSubsteps = Fused }; cpu.InitChannel(c.agua.QEstiaje);
        using var gpu = Make(g, c.agua, (int[])cpu.V.Clone());
        int nDiff = 0; var lines = new List<string>();
        void Compare(string when)
        {
            var vg = gpu.ReadV(out _); var vc = cpu.V; double unit = c.agua.UnitM3, area = (double)g.Cell * g.Cell; float thr = c.agua.profundidad_visible_min_m;
            long sg = 0, sc = 0, inter = 0, uni = 0; double maxd = 0; long diffCells = 0;
            for (int i = 0; i < vg.Length; i++)
            {
                sg += vg[i]; sc += vc[i]; double dg = vg[i] * unit / area, dc = vc[i] * unit / area; maxd = Math.Max(maxd, Math.Abs(dg - dc)); if (vg[i] != vc[i]) diffCells++;
                bool wg = dg > thr, wc = dc > thr; if (wg && wc) inter++; if (wg || wc) uni++;
            }
            lines.Add($"EQUIV {when}: volume_gpu={F(sg * unit, "0.000")} volume_cpu={F(sc * unit, "0.000")} rel_diff={(sg - sc) / (double)Math.Max(1, sc):0.0e+0} IoU(>5cm)={F(uni == 0 ? 1 : (double)inter / uni, "0.0000")} max_abs_depth_diff_m={F(maxd, "0.0000")} cells_different={diffCells:N0}/{vg.Length:N0}");
        }
        for (int s = 0; s < steps; s++)
        {
            float q = Hydro(f, c.agua, (s + 0.5) * dt / 3600.0);
            cpu.Advance(dt, q); gpu.Advance(dt, q);
            if (cpu.SubstepsLastStep != gpu.LastN) nDiff++;
            if (s == platEnd - 1) Compare("end of plateau");
        }
        Compare("end");
        log($"GPU-EQUIV 1 km hydrograph device='{gpu.Device}' steps={steps}: steps with a different substep count CPU/GPU = {nDiff}; GPU imbalance_units={gpu.Imbalance()} CPU imbalance_units={cpu.Imbalance()}; bitwise equal V = {cpu.V.SequenceEqual(gpu.ReadV(out _))}");
        foreach (var l in lines) log(l);
    }

    private static void Debug(Args a, Cfg c, Action<string> log)
    {
        uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        var g = Valley(1000, 2, seed, c.valle);
        var cpu = new IntWater("twin", g, c.agua, 16, Array.Empty<int>()) { EvenSubsteps = Fused }; cpu.InitChannel(c.agua.QEstiaje);
        using var w = Make(g, c.agua, (int[])cpu.V.Clone());
        float q = (float)a.Dbl("q", c.agua.QEstiaje);
        for (int s = 0; s < a.Int("steps", 5); s++)
        {
            cpu.Advance(dt, q); w.Advance(dt, q);
            var vg = w.ReadV(out _); long diff = 0, sumg = 0; int first = -1;
            for (int i = 0; i < vg.Length; i++) { sumg += vg[i]; if (vg[i] != cpu.V[i]) { diff++; if (first < 0) first = i; } }
            log($"DEBUG step {s}: cpu N={cpu.SubstepsLastStep} active={cpu.ProcessCount} imb={cpu.Imbalance()} | gpu N={w.LastN} active={w.LastActive} imb={w.Imbalance()} | cells_diff={diff} first=({(first < 0 ? "-" : $"{first % g.Nx},{first / g.Nx}")})");
        }
    }

    /// <summary>Hash of the GPU state after the same 60 steps, twice (pico 30 + estiaje 30, storm 25 % at step 0), and the read-back sizes.</summary>
    private static void Det(Args a, Cfg c, Action<string> log)
    {
        uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s, rain = c.agua.lamina_tormenta_mm * 1e-3f;
        var g = Valley(1000, 2, seed, c.valle);
        var hashes = new List<string>();
        for (int run = 0; run < 3; run++)
        {
            var twin = new IntWater("twin", g, c.agua, 16, Array.Empty<int>()); twin.InitChannel(c.agua.QEstiaje);
            var mask = Water2.RunoffMask(g.Cell, 0.25f, c.tormenta.escala_parche_m, seed); twin.Rain((x, y) => mask(x, y) ? rain : 0f);
            using var w = Make(g, c.agua, twin.V);
            for (int s = 0; s < 60; s++) w.Advance(dt, s < 30 ? c.agua.QPico : c.agua.QEstiaje);
            hashes.Add($"run{run}=0x{w.Hash():X16}(imb={w.Imbalance()})");
        }
        bool same = hashes.Select(h => h[(h.IndexOf('=') + 1)..h.IndexOf('(')]).Distinct().Count() == 1;
        log($"GPU-DET 1 km 60 steps: {string.Join("  ", hashes)} -> {(same ? "IDENTICAL" : "DIFFERENT")}");
    }
}
