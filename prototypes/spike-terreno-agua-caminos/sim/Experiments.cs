// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Diagnostics;
using static Spike.Program;

namespace Spike;

public static class Experiments
{
    public const float FactorCalendario = 365f / 60f; // 15 dias por estacion, 60 por ano (partida/tiempo)

    public static (float size, float cell, uint seed, int threads) Common(Args a) =>
        ((float)a.Dbl("size-km", 4) * 1000f, (float)a.Dbl("cell", 1.5), (uint)a.Int("seed", 1), a.Int("threads", 0));

    private static float Inflow(string scenario, AguaParams w, float fc) => scenario switch
    {
        "estiaje" => w.caudal_verano_m3s * fc,
        "primavera" or "tormenta" => w.caudal_primavera_m3s * fc,
        "pico" => w.caudal_primavera_m3s * fc + w.caudal_primavera_m3s * w.factor_pico_crecida,
        _ => w.caudal_primavera_m3s * fc
    };

    public static void Gen(Args a, Params p)
    {
        var (size, cell, seed, th) = Common(a);
        int reps = a.Int("reps", 3);
        var ts = new List<double>();
        ulong hash = 0; long cells = 0;
        for (int r = 0; r < reps + 1; r++)
        {
            var sw = Stopwatch.StartNew();
            var t = new Terrain(size, cell, seed, p.valle, th);
            sw.Stop();
            if (r > 0) ts.Add(sw.Elapsed.TotalMilliseconds);
            cells = (long)t.Nx * t.Ny;
            hash = HashZ(t.Z);
        }
        Log($"gen size={size}m cell={cell}m cells={cells:N0} median_ms={F(MedianOf(ts), "0")} max_ms={F(ts.Max(), "0")} hashZ={hash:X16} z_mb={cells * 4 / 1048576}");
    }

    public static ulong HashZ(float[] z)
    {
        ulong h = 14695981039346656037UL;
        for (long i = 0; i < z.LongLength; i++) h = (h ^ BitConverter.SingleToUInt32Bits(z[i])) * 1099511628211UL;
        return h;
    }

    public static void Mem(Args a, Params p)
    {
        var (size, cell, seed, th) = Common(a);
        long before = GC.GetTotalMemory(true);
        var sw = Stopwatch.StartNew();
        var t = new Terrain(size, cell, seed, p.valle, th);
        double gen = sw.Elapsed.TotalSeconds;
        var w = new Water(t, p.agua, th);
        long after = GC.GetTotalMemory(true);
        long cells = (long)t.Nx * t.Ny;
        int tiles = w.TilesX * w.TilesY;
        Log($"mem size={size}m cell={cell}m cells={cells:N0} bytes_per_cell=16 managed_mb={(after - before) / 1048576} working_set_mb={Process.GetCurrentProcess().WorkingSet64 / 1048576} gen_s={F(gen)} tiles={tiles}");
    }

