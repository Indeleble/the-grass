// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
using System.Diagnostics;
using static SpikeAgua.Program;

namespace SpikeAgua;

public sealed class IntMethod : IMethod
{
    public string Name { get; }
    public Terrain T { get; }
    public readonly WaterInt W;
    private readonly SectionTable _tab;
    private readonly double _unitM3;

    public IntMethod(string name, Terrain t, Params p, int threads)
    {
        Name = name; T = t; _tab = new SectionTable(p.valle, p.agua, p.acoplado); _unitM3 = p.agua.unidad_agua_l * 1e-3;
        W = new WaterInt(t.Nx, t.Ny, t.Cell, t.Z, p.agua, threads);
        W.SetInlet(Helpers.InletCells(t, 0)); W.SetOutletColumn(t.Nx - 1);
    }

    public void Init(float qBase)
    {
        float h = Helpers.NormalDepth(_tab, T.P.pendiente_cauce, qBase);
        int u = (int)Math.Round(h * (double)T.Cell * T.Cell / _unitM3);
        for (int y = 0; y < T.Ny; y++) for (int x = 0; x < T.Nx; x++) if (T.IsChannel(x, y)) W.SetUnits((long)y * T.Nx + x, u);
    }

    public void Advance(float dt, float q) => W.Advance(dt, q);
    public double QAt(int k, double seconds) => 0;
    public float DepthAt(int x, int y) => W.DepthOf((long)y * T.Nx + x);
    public double TotalVolume() => W.UnitsStored() * _unitM3;
    public ulong Hash() => W.Hash();
    public (double vin, double vout) Ledger() => ((W.UnitsIn + W.UnitsRain) * _unitM3, W.UnitsOut() * _unitM3);
    public string Info() => $"cells_processed={W.CellsProcessedLastTick:N0} imbalance_units={W.Imbalance()}";
}

/// <summary>Part C: exact conservation with integer quantities, cost against float32, determinism across runs and thread counts.</summary>
public static class IntegerScenarios
{
    private static float Hydro(FidelidadParams f, AguaParams a, double hours)
    {
        double t1 = f.horas_calentamiento, t2 = t1 + f.horas_subida, t3 = t2 + f.horas_meseta, t4 = t3 + f.horas_bajada;
        float lo = a.QEstiaje, hi = a.QPico;
        if (hours < t1) return lo; if (hours < t2) return lo + (hi - lo) * (float)((hours - t1) / f.horas_subida);
        if (hours < t3) return hi; if (hours < t4) return hi - (hi - lo) * (float)((hours - t3) / f.horas_bajada);
        return lo;
    }

