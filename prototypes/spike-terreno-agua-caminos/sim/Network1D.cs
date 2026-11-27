// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Diagnostics;
using static Spike.Program;

namespace Spike;

/// <summary>
/// Option A2: 1D kinematic-wave network along the river centreline (implicit, mass conservative, downstream marching),
/// compared with the 2D single grid on a discharge step.
/// </summary>
public sealed class RiverNetwork
{
    public readonly int N;
    private readonly float[] _ds, _slope, _a, _bedWidthToDepth;
    private readonly float _w, _hb, _wFlood, _n;
    public double VolumeIn, VolumeOut;

    public RiverNetwork(Terrain t, ValleParams v, AguaParams a, int stride)
    {
        int cols = (t.Nx - 1) / stride;
        N = cols;
        _ds = new float[N]; _slope = new float[N]; _a = new float[N]; _bedWidthToDepth = Array.Empty<float>();
        for (int i = 0; i < N; i++)
        {
            int x = i * stride;
            float s = t.CentreSlope[x];
            float arc = t.Cell * stride * MathF.Sqrt(1f + s * s);
            _ds[i] = arc;
            _slope[i] = v.pendiente_cauce * t.Cell * stride / arc;
        }
        _w = v.ancho_cauce_m; _hb = v.profundidad_cauce_m; _wFlood = v.ancho_lecho_seco_m; _n = a.manning_n;
    }

    private float Area(float h) => h <= _hb ? _w * h : _w * _hb + _wFlood * (h - _hb);
    private float Depth(float area) => area <= _w * _hb ? area / _w : _hb + (area - _w * _hb) / _wFlood;

    private float Discharge(float area, float slope)
    {
        float h = Depth(area);
        float p = h <= _hb ? _w + 2f * h : _w + 2f * _hb + _wFlood * 0.02f + 2f * (h - _hb); // wetted perimeter; floodplain edge friction only
        float r = area / p;
        return area * MathF.Pow(r, 2f / 3f) * MathF.Sqrt(slope) / _n;
    }

    public double TotalVolume() { double s = 0; for (int i = 0; i < N; i++) s += _a[i] * _ds[i]; return s; }

    /// <summary>One implicit step of dt seconds. Returns discharge leaving the last section.</summary>
    public float Step(float dt, float qIn)
    {
        float qUp = qIn;
        VolumeIn += qIn * dt;
        for (int i = 0; i < N; i++)
        {
            float aOld = _a[i], aNew = aOld;
            for (int it = 0; it < 8; it++)
            {
                float f = (aNew - aOld) / dt + (Discharge(aNew, _slope[i]) - qUp) / _ds[i];
                float e = MathF.Max(aNew * 1e-3f, 1e-6f);
                float df = 1f / dt + (Discharge(aNew + e, _slope[i]) - Discharge(aNew, _slope[i])) / e / _ds[i];
                float step = f / df;
                aNew = MathF.Max(aNew - step, 0f);
                if (MathF.Abs(step) < 1e-7f * (aNew + 1e-3f)) break;
            }
            _a[i] = aNew;
            qUp = Discharge(aNew, _slope[i]);
        }
        VolumeOut += qUp * dt;
        return qUp;
    }

    public void SeedSteady(float q)
    {
        for (int i = 0; i < N; i++)
        {
            float lo = 0, hi = 50;
            for (int k = 0; k < 60; k++) { float mid = 0.5f * (lo + hi); if (Discharge(mid, _slope[i]) < q) lo = mid; else hi = mid; }
            _a[i] = 0.5f * (lo + hi);
        }
        InitialVolume = TotalVolume();
    }

    public double InitialVolume;

    public float DepthAt(int i) => Depth(_a[i]);
}