    public static void WaterRun(Args a, Params p)
    {
        var (size, cell, seed, th) = Common(a);
        string scen = a.Str("scenario", "primavera");
        bool dense = a.Flag("dense");
        float fc = (float)a.Dbl("fc", FactorCalendario);
        double warm = a.Dbl("warm-s", 20000), measure = a.Dbl("measure-s", 600);
        var t = new Terrain(size, cell, seed, p.valle, th);
        var w = new Water(t, p.agua, th) { Sparse = true };
        float q = Inflow(scen, p.agua, fc);
        w.InfiltrationMps = 0.050 / 86400.0; // limo, k_infiltracion 50 mm/dia (event rate, unscaled)
        if (scen == "tormenta") w.AddUniformDepth(p.agua.lamina_tormenta_mm / 1000f);
        Log($"water scenario={scen} Q={F(q)}m3/s size={size} cell={cell} cells={(long)t.Nx * t.Ny:N0} dense={dense} threads={w.Threads}");
        double clock = 0; long sub = 0;
        var sw = Stopwatch.StartNew();
        while (clock < warm) { float dt = w.ChooseDt(); w.Step(dt, q); clock += dt; sub++; }
        Log($"warm world_s={F(clock, "0")} substeps={sub:N0} wall_s={F(sw.Elapsed.TotalSeconds)} active_tiles={w.ActiveTilesLastTick}/{w.TilesX * w.TilesY}");
        long wet = 0; for (long i = 0; i < w.D.LongLength; i++) if (w.D[i] > p.agua.profundidad_activa_m) wet++;
        Log($"state wet_cells={wet:N0} wet_frac={F(wet / (double)w.D.LongLength, "0.0000")}");
        w.Sparse = !dense;
        int fixedSub = a.Int("substeps", 0);
        if (fixedSub > 0)
        {
            var sw3 = Stopwatch.StartNew();
            float dt0 = w.ChooseDt();
            for (int k = 0; k < fixedSub; k++) w.Step(dt0, q);
            double msSub = sw3.Elapsed.TotalMilliseconds / fixedSub;
            Log($"result fixed_substeps={fixedSub} dt={F(dt0, "0.000")} ms_per_substep={F(msSub, "0.000")} substeps_per_paso={F(p.agua.paso_mundo_s / dt0, "0.0")} ms_per_paso_derived={F(msSub * p.agua.paso_mundo_s / dt0, "0")} processed_frac={F(w.CellsProcessedLastTick / (double)w.D.LongLength, "0.0000")}");
            return;
        }
        var perPaso = new List<double>(); var subPerPaso = new List<int>(); var fracActive = new List<double>();
        double paso = p.agua.paso_mundo_s;
        int pasos = (int)(measure / paso);
        for (int k = 0; k < pasos; k++)
        {
            double acc = 0; int n = 0;
            var s2 = Stopwatch.StartNew();
            while (acc < paso - 1e-6) { float dt = MathF.Min(w.ChooseDt(), (float)(paso - acc)); w.Step(dt, q); acc += dt; n++; fracActive.Add(w.CellsProcessedLastTick / (double)((long)t.Nx * t.Ny)); }
            perPaso.Add(s2.Elapsed.TotalMilliseconds); subPerPaso.Add(n);
        }
        double med = MedianOf(perPaso), max = perPaso.Max();
        double mSub = subPerPaso.Average();
        Log($"result ms_per_paso_{paso}s median={F(med, "0.0")} max={F(max, "0.0")} substeps_per_paso={F(mSub, "0.0")} ms_per_substep={F(med / mSub, "0.000")} cells_per_s={(long)(fracActive.Average() * t.Nx * t.Ny * mSub / (med / 1000)):N0} processed_frac={F(fracActive.Average(), "0.0000")} maxDepth={F(w.MaxDepth)} dt={F(w.ChooseDt())}");
        foreach (double v in a.Str("speeds", "1,5,50").Split(',').Select(double.Parse))
        {
            double pasosPerS = v * 86400.0 / 240.0 / paso; // duracion_dia_real_s = 240
            Log($"  speed={v}x needs {F(pasosPerS, "0.0")} pasos/s -> water budget at median = {F(med * pasosPerS / 10, "0.0")}% of the second");
        }
        double vol = w.TotalVolume();
        double ledger = w.VolumeIn - w.VolumeOut();
        Log($"mass volume_m3={F(vol, "0.00")} ledger_m3={F(ledger, "0.00")} rel_err={F(Math.Abs(vol - ledger) / Math.Max(1, ledger), "0.0e+0")} hash={w.Hash():X16}");
    }

    public static void Determinism(Args a, Params p)
    {
        var (size, cell, seed, th) = Common(a);
        double secs = a.Dbl("world-s", 3000);
        float q = Inflow("pico", p.agua, FactorCalendario);
        var runs = new List<(string name, ulong hz, ulong hw)>();
        foreach (var (name, threads, dense) in new[] { ("1h-a", 1, false), ("1h-b", 1, false), ("Nh-a", 0, false), ("Nh-b", 0, false), ("Nh-dense", 0, true), ("1h-dense", 1, true) })
        {
            var t = new Terrain(size, cell, seed, p.valle, threads);
            var w = new Water(t, p.agua, threads) { Sparse = !dense };
            double c = 0;
            while (c < secs) { float dt = w.ChooseDt(); w.Step(dt, q); c += dt; }
            runs.Add((name, HashZ(t.Z), w.Hash()));
            Log($"det run={name} hashZ={HashZ(t.Z):X16} hashWater={w.Hash():X16} volume={F(w.TotalVolume(), "0.000")}");
        }
        bool sparseSame = runs[0].hw == runs[1].hw && runs[1].hw == runs[2].hw && runs[2].hw == runs[3].hw;
        bool denseSame = runs[4].hw == runs[5].hw;
        bool sparseVsDense = runs[0].hw == runs[4].hw;
        Log($"det result: same-config-repeat+threads(sparse)={sparseSame} dense 1h==Nh={denseSame} sparse==dense={sparseVsDense}");
    }