    public static void Run(Args a, Params p0, int th)
    {
        var f = p0.fidelidad; var ag = p0.agua;
        var p = p0.WithValle(p0.valle.With(f.ruido_amplitud_m, f.jitter_centro_m));
        uint seed = (uint)a.Int("seed", 42);
        float dt = ag.paso_mundo_s;
        var t = new Terrain(f.lado_m, f.celda_cand_m, seed, p.valle, th);
        int steps = (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta + f.horas_bajada + f.horas_final) * 3600.0 / dt);
        int rainStep = steps / 2;
        double unitM3 = ag.unidad_agua_l * 1e-3, areaM2 = (double)t.Cell * t.Cell;
        int rainUnits = (int)Math.Round(ag.lamina_tormenta_mm * 1e-3 * areaM2 / unitM3);
        float rainDepth = (float)(rainUnits * unitM3 / areaM2);
        Log($"INT map={f.lado_m} m cell={f.celda_cand_m} m unit={ag.unidad_agua_l} L (depth resolution {F(unitM3 / areaM2 * 1000, "0.00")} mm) steps={steps} rain {ag.lamina_tormenta_mm} mm = {rainUnits} units per cell at step {rainStep}");
        // --- C1: conservation with the same load, float32 against integer
        var wf = new ExplicitMethod("exp", t, p, th, Array.Empty<int>());
        var wi = new IntMethod("int", t, p, th);
        wf.Init(ag.QEstiaje); wi.Init(ag.QEstiaje);
        double v0f = wf.TotalVolume(), v0i = wi.TotalVolume();
        double msF = 0, msI = 0;
        for (int s = 0; s < steps; s++)
        {
            float q = Hydro(f, ag, (s + 0.5) * dt / 3600.0);
            if (s == rainStep && !a.Flag("norain")) { wf.W.AddDepthFn((x, y) => rainDepth); wi.W.AddUnitsFn((x, y) => rainUnits); }
            var sw = Stopwatch.StartNew(); wf.Advance(dt, q); msF += sw.Elapsed.TotalMilliseconds;
            sw.Restart(); wi.Advance(dt, q); msI += sw.Elapsed.TotalMilliseconds;
            if (s == (int)Math.Round((f.horas_calentamiento + f.horas_subida + f.horas_meseta) * 3600.0 / dt) - 1)
            {
                double ad0 = 0, sum0 = 0; long n0 = 0, both = 0, any = 0;
                for (int y = 0; y < t.Ny; y++) for (int x = 0; x < t.Nx; x++)
                {
                    float df = wf.DepthAt(x, y), di = wi.DepthAt(x, y);
                    bool bf = df > ag.profundidad_visible_min_m, bi = di > ag.profundidad_visible_min_m;
                    if (bf && bi) both++; if (bf || bi) { any++; sum0 += Math.Abs(df - di); n0++; }
                    ad0 = Math.Max(ad0, Math.Abs(df - di));
                }
                Log($"C1 integer vs float32 at the end of the plateau: max_abs_depth_diff_m={F(ad0, "0.0000")} mean_abs_diff_on_union_m={F(n0 == 0 ? 0 : sum0 / n0, "0.0000")} IoU_wet={F(any == 0 ? 1 : (double)both / any, "0.000")} volume_float={F(wf.TotalVolume(), "0")} m3 volume_int={F(wi.TotalVolume(), "0")} m3");
            }
        }
        // float ledger: in + rain - out - stored (double sums of float cells)
        double rainVolF = (double)rainDepth * t.Nx * t.Ny * areaM2;
        var (inF, outF) = wf.Ledger();
        double balF = inF + rainVolF - outF - wf.TotalVolume() + v0f;
        Log($"C1 float32: balance error = {F(balF, "0.000000")} m3 (relative to the water that went through {F(Math.Abs(balF) / Math.Max(1, inF + rainVolF), "0.0e+0")})  total in+rain={F(inF + rainVolF, "0")} m3");
        Log($"C1 integer : imbalance = {wi.W.Imbalance()} units (exact balance is 0)  in_units={wi.W.UnitsIn} rain_units={wi.W.UnitsRain} out_units={wi.W.UnitsOut()} stored_units={wi.W.UnitsStored()} (initial units included in stored)");
        // the initial channel units are neither "in" nor "rain": account for them
        long initUnits = (long)Math.Round(v0i / unitM3);
        Log($"C1 integer : imbalance counting the {initUnits} initial units = {wi.W.Imbalance() + initUnits}");
        int mx = 0; double ad = 0; long wetBoth = 0, wetAny = 0;
        for (int y = 0; y < t.Ny; y++) for (int x = 0; x < t.Nx; x++)
        {
            float df = wf.DepthAt(x, y), di = wi.DepthAt(x, y); ad = Math.Max(ad, Math.Abs(df - di));
            bool bf = df > ag.profundidad_visible_min_m, bi = di > ag.profundidad_visible_min_m; if (bf && bi) wetBoth++; if (bf || bi) wetAny++;
        }
        Log($"C1 integer vs float32 results: max_abs_depth_diff_m={F(ad, "0.0000")} IoU_wet={F(wetAny == 0 ? 1 : (double)wetBoth / wetAny, "0.000")} ms_per_step float={F(msF / steps, "0.0")} int={F(msI / steps, "0.0")} (includes rain step)");
        // --- C3: determinism: two runs and 1, 8, 16 threads (integer and float)
        if (a.Flag("skip-det")) return;
        int detSteps = a.Int("det-steps", 120);
        foreach (var kind in new[] { "exp", "int" })
        {
            var hashes = new List<(string, ulong)>();
            foreach (var (label, thr) in new[] { ("run1_16t", 16), ("run2_16t", 16), ("run3_8t", 8), ("run4_1t", 1) })
            {
                IMethod m = kind == "exp" ? new ExplicitMethod("exp", t, p, thr, Array.Empty<int>()) : new IntMethod("int", t, p, thr);
                m.Init(ag.QEstiaje);
                for (int s = 0; s < detSteps; s++)
                {
                    if (s == detSteps / 2) { if (m is ExplicitMethod em) em.W.AddDepthFn((x, y) => rainDepth); else if (m is IntMethod im) im.W.AddUnitsFn((x, y) => rainUnits); }
                    m.Advance(dt, Hydro(f, ag, (s + 0.5) * dt / 3600.0 * (steps / (double)detSteps)));
                }
                hashes.Add((label, m.Hash()));
            }
            Log($"C3 {kind} hashes after {detSteps} steps with rain: " + string.Join("  ", hashes.Select(h => $"{h.Item1}=0x{h.Item2:X16}")) + (hashes.All(h => h.Item2 == hashes[0].Item2) ? "  -> IDENTICAL" : "  -> DIFFERENT"));
        }
    }
}
