// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
using System.Diagnostics;
using static SpikeAgua.Program;

namespace SpikeAgua;

/// <summary>
/// Part D: storm over the whole map. The infiltration of the daily step (hidrología F2) is not modelled here: the surface only gets
/// the excess, so the scenario parameter is the fraction of the map that produces runoff (patches of tormenta.escala_parche_m
/// chosen by a seeded hash). The rain of the day can be applied in one step or spread over K steps.
/// </summary>
public static class StormScenarios
{
    private static uint Mix(uint h) { h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16; return h; }

    public static Func<int, int, bool> RunoffMask(Terrain t, float fraction, float patchM, uint seed)
    {
        return (x, y) =>
        {
            uint px = (uint)((x + 0.5f) * t.Cell / patchM), py = (uint)((y + 0.5f) * t.Cell / patchM);
            uint h = Mix(seed ^ Mix(px * 0x9E3779B1u + py * 0x85EBCA77u));
            return (h & 0xFFFFFF) / (float)0x1000000 < fraction;
        };
    }

    private static void Rain(IMethod m, Func<int, int, bool> mask, float depth)
    {
        switch (m)
        {
            case ExplicitMethod e: e.W.AddDepthFn((x, y) => mask(x, y) ? depth : 0f); break;
            case ImplicitMethod i: i.W.AddDepthFn((x, y) => mask(x, y) ? depth : 0f); break;
            default: throw new NotSupportedException(m.Name);
        }
    }

    public static void Run(Args a, Params p0, int th)
    {
        var c = p0.coste; var ag = p0.agua; var s0 = p0.tormenta;
        uint seed = (uint)a.Int("seed", 42);
        float cell = (float)a.Dbl("celda", c.celda_m); int lado = a.Int("lado", (int)c.lado_m);
        var specs = a.Flag("only-det") ? Array.Empty<string>() : a.Str("methods", "exp,imp").Split(',');
        int steps = a.Int("steps", 120);
        float dt = ag.paso_mundo_s;
        var t = new Terrain(lado, cell, seed, p0.valle, th);
        Log($"STORM map={lado} m cell={cell} m cells={(long)t.Nx * t.Ny:N0} rain={ag.lamina_tormenta_mm} mm steps measured={steps} x {dt}s threads={th} budget_1x_ms_per_step={F(p0.presupuesto.MsPorSegundoMax / p0.tiempo.PasosPorSegundo(dt, 1), "0.0")}");
        float rainM = ag.lamina_tormenta_mm * 1e-3f;
        foreach (var spec in specs)
            foreach (float frac in s0.fracciones_escorrentia)
                foreach (int k in s0.repartos_pasos)
                {
                    var m = Scenarios.Make(spec, t, p0, th, Array.Empty<int>());
                    m.Init(ag.QEstiaje);
                    var mask = RunoffMask(t, frac, s0.escala_parche_m, seed);
                    var ms = new List<double>(); long maxCells = 0;
                    var swAll = Stopwatch.StartNew();
                    for (int s = 0; s < steps; s++)
                    {
                        if (s < k) Rain(m, mask, rainM / k);
                        var sw = Stopwatch.StartNew(); m.Advance(dt, ag.QEstiaje); ms.Add(sw.Elapsed.TotalMilliseconds);
                    }
                    double med = MedianOf(ms), mx = ms.Max(), tot = swAll.Elapsed.TotalMilliseconds;
                    double steps1x = p0.tiempo.PasosPorSegundo(dt, 1);
                    Log($"STORM {spec} runoff_fraction={frac} spread_steps={k}: ms_per_step first_10_median={F(MedianOf(ms.Take(10).ToList()), "0.0")} median={F(med, "0.0")} max={F(mx, "0.0")} total_s={F(tot / 1000, "0.0")} | share_at_1x(median)={F(100 * med * steps1x / 1000, "0")}% share_at_1x(max)={F(100 * mx * steps1x / 1000, "0")}% | max_speed_for_peak_step={F(p0.presupuesto.MsPorSegundoMax / (mx * steps1x), "0.00")}x | {m.Info()}");
                }
        // D2: hash with thread counts and step grouping (one world step per call vs the same steps issued in bursts)
        if (a.Flag("det"))
        {
            var td = new Terrain(1000, cell, seed, p0.valle, th);
            var mk = RunoffMask(td, 0.25f, s0.escala_parche_m, seed);
            var res = new List<string>();
            foreach (var (label, thr, burst) in new[] { ("16t_single", 16, 1), ("16t_burst12", 16, 12), ("8t", 8, 1), ("1t", 1, 1) })
            {
                var m = Scenarios.Make("exp", td, p0, thr, Array.Empty<int>());
                m.Init(ag.QEstiaje);
                int total = 48;
                for (int s = 0; s < total; s += burst)
                {
                    for (int b = 0; b < burst; b++) { int idx = s + b; if (idx < 24) Rain(m, mk, rainM / 24f); m.Advance(dt, ag.QEstiaje); }
                }
                res.Add($"{label}=0x{m.Hash():X16}");
            }
            Log("D2 hashes (storm 25 % runoff spread over 24 steps, 48 steps): " + string.Join("  ", res) + (res.Select(r => r[(r.IndexOf('=') + 1)..]).Distinct().Count() == 1 ? "  -> IDENTICAL" : "  -> DIFFERENT"));
        }
    }
}