    public static void MassAndStability(Args a, Params p)
    {
        var (size, cell, seed, th) = Common(a);
        var t = new Terrain(size, cell, seed, p.valle, th);
        var w = new Water(t, p.agua, th);
        float qHigh = Inflow("pico", p.agua, FactorCalendario);
        double c = 0; int neg = 0; double minD = 0;
        var sw = new List<(double t, double outflowRate)>();
        // phase 1: ramp up with the pico, phase 2: gate closed (inflow 0) at tClose, phase 3: reopened
        double tClose = a.Dbl("t-close", 6000), tOpen = a.Dbl("t-open", 9000), tEnd = a.Dbl("t-end", 14000);
        double lastOut = 0, lastT = 0; double lastSample = 0;
        double sign = 0; int signChanges = 0; double prevRate = 0, amp = 0;
        while (c < tEnd)
        {
            float q = (c >= tClose && c < tOpen) ? 0f : qHigh;
            float dt = w.ChooseDt(); w.Step(dt, q); c += dt;
            if (c - lastSample >= 60)
            {
                double o = w.VolumeOut(); double rate = (o - lastOut) / (c - lastT);
                if (c > tOpen + 600 && Math.Abs(rate - prevRate) > 1e-9) { double s = Math.Sign(rate - prevRate); if (sign != 0 && s != sign) signChanges++; sign = s; amp = Math.Max(amp, Math.Abs(rate - prevRate)); }
                prevRate = rate; lastOut = o; lastT = c; lastSample = c;
                if (((int)(c / 60)) % 20 == 0) Log($"  t={F(c, "0")} outflow_m3s={F(rate, "0.0000")} volume_m3={F(w.TotalVolume(), "0")}");
            }
        }
        for (long i = 0; i < w.D.LongLength; i++) { if (w.D[i] < 0) neg++; if (w.D[i] < minD) minD = w.D[i]; }
        double vol = w.TotalVolume(), ledger = w.VolumeIn - w.VolumeOut();
        Log($"mass A6 volume={F(vol, "0.000")} ledger={F(ledger, "0.000")} rel_err={F(Math.Abs(vol - ledger) / ledger, "0.0e+0")} negative_cells={neg} minDepth={F(minD, "0.0e+0")}");
        Log($"stability A7 sign_changes_after_reopen={signChanges} max_rate_step_m3s={F(amp, "0.0e+0")}");
    }

    public static void Settle(Args a, Params p)
    {
        var (size, cell, seed, th) = Common(a);
        float fc = FactorCalendario;
        var sw = Stopwatch.StartNew();
        var t = new Terrain(size, cell, seed, p.valle, th);
        double genS = sw.Elapsed.TotalSeconds;
        var w = new Water(t, p.agua, th);
        w.InfiltrationMps = 0.050 / 86400.0;
        float q = p.agua.caudal_primavera_m3s * fc;
        // spec criteria (hidrologia regla 16): variation < 1 %/day for 5 days in a row, max 365 days, min absolute 1 m3
        double dayS = 86400, c = 0, prevVol = 0; int stable = 0, days = 0;
        var s2 = Stopwatch.StartNew();
        long sub = 0;
        double budgetS = a.Dbl("budget-s", 120);
        while (days < a.Int("max-days", 365) && s2.Elapsed.TotalSeconds < budgetS)
        {
            double end = c + dayS;
            while (c < end) { float dt = MathF.Min(w.ChooseDt(), (float)(end - c)); w.Step(dt, q); c += dt; sub++; }
            days++;
            double vol = w.TotalVolume();
            double var = Math.Abs(vol - prevVol);
            bool ok = var < Math.Max(0.01 * Math.Max(vol, 1), 1.0);
            stable = ok ? stable + 1 : 0; prevVol = vol;
            if (days <= 6 || days % 10 == 0 || stable >= 5) Log($"  day={days} volume={F(vol, "0")} delta={F(var, "0.0")} stable_days={stable} wall_s={F(s2.Elapsed.TotalSeconds, "0.0")}");
            if (stable >= 5) break;
        }
        Log($"settle size={size} cell={cell} gen_s={F(genS)} settle_days={days} converged={stable >= 5} wall_s={F(s2.Elapsed.TotalSeconds)} substeps={sub:N0} ms_per_substep={F(s2.Elapsed.TotalMilliseconds / sub, "0.000")} hash={w.Hash():X16}");
    }

