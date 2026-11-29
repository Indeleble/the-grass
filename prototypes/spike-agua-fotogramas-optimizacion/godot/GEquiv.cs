// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿G (la clase del juego, R = 3) equivale a su gemela con CFL local, lluvia y obstáculos? / Fecha: 2026-11-28
// bench=gpu mode=equiv2 scenario=hydro|rain|obst kernel=fused|cfl2|cfl4 [tile=8 act-every=8]: GpuWaterRender on a local device
// (same class and kernels as in the game, substep lag R = 3, synchronous submit) against its CPU twin CflWater (m from the kernel,
// lag R, even substeps) on the 1 km valley. hydro = fidelity hydrograph; rain = 20 mm over 1 h on 100 % runoff from estiaje;
// obst = hydrograph with a 10×10 block (max footprint z + 2.5 m) on the channel at mid map, on at step 120 and off at step 240.
using Base;
using Base.Valle;

namespace SpikeGodot;

public static class GEquiv
{
    private static string F(double v, string f = "0.####") => Registro.F(v, f);

    private static float Hydro(FidelidadP f, AguaP a, double h)
    {
        double t1 = f.horas_calentamiento, t2 = t1 + f.horas_subida, t3 = t2 + f.horas_meseta, t4 = t3 + f.horas_bajada;
        float lo = a.QEstiaje, hi = a.QPico;
        if (h < t1) return lo; if (h < t2) return lo + (hi - lo) * (float)((h - t1) / f.horas_subida);
        if (h < t3) return hi; if (h < t4) return hi - (hi - lo) * (float)((h - t3) / f.horas_bajada);
        return lo;
    }

    public static void Run(Args a, Cfg c, Action<string> log)
    {
        var f = c.fidelidad; uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        string scen = a.Str("scenario", "hydro"); string kernel = a.Str("kernel", "fused"); GpuWaterRender.Kernel = kernel; GpuWaterRender.Opts = a.Str("opt", "");
        int m = GCfl.CflFactor(kernel); int lag = a.Int("lag", c.lts.retardo_subpasos_gpu);
        float kappa = kernel.EndsWith("v") ? 1f : 0f; // G cfl<m> = twin cfl<m>-i-k0; cfl<m>v = cfl<m>-i
        var g = Grid.From(new Terrain(f.lado_m, f.celda_cand_m, seed, c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m), 16));
        var gt = g.Clone();
        int steps = scen == "rain" ? Water2.StormSteps(1, dt) + (int)(3600 / dt) : (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600 / dt);
        // kernel fi = fused with fully implicit friction (alpha from alfa=, default the data value) = twin with FullyImplicit
        var cpu = new CflWater("twin", gt, c.agua, 16, Array.Empty<int>(), m, lag, null, kernel == "fi" || (m > 1 && kernel.Contains("fi"))) { Interleave = m > 1, Kappa = kappa }; // G's local CFL is always interleaved
        cpu.InitChannel(c.agua.QEstiaje);
        using var gpu = new GpuWaterRender(null, g, c.agua, (int[])cpu.V.Clone(), lag);
        double unit = c.agua.UnitM3, area = (double)g.Cell * g.Cell;
        // rain: block hyetogram over 1 h on the 100 % mask
        int rainSteps = Water2.StormSteps(1, dt), total = (int)Math.Round(c.agua.lamina_tormenta_mm * 1e-3 * area / unit);
        Func<int, int, bool>? mask = null;
        if (scen == "rain") { mask = Water2.RunoffMask(g.Cell, 1f, c.tormenta.escala_parche_m, seed); gpu.SetRainMask(mask); }
        // obstacle block
        int[] oc = Array.Empty<int>(); float[] oz = Array.Empty<float>(), oz0 = Array.Empty<float>();
        if (scen == "obst")
        {
            int x0 = g.Nx / 2 - 5; var ys = Enumerable.Range(0, g.Ny).Where(y => g.IsChannel(g.Nx / 2, y)).ToList(); int y0 = ys[ys.Count / 2] - 5;
            var cells = new List<int>(); for (int y = y0; y < y0 + 10; y++) for (int x = x0; x < x0 + 10; x++) cells.Add(y * g.Nx + x);
            oc = cells.ToArray(); oz0 = oc.Select(i => g.Z[i]).ToArray(); float top = oz0.Max() + 2.5f; oz = oc.Select(_ => top).ToArray();
        }
        log($"GPU-EQUIV2 scenario={scen} kernel={kernel} opt={(GpuWaterRender.Opts.Length > 0 ? GpuWaterRender.Opts : "-")} alfa={F(c.agua.alfa_cfl, "0.00")} m={m} lag={lag} tile={c.agua.tamano_trozo} act_every={c.agua.activacion_cada_subpasos} 1 km steps={steps} device='{gpu.Device}'");
        int nDiff = 0; var lines = new List<string>();
        void Compare(string when)
        {
            var vg = gpu.ReadV(); var vc = cpu.V; float thr = c.agua.profundidad_visible_min_m;
            long sg = 0, sc = 0, inter = 0, uni = 0, diffCells = 0; double maxd = 0;
            for (int i = 0; i < vg.Length; i++)
            {
                sg += vg[i]; sc += vc[i]; double dg = vg[i] * unit / area, dc = vc[i] * unit / area; maxd = Math.Max(maxd, Math.Abs(dg - dc)); if (vg[i] != vc[i]) diffCells++;
                bool wg = dg > thr, wc = dc > thr; if (wg && wc) inter++; if (wg || wc) uni++;
            }
            lines.Add($"EQUIV2 {when}: volume_gpu={F(sg * unit, "0.000")} volume_cpu={F(sc * unit, "0.000")} rel_diff={(sg - sc) / (double)Math.Max(1, sc):0.0e+0} IoU(>5cm)={F(uni == 0 ? 1 : (double)inter / uni)} max_abs_depth_diff_m={F(maxd)} cells_different={diffCells:N0}/{vg.Length:N0}");
        }
        for (int s = 0; s < steps; s++)
        {
            float q = scen == "rain" ? c.agua.QEstiaje : Hydro(f, c.agua, (s + 0.5) * dt / 3600.0);
            int ru = scen == "rain" ? Water2.HyetoUnits(total, rainSteps, s) : 0;
            if (ru > 0) { float d = (float)(ru * unit / area); cpu.Rain((x, y) => mask!(x, y) ? d : 0f); }
            if (scen == "obst" && (s == 120 || s == 240))
            {
                var zz = s == 120 ? oz : oz0; gpu.EditZ(oc, zz); for (int k = 0; k < oc.Length; k++) gt.Z[oc[k]] = zz[k];
            }
            cpu.Advance(dt, q); gpu.RecordStep(dt, q, ru);
            if (cpu.CoarseLastStep != gpu.LastN) nDiff++;
            if (s == steps / 2 - 1) Compare("mid run");
        }
        Compare("end");
        log($"GPU-EQUIV2 result: steps with a different coarse substep count CPU/GPU = {nDiff}; GPU imbalance_units={gpu.Imbalance()} CPU imbalance_units={cpu.Imbalance()}; gpu_overflows={gpu.Overflows} fine_overflows={gpu.FineOverflows} max_fine_list={gpu.MaxFineSeen}; bitwise equal V = {cpu.V.SequenceEqual(gpu.ReadV())}; gpu_hash=0x{gpu.Hash():X16} cpu_hash=0x{cpu.Hash():X16}");
        foreach (var l in lines) log(l);
    }
}