public static class Network1D
{
    public static void Run(Args a, Params p)
    {
        var (size, cell, seed, th) = Experiments.Common(a);
        int stride = a.Int("stride", 5);
        float fc = Experiments.FactorCalendario;
        float qLow = p.agua.caudal_verano_m3s * fc, qHigh = p.agua.caudal_primavera_m3s * fc;
        double tEnd = a.Dbl("t-end", 16000), tStep = a.Dbl("t-step", 1000);

        // --- 1D ---
        var t = new Terrain(size, cell, seed, p.valle, th);
        var net = new RiverNetwork(t, p.valle, p.agua, stride);
        net.SeedSteady(qLow);
        var series1 = new List<double>();
        var sw = Stopwatch.StartNew(); int steps = 0;
        float dt1 = (float)a.Dbl("dt1", 60);
        for (double c = 0; c < tEnd; c += dt1) { float q = net.Step(dt1, c >= tStep ? qHigh : qLow); series1.Add(q); steps++; }
        double ms1 = sw.Elapsed.TotalMilliseconds;
        Log($"net1d sections={net.N} stride={stride} steps={steps} ms_total={F(ms1, "0.00")} ms_per_60s_step={F(ms1 / steps, "0.0000")} volume_closure_err={F(Math.Abs(net.VolumeIn - net.VolumeOut - (net.TotalVolume() - net.InitialVolume)) / Math.Max(1, net.VolumeIn), "0.0e+0")}");

        // --- 2D reference on the same step ---
        var w = new Water(t, p.agua, th);
        w.InfiltrationMps = 0;
        // spin-up at qLow until the river is full, then apply the step
        double c2 = 0; float qNow = qLow;
        var series2 = new List<double>(); double nextS = 0, lastOut = 0;
        var sw2 = Stopwatch.StartNew();
        double spin = a.Dbl("spin-s", 14000);
        while (c2 < spin) { float dt = w.ChooseDt(); w.Step(dt, qLow); c2 += dt; }
        double msSpin = sw2.Elapsed.TotalMilliseconds;
        c2 = 0; lastOut = w.VolumeOut(); nextS = 60;
        var sw3 = Stopwatch.StartNew();
        while (c2 < tEnd)
        {
            qNow = c2 >= tStep ? qHigh : qLow;
            float dt = w.ChooseDt(); w.Step(dt, qNow); c2 += dt;
            if (c2 >= nextS) { double o = w.VolumeOut(); series2.Add((o - lastOut) / 60.0); lastOut = o; nextS += 60; }
        }
        double ms2 = sw3.Elapsed.TotalMilliseconds;
        Log($"net2d cells={(long)t.Nx * t.Ny:N0} spin_ms={F(msSpin, "0")} step_ms_total={F(ms2, "0")} ms_per_60s_world={F(ms2 / (tEnd / 60), "0.0")}");

        // --- fidelity: arrival of 10/50/90 % of the step at the outlet, and RMS of the hydrograph ---
        int n = Math.Min(series1.Count, series2.Count);
        double a0 = series2.Take((int)(tStep / 60) - 5).Average(), a1 = series2.Skip(n - 30).Take(30).Average();
        double b0 = series1.Take((int)(tStep / 60) - 5).Average(), b1 = series1.Skip(n - 30).Take(30).Average();
        Log($"fidelity qOut_before: 2D={F(a0, "0.0000")} 1D={F(b0, "0.0000")}   qOut_end: 2D={F(a1, "0.0000")} 1D={F(b1, "0.0000")}  (inflow {F(qLow, "0.0000")} -> {F(qHigh, "0.0000")})");
        foreach (double fr in new[] { 0.1, 0.5, 0.9 })
        {
            double ta = Cross(series2, a0, a1, fr, 60) - tStep, tb = Cross(series1, b0, b1, fr, dt1) - tStep;
            Log($"fidelity arrival_{(int)(fr * 100)}pct delay_2D_s={F(ta, "0")} delay_1D_s={F(tb, "0")} diff_s={F(tb - ta, "0")}");
        }
        double rms = 0; int cnt = 0;
        for (int i = 0; i < n; i++)
        {
            double ts = i * 60.0; int j = Math.Min(series1.Count - 1, (int)(ts / dt1));
            double na = (series2[i] - a0) / (a1 - a0 + 1e-9), nb = (series1[j] - b0) / (b1 - b0 + 1e-9);
            rms += (na - nb) * (na - nb); cnt++;
        }
        Log($"fidelity rms_normalised_hydrograph={F(Math.Sqrt(rms / cnt), "0.000")}");
    }

    private static double Cross(List<double> s, double lo, double hi, double frac, double dt)
    {
        double target = lo + frac * (hi - lo);
        for (int i = 1; i < s.Count; i++) if (s[i] >= target) return i * dt;
        return double.NaN;
    }
}