    public static void Quantization(Args a, Params p)
    {
        var (size, cell, seed, th) = Common(a);
        var t = new Terrain(size, cell, seed, p.valle, th);
        // follow the channel along the thalweg: count steps where the quantised bed does not go down
        var thalweg = new List<float>();
        for (int x = 0; x < t.Nx; x++)
        {
            int y = (int)(t.CentreY[x] / t.Cell);
            thalweg.Add(t.Z[(long)y * t.Nx + x]);
        }
        Log($"quant thalweg_cells={thalweg.Count} mean_step_m={F((thalweg[0] - thalweg[^1]) / thalweg.Count, "0.00000")} min_slope_x_cell_m={F(p.valle.pendiente_cauce * t.Cell, "0.00000")}");
        int sampledUp = 0; for (int i = 1; i < thalweg.Count; i++) if (thalweg[i] - thalweg[i - 1] > 0) sampledUp++;
        Log($"quant NOTE sampled_centre_cell_bed (float32) uphill_steps={sampledUp} of {thalweg.Count - 1}: sampling the carved profile at the centre cell is not monotone, so the quantisation test below uses the analytic bed along the centreline");
        // analytic bed: floor drops pendiente_cauce per metre of x, plus the 40 m datum and the channel depth
        thalweg = Enumerable.Range(0, t.Nx).Select(i => 40f - p.valle.pendiente_cauce * (i + 0.5f) * t.Cell - p.valle.profundidad_cauce_m).ToList();
        foreach (var (name, q) in new (string, Func<float, float>)[] {
            ("float32", v => v),
            ("half16", v => (float)(Half)v),
            ("int16_cm", v => MathF.Round(v * 100f) / 100f),
            ("int16_mm(range+-32m)", v => Math.Clamp(MathF.Round(v * 1000f), -32768f, 32767f) / 1000f),
            ("int32_mm", v => MathF.Round(v * 1000f) / 1000f),
            ("int32_0.1mm", v => (float)(Math.Round(v * 10000.0) / 10000.0)) })
        {
            int flat = 0, up = 0; double maxErr = 0;
            for (int i = 1; i < thalweg.Count; i++)
            {
                float d = q(thalweg[i]) - q(thalweg[i - 1]);
                if (d == 0) flat++; else if (d > 0) up++;
                maxErr = Math.Max(maxErr, Math.Abs(q(thalweg[i]) - thalweg[i]));
            }
            Log($"quant format={name} flat_steps={flat} uphill_steps={up} of {thalweg.Count - 1} max_err_m={F(maxErr, "0.0e+0")}");
        }
    }

    public static void Network(Args a, Params p) => Network1D.Run(a, p);

    /// <summary>B4 numbers: a meandering channel of width w carved into a heightmap of a given cell (sampled at nodes), versus the exact section.</summary>
    public static void Channel(Args a, Params p)
    {
        const float Len = 600f, Wid = 60f, Depth = 0.5f, Amp = 6f, Wave = 60f, Tau = 6.2831853f;
        float Centre(float x) => Wid * 0.5f + Amp * MathF.Sin(x * Tau / Wave);
        float Carved(float x, float y, float w)
        {
            float slope = Amp * Tau / Wave * MathF.Cos(x * Tau / Wave);
            float s = MathF.Abs(y - Centre(x)) / MathF.Sqrt(1 + slope * slope);
            float half = w * 0.5f; if (s >= half) return 0; float t = s / half; return -Depth * (1 - t * t);
        }
        foreach (float w in new[] { 0.5f, 1f, 2f, 3f })
            foreach (float cell in new[] { 1.5f, 1.0f, 0.5f })
            {
                int nx = (int)(Len / cell), ny = (int)(Wid / cell);
                int missing = 0; var widths = new List<double>(); double areaSum = 0; double exact = 2.0 / 3.0 * w * Depth; int columns = 0;
                for (int i = 0; i <= nx; i++)
                {
                    float x = i * cell; int carved = 0; double area = 0;
                    for (int j = 0; j <= ny; j++) { float h = Carved(x, j * cell, w); if (h < -0.05f) carved++; area += -h * cell; }
                    // the carved area is measured along the column, the exact one across the channel: correct by the path angle
                    float slope = Amp * Tau / Wave * MathF.Cos(x * Tau / Wave); area /= MathF.Sqrt(1 + slope * slope);
                    columns++; if (carved == 0) missing++; widths.Add(carved * cell); areaSum += area;
                }
                double mean = widths.Average(), sd = Math.Sqrt(widths.Select(v => (v - mean) * (v - mean)).Average());
                Log($"chan width_m={w} cell_m={cell} columns_without_channel_pct={F(100.0 * missing / columns, "0.0")} carved_width_mean_m={F(mean, "0.00")} carved_width_sd_m={F(sd, "0.00")} section_area_ratio_vs_exact={F(areaSum / columns / exact, "0.00")}");
            }
    }
}
