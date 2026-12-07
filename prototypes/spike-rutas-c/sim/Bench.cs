// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 ¿qué algoritmo, vecindad y caché sostienen las rutas de 1.000 colonos en 4 M y 16 M de celdas? / Fecha: 2026-12-03
// Measurements M1–M5 of the ficha (M6 memory is printed inside each one). One file per command in resultados/.
using System.Diagnostics;
using Base;
using Gen;

namespace Rutas;

public enum Alg { A, Aw, C, Cw }

public sealed class Env
{
    public Nav G = null!; public Colony C = null!; public Sectors S = null!; public RP Rp = null!;
    public List<int> NewRoad = new(), Bridges = new();   // SP-6b
}

public static class Bench
{
    public static int Dilate = 1;   // corridor dilation in sectors (option C); --dilate
    static string F(double v, string f = "0.000") => Registro.F(v, f);

    public static Env Make(Args a, P p, Registro log, int sector = 16)
    {
        var rp = Json.Load<RP>(Json.Path_(a, "rutas", "rutas.params.json")); Dilate = a.Int("dilate", 1); log.Line($"# corridor dilate={Dilate}");
        rp.colonos = a.Int("colonos", rp.colonos);
        var t0 = Stopwatch.GetTimestamp();
        var w = new World(p, a.Str("seed", "valle-1")) { Threads = Environment.ProcessorCount }; w.Run();
        double genMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        t0 = Stopwatch.GetTimestamp();
        var e = new Env { Rp = rp, G = new Nav(w, rp) };
        e.C = new Colony(e.G, w.StartCell, XxHash64.OfText("colonia-" + a.Str("seed", "valle-1")));
        double navMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        t0 = Stopwatch.GetTimestamp();
        e.S = new Sectors(e.G, sector); e.S.Build();
        double secMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        var g = e.G; long blocked = 0, wet = 0, ford = 0; for (int k = 0; k < g.N; k++) { if (g.Slow[k] == 0) blocked++; if (g.WaterDepth[k] > 0) { wet++; if (g.Slow[k] != 0) ford++; } }
        log.Line($"world: W={g.W} cells={g.N} gen_ms={F(genMs, "0")} nav+colony_ms={F(navMs, "0")} sectors{sector}_build_ms={F(secMs, "0.0")} start=({e.C.Cx},{e.C.Cy}) impassable_pct={F(100.0 * blocked / g.N, "0.00")} wet_cells={wet} fordable={ford} road_cells={e.C.RoadCells} footbridge_cells={e.C.BridgeCells} wall_faces={e.C.WallFaces} H_orth_ms={g.HOrth} H_diag_ms={g.HDiag} max_slope_permil={g.MaxS}");
        log.Line($"sectors{sector}: regions={e.S.RCount} components={e.S.Components} edges={e.S.Edges_()} bytes={e.S.Bytes}");
        GC.Collect();
        return e;
    }

    // ---------------------------------------------------------------- helpers
    public static int DirOf(Nav g, int delta) { for (int d = 0; d < 8; d++) if (g.Off[d] == delta) return d; return -1; }

    /// <summary>Real cost of a cell path with the full model, or -1 if a step does not exist (crosses a wall or a forbidden slope).</summary>
    public static long PathCost(Nav g, List<int> path)
    {
        long sum = 0;
        for (int i = 0; i + 1 < path.Count; i++)
        {
            int c = path[i]; int d = DirOf(g, path[i + 1] - c); if (d < 0) return -1;
            int s = g.Step(c, c % g.W, c / g.W, d); if (s == 0) return -1; sum += s;
        }
        return sum;
    }

    /// <summary>Turn vertices of a cell path (ADR-0010 publishes the route as turn vertices).</summary>
    public static int[] Vertices(List<int> path, int cost, bool wetFlag)
    {
        var v = new List<int>(16) { cost, wetFlag ? 1 : 0 };
        if (path.Count == 0) return v.ToArray();
        v.Add(path[0]);
        for (int i = 1; i + 1 < path.Count; i++) if (path[i] - path[i - 1] != path[i + 1] - path[i]) v.Add(path[i]);
        if (path.Count > 1) v.Add(path[^1]);
        return v.ToArray();
    }

    public static int Route(Searcher s, Sectors sec, int src, int dst, Alg alg, ref int fallbacks)
    {
        if (alg == Alg.A) return s.AStar(src, dst, 100, false);
        if (alg == Alg.Aw) return s.AStar(src, dst, 150, false);
        if (!s.Corridor(sec, src, dst, Dilate)) return -1;
        int r = s.AStar(src, dst, alg == Alg.C ? 100 : 150, true);
        if (r < 0) { fallbacks++; r = s.AStar(src, dst, alg == Alg.C ? 100 : 150, false); }
        return r;
    }

    static double Pct(List<double> v, double q) { if (v.Count == 0) return 0; var s = v.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, (int)Math.Ceiling(q * s.Count) - 1)]; }

    static int RandomCellAt(Env e, ref Xs rng, int cx, int cy, double dMinM, double dMaxM)
    {
        var g = e.G;
        for (int t = 0; t < 50; t++)
        {
            double a = rng.Dbl() * 2 * Math.PI, r = (dMinM + rng.Dbl() * (dMaxM - dMinM)) / 2;
            int x = cx + (int)Math.Round(Math.Cos(a) * r), y = cy + (int)Math.Round(Math.Sin(a) * r);
            if ((uint)x >= (uint)g.W || (uint)y >= (uint)g.W) continue;
            int c = y * g.W + x; if (g.Slow[c] != 0) return c;
        }
        return -1;
    }

    /// <summary>JPS mask: deep water, building, or any step out of the cell too steep (and not road on both ends).</summary>
    public static byte[] JpsMask(Nav g)
    {
        var m = new byte[g.N]; int W = g.W;
        for (int c = 0; c < g.N; c++)
        {
            if (g.Slow[c] == 0) { m[c] = 1; continue; }
            int x = c % W, y = c / W;
            for (int d = 0; d < 8; d++)
            {
                int nx = x + Nav.DX[d], ny = y + Nav.DY[d]; if ((uint)nx >= (uint)W || (uint)ny >= (uint)W) continue;
                int n = ny * W + nx; if (g.Slow[n] == 0) continue;
                int sp = (d & 1) == 0 ? (g.H[n] - g.H[c]) / 20 : (g.H[n] - g.H[c]) * 100 / 2828;
                if ((sp > g.MaxS || sp < -g.MaxS) && (g.Road[c] == 0 || g.Road[n] == 0)) { m[c] = 1; break; }
            }
        }
        return m;
    }

    // ---------------------------------------------------------------- M1
    public static void Micro(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var g = e.G; var sec = e.S; int pairs = a.Int("pairs", 100);
        var srch = new Searcher(g);
        var t0 = Stopwatch.GetTimestamp(); srch.Blk = JpsMask(g); log.Line($"jps_mask_build_ms={F(Stopwatch.GetElapsedTime(t0).TotalMilliseconds, "0.0")}");
        var classes = new List<int> { 100, 300, 1000, 2000 }; if (g.W >= 4000) classes.Add(5000);
        var rng = new Xs(6);
        var names = new[] { "A", "A-w", "B-jps", "C", "C-w" };
        bool warm = false;
        if (a.Flag("solo-inalcanzables")) classes.Clear();
        foreach (int dist in classes)
        {
            var list = new List<(int s, int d)>();
            for (int t = 0; list.Count < pairs && t < pairs * 200; t++)
            {
                int s = RandomCellAt(e, ref rng, e.C.Cx, e.C.Cy, 0, dist >= 2000 ? 600 : 1500); if (s < 0) continue;
                int d = RandomCellAt(e, ref rng, s % g.W, s / g.W, dist * 0.9, dist * 1.1); if (d < 0 || !sec.Reachable(s, d)) continue;
                list.Add((s, d));
            }
            if (!warm) { foreach (var (s, d) in list.Take(10)) { int fb = 0; for (int k = 0; k < 5; k++) Run(k, s, d, ref fb); } warm = true; }
            var ms = names.Select(_ => new List<double>()).ToArray(); var exp = names.Select(_ => new List<double>()).ToArray(); var exc = names.Select(_ => new List<double>()).ToArray();
            int invalidB = 0, notFoundB = 0, fallbacks = 0, notFoundA = 0; var nodeBytes = 0L;
            foreach (var (s, d) in list)
            {
                long costA = 0;
                for (int k = 0; k < 5; k++)
                {
                    srch.Expanded = 0; var t1 = Stopwatch.GetTimestamp();
                    long cost = Run(k, s, d, ref fallbacks);
                    ms[k].Add(Stopwatch.GetElapsedTime(t1).TotalMilliseconds); exp[k].Add(srch.Expanded);
                    if (k == 2) { if (cost < 0) { notFoundB++; continue; } cost = PathCost(g, srch.Path); if (cost < 0) { invalidB++; continue; } }
                    if (k == 0) { costA = cost; if (cost < 0) notFoundA++; }
                    else if (costA > 0 && cost > 0) exc[k].Add(100.0 * (cost - costA) / costA);
                    nodeBytes = Math.Max(nodeBytes, srch.S.PeakBytes);
                }
            }
            log.Line($"class {dist} m: pairs={list.Count} A_not_found={notFoundA} C_fallbacks={fallbacks} B_not_found={notFoundB} B_invalid={invalidB} node_store_peak_bytes={nodeBytes}");
            for (int k = 0; k < 5; k++)
                log.Line($"  {names[k],-6} ms p50={F(Pct(ms[k], .5))} p95={F(Pct(ms[k], .95))} max={F(ms[k].Max())} mean={F(ms[k].Average())} | expanded p50={Pct(exp[k], .5)} max={exp[k].Max()} | excess% p50={F(Pct(exc[k], .5), "0.00")} p95={F(Pct(exc[k], .95), "0.00")} max={F(exc[k].Count > 0 ? exc[k].Max() : 0, "0.00")} n={exc[k].Count}");
        }
        // unreachable destinations with plain A* (no components): explores the whole component of the origin.
        // The storm (every wet cell cut) splits the valley, so the far bank becomes unreachable.
        sec.Update(sec.DirtyOf(g.SetStorm(true))); log.Line($"storm on: components={sec.Components}");
        int start = e.C.Cy * g.W + e.C.Cx; int compS = -1; for (int t = 0; compS < 0; t++) { int c = RandomCellAt(e, ref rng, e.C.Cx, e.C.Cy, 0, 50); if (c >= 0) { start = c; compS = sec.RComp[sec.RegionOf(c)]; } }
        int found = 0;
        for (int r = 0; r < sec.RCount && found < 5; r += 1 + sec.RCount / 97)
        {
            if (sec.RSize[r] < 1 || sec.RComp[r] == compS) continue;
            int s0 = sec.RSec[r], x0 = (s0 % sec.SW) << sec.Shift, y0 = (s0 / sec.SW) << sec.Shift, dst = -1;
            for (int y = y0; y < y0 + sec.S && dst < 0; y++) for (int x = x0; x < x0 + sec.S; x++) { int c = y * g.W + x; if (sec.RegionOf(c) == r) { dst = c; break; } }
            srch.Expanded = 0; var t1 = Stopwatch.GetTimestamp(); int res = srch.AStar(start, dst, 100, false); double tms = Stopwatch.GetElapsedTime(t1).TotalMilliseconds;
            t1 = Stopwatch.GetTimestamp(); bool reach = false; for (int k = 0; k < 1000; k++) reach |= sec.Reachable(start, dst); double compNs = Stopwatch.GetElapsedTime(t1).TotalMilliseconds * 1e6 / 1000;
            log.Line($"unreachable {found}: dst=({dst % g.W},{dst / g.W}) region_size={sec.RSize[r]} A_result={res} A_ms={F(tms, "0.0")} expanded={srch.Expanded} node_store_peak_bytes={srch.S.PeakBytes} component_check_ns={F(compNs, "0.0")} reachable={reach}");
            found++;
        }
        log.Line($"memory: nav_bytes={g.Bytes} sectors_bytes={sec.Bytes} jps_mask_bytes={g.N} gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");

        int Run(int k, int s, int d, ref int fb) => k switch
        {
            0 => Route(srch, sec, s, d, Alg.A, ref fb),
            1 => Route(srch, sec, s, d, Alg.Aw, ref fb),
            2 => srch.Jps(s, d),
            3 => Route(srch, sec, s, d, Alg.C, ref fb),
            _ => Route(srch, sec, s, d, Alg.Cw, ref fb),
        };
    }

    // ---------------------------------------------------------------- M2
    public static void Campo(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var g = e.G; var q = new Heap(); int dest = e.C.Comedor[0];
        var radii = new List<int> { 250, 500, 1000, (int)(g.W * 2) };
        var srch = new Searcher(g);
        foreach (int rm in radii)
            foreach (bool to in new[] { true, false })
            {
                var t = new List<double>(); Field f = null!;
                for (int pass = 0; pass < 4; pass++) { var t0 = Stopwatch.GetTimestamp(); f = Field.Build(g, dest, rm / 2, to, q); if (pass > 0) t.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); }
                string line = $"field r={rm} m {(to ? "to  " : "from")}: build_ms p50={F(Banco.Mediana(t), "0.0")} max={F(t.Max(), "0.0")} settled={f.Settled} window={f.FW}x{f.FH} bytes={f.Bytes} x12_bytes={f.Bytes * 12}";
                if (to)
                {
                    var path = new List<int>(); var ex = new List<double>(); int covered = 0, mismatch = 0, checkedN = 0; long sumCells = 0;
                    for (int i = 0; i < e.Rp.colonos; i++)
                    {
                        int h = e.C.Home[(i / 4) % e.C.Home.Count]; if (f.Cost(g, h) < 0) continue; covered++;
                        var t0 = Stopwatch.GetTimestamp(); f.Extract(g, h, path); ex.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds * 1000); sumCells += path.Count;
                        if (i % 50 == 0) { checkedN++; int c = srch.AStar(h, dest, 100, false); if (c != f.Cost(g, h) || PathCost(g, path) != c) mismatch++; }
                    }
                    var t2 = Stopwatch.GetTimestamp(); long acc = 0; for (int i = 0; i < 100000; i++) acc += f.Cost(g, e.C.Home[i % e.C.Home.Count]); double lookNs = Stopwatch.GetElapsedTime(t2).TotalMilliseconds * 1e6 / 100000;
                    line += $" | homes_covered={covered}/{e.Rp.colonos} extract_us p50={F(Banco.Mediana(ex), "0.0")} max={F(ex.Count > 0 ? ex.Max() : 0, "0.0")} mean_cells={(covered > 0 ? sumCells / covered : 0)} cost_lookup_ns={F(lookNs, "0.0")} checked_vs_A={checkedN} mismatch={mismatch} (acc={acc % 7})";
                }
                log.Line(line);
            }
        log.Line($"memory: gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");
    }

    // ---------------------------------------------------------------- M3
    public static void Conect(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var g = e.G; int W = g.W; int passes = a.Int("passes", 5);
        var label = new int[g.N]; var tf = new List<double>(); int fullComps = 0;
        for (int i = 0; i < Math.Min(passes, 3) + 1; i++) { var t0 = Stopwatch.GetTimestamp(); fullComps = Sectors.FullGridLabel(g, label); if (i > 0) tf.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); }
        log.Line($"reference full-grid labeling: ms p50={F(Banco.Mediana(tf), "0.0")} max={F(tf.Max(), "0.0")} components={fullComps} bytes={g.N * 4L}");
        label = null!; GC.Collect();
        foreach (int size in new[] { 16, 32 })
        {
            Sectors sec = null!; var tb = new List<double>();
            for (int i = 0; i < passes + 1; i++) { var t0 = Stopwatch.GetTimestamp(); sec = new Sectors(g, size); sec.Build(); if (i > 0) tb.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); }
            log.Line($"sectors {size}: build_ms p50={F(Banco.Mediana(tb), "0.0")} max={F(tb.Max(), "0.0")} regions={sec.RCount} components={sec.Components} (full grid {fullComps}) edges={sec.Edges_()} bytes={sec.Bytes}");
            // small edits: 5x5 buildings near the colony
            var rng = new Xs(33); var te = new List<double>(); var tr = new List<double>();
            for (int k = 0; k < 20; k++)
            {
                int c0 = RandomCellAt(e, ref rng, e.C.Cx, e.C.Cy, 50, 800); if (c0 < 0) continue;
                var cells = new List<int>(); var old = new List<ushort>();
                for (int j = 0; j < 5; j++) for (int i = 0; i < 5; i++) { int c = c0 + j * W + i; if (c < g.N) { cells.Add(c); old.Add(g.Slow[c]); g.Slow[c] = 0; } }
                var t0 = Stopwatch.GetTimestamp(); sec.Update(sec.DirtyOf(cells)); te.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
                for (int i = 0; i < cells.Count; i++) g.Slow[cells[i]] = old[i];
                t0 = Stopwatch.GetTimestamp(); sec.Update(sec.DirtyOf(cells)); tr.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            }
            log.Line($"  small edit (5x5 building) ms p50={F(Banco.Mediana(te))} max={F(te.Max())} | removal p50={F(Banco.Mediana(tr))} max={F(tr.Max())}");
            // split the mainland: a wall (faces) across the whole map, edge to edge, on the row below the colony
            int y0 = e.C.Cy + 300; int probeN = (e.C.Cy) * W + e.C.Cx, probeS = -1;
            for (int y = y0 + 10; y < W && probeS < 0; y++) { int c = y * W + e.C.Cx; if (g.Slow[c] != 0 && sec.Reachable(probeN, c)) probeS = c; }
            var ts = new List<double>(); var tu = new List<double>(); int compBefore = sec.Components, compAfter = 0; bool reachAfter = true, reachBack = false;
            var rowCells = new List<int>(); for (int x = 0; x < W; x++) { rowCells.Add(y0 * W + x); rowCells.Add((y0 + 1) * W + x); }
            for (int pass = 0; pass < passes; pass++)
            {
                for (int x = 0; x < W; x++) g.Wall[y0 * W + x] |= 2;
                var t0 = Stopwatch.GetTimestamp(); sec.Update(sec.DirtyOf(rowCells)); ts.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
                compAfter = sec.Components; reachAfter = probeS >= 0 && sec.Reachable(probeN, probeS);
                for (int x = 0; x < W; x++) g.Wall[y0 * W + x] &= unchecked((byte)~2);
                t0 = Stopwatch.GetTimestamp(); sec.Update(sec.DirtyOf(rowCells)); tu.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
                reachBack = probeS >= 0 && sec.Reachable(probeN, probeS);
            }
            log.Line($"  split mainland (wall of {W} faces, {sec.DirtyOf(rowCells).Count} sectors): ms p50={F(Banco.Mediana(ts))} max={F(ts.Max())} components {compBefore}->{compAfter} probe_reachable_after={reachAfter} | union ms p50={F(Banco.Mediana(tu))} max={F(tu.Max())} reachable_again={reachBack}");
            // storm: every wet cell and footbridge becomes impassable at once
            var tst = new List<double>(); var tsu = new List<double>(); var tscan = new List<double>(); int changed = 0, dirty = 0, compStorm = 0;
            for (int pass = 0; pass < passes; pass++)
            {
                var t0 = Stopwatch.GetTimestamp(); var ch = g.SetStorm(true); double scan = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
                var ds = sec.DirtyOf(ch); sec.Update(ds); tst.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); tscan.Add(scan);
                changed = ch.Count; dirty = ds.Count; compStorm = sec.Components;
                t0 = Stopwatch.GetTimestamp(); ch = g.SetStorm(false); sec.Update(sec.DirtyOf(ch)); tsu.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            }
            log.Line($"  storm (cut every wet cell and footbridge): changed_cells={changed} dirty_sectors={dirty} components={compStorm} total_ms p50={F(Banco.Mediana(tst), "0.0")} max={F(tst.Max(), "0.0")} (of which full scan for changed cells p50={F(Banco.Mediana(tscan), "0.0")}) | end of storm ms p50={F(Banco.Mediana(tsu), "0.0")}");
        }
        log.Line($"memory: nav_bytes={g.Bytes} gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");
    }

    // ---------------------------------------------------------------- M4 / M5
    public static void Jornada(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var day = e.C.Day();
        int total = day.Sum(l => l.Count); var perMotive = new int[6]; foreach (var l in day) foreach (var r in l) perMotive[r.Motive]++;
        var peaks = day.Select((l, i) => (l.Count, i)).OrderByDescending(x => x.Count).Take(6);
        log.Line($"day: requests={total} need={perMotive[1]} work={perMotive[2]} haul={perMotive[3]} leisure={perMotive[4]} | peaks: {string.Join(" ", peaks.Select(x => $"step{x.i}={x.Count}"))}");
        var configs = a.Str("configs", "A,C,Cw,C+D,Cw+D").Split(',');
        var caps = a.Str("caps", "25,50,100,200,0").Split(',').Select(int.Parse).ToArray();
        int passes = a.Int("passes", 3), threads = a.Int("threads", 1);
        var router = new Router(e, a.Int("campo-radio", 1000));
        foreach (var cfg in configs)
        {
            router.Configure(cfg);
            router.RunDay(day, 0, threads, null);   // warm-up
            foreach (int cap in caps)
            {
                var res = new List<DayResult>();
                for (int pass = 0; pass < passes; pass++) res.Add(router.RunDay(day, cap, threads, null));
                log.Line(DayResult.Median(cfg, cap, threads, res));
            }
        }
        log.Line($"memory: nav_bytes={e.G.Bytes} sectors_bytes={e.S.Bytes} gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");
    }

    public static void Hilos(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var day = e.C.Day();
        var configs = a.Str("configs", "A,Cw+D").Split(',');
        var caps = a.Str("caps", "200,0").Split(',').Select(int.Parse).ToArray();
        var ths = a.Str("threads", "1,8,24").Split(',').Select(int.Parse).ToArray();
        var router = new Router(e, a.Int("campo-radio", 1000));
        foreach (var cfg in configs)
        {
            router.Configure(cfg); router.RunDay(day, 0, ths.Max(), null);
            foreach (int cap in caps)
                foreach (int t in ths)
                {
                    var res = new List<DayResult> { router.RunDay(day, cap, t, null), router.RunDay(day, cap, t, null) };
                    log.Line(DayResult.Median(cfg, cap, t, res) + $" hashes={res[0].Hash:X16},{res[1].Hash:X16}");
                }
        }
        log.Line($"memory: gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");
    }
}

public sealed class DayResult
{
    public List<double> StepMs = new(); public int MaxWait, MaxQueue, Searches, CacheHits, FieldHits, Unreachable, Replans, Fallbacks, Pending;
    public double StormStepMs, StormUpdateMs, FieldRebuildMs, SearchMsTotal; public long CacheBytes, CacheEntries, NodePeakBytes; public ulong Hash;
    public int[] WorstSteps = [];

    static double Pct(List<double> v, double q) { var s = v.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, (int)Math.Ceiling(q * s.Count) - 1)]; }
    static string F(double v, string f = "0.000") => Registro.F(v, f);

    public static string Median(string cfg, int cap, int threads, List<DayResult> r)
    {
        double M(Func<DayResult, double> f) => Banco.Mediana(r.Select(f).ToList());
        var x = r[^1];
        return $"{cfg,-5} cap={(cap == 0 ? "none" : cap.ToString()),-4} thr={threads,-2} | step_ms p50={F(M(d => Pct(d.StepMs, .5)))} p99={F(M(d => Pct(d.StepMs, .99)))} max={F(M(d => d.StepMs.Max()), "0.0")} steps>2ms={M(d => d.StepMs.Count(v => v > 2))} steps>8.3ms={M(d => d.StepMs.Count(v => v > 8.3))} storm_step_ms={F(M(d => d.StormStepMs), "0.0")} (connectivity {F(M(d => d.StormUpdateMs), "0.0")}) | wait_max={M(d => d.MaxWait)} queue_max={M(d => d.MaxQueue)} pending_end={x.Pending} | searches={x.Searches} cache_hits={x.CacheHits} field_hits={x.FieldHits} unreachable={x.Unreachable} replans={x.Replans} fallbacks={x.Fallbacks} search_ms_total={F(M(d => d.SearchMsTotal), "0")} | field_rebuild_ms={F(x.FieldRebuildMs, "0")} cache_entries={x.CacheEntries} cache_bytes={x.CacheBytes} node_peak_bytes={x.NodePeakBytes} | worst_steps={string.Join(",", x.WorstSteps)} hash={x.Hash:X16}";
    }
}

/// <summary>Route queue for a day: FIFO, cap per step, cache by (origin, destination) cleared on every transitability change,
/// components first, optional flow fields for shared destinations, searches in parallel batches merged in request order.</summary>
public sealed class Router
{
    readonly Env e; readonly Nav g; readonly Sectors sec; readonly int radiusCells;
    Searcher[] srch = []; List<int>[] paths = [];
    Alg alg; bool fields; readonly Dictionary<long, int[]> cache = new();
    readonly Dictionary<int, Field> toF = new(), fromF = new();
    static readonly int[] Unreach = [-1, 0];

    public Router(Env env, int radiusM) { e = env; g = env.G; sec = env.S; radiusCells = radiusM / 2; }

    public void Configure(string cfg)
    {
        alg = cfg.StartsWith("Cw") ? Alg.Cw : cfg.StartsWith("C") ? Alg.C : cfg.StartsWith("Aw") ? Alg.Aw : Alg.A;
        fields = cfg.EndsWith("+D");
    }

    double BuildFields()
    {
        toF.Clear(); fromF.Clear(); if (!fields) return 0;
        var t0 = Stopwatch.GetTimestamp(); var q = new Heap();
        foreach (int d in e.C.Comedor.Concat(e.C.Almacen)) { toF[d] = Field.Build(g, d, radiusCells, true, q); fromF[d] = Field.Build(g, d, radiusCells, false, q); }
        return Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
    }

    void Ensure(int threads)
    {
        if (srch.Length >= threads) return;
        srch = Enumerable.Range(0, threads).Select(_ => new Searcher(g)).ToArray(); paths = Enumerable.Range(0, threads).Select(_ => new List<int>()).ToArray();
    }

    bool Wet(List<int> path) { foreach (int c in path) if (g.WaterDepth[c] > 0 || g.Road[c] == 2) return true; return false; }

    int[] Solve(int t, int src, int dst, ref int fieldHit, ref int fallback)
    {
        var s = srch[t]; var path = paths[t];
        if (fields)
        {
            if (toF.TryGetValue(dst, out var f) && f.Cost(g, src) >= 0) { f.Extract(g, src, path); fieldHit++; return Bench.Vertices(path, f.Cost(g, src), Wet(path)); }
            if (fromF.TryGetValue(src, out f) && f.Cost(g, dst) >= 0) { f.Extract(g, dst, path); fieldHit++; return Bench.Vertices(path, f.Cost(g, dst), Wet(path)); }
        }
        int cost = Bench.Route(s, sec, src, dst, alg, ref fallback);
        if (cost < 0) return Unreach;
        return Bench.Vertices(s.Path, cost, Wet(s.Path));
    }

    public DayResult RunDay(List<Req>[] day, int cap, int threads, Registro? log)
    {
        Ensure(threads);
        if (g.Storm) { sec.Update(sec.DirtyOf(g.SetStorm(false))); }
        cache.Clear(); var r = new DayResult(); r.FieldRebuildMs = BuildFields();
        var queue = new Queue<(Req q, int enq)>(); var lastWet = new bool[e.Rp.colonos]; var lastReq = new Req[e.Rp.colonos];
        var batch = new List<(Req q, int enq)>(); var res = new List<int[]?>(); var work = new List<int>(); var owner = new Dictionary<long, int>();
        var fh = new int[threads]; var fb = new int[threads]; var sms = new double[threads];
        ulong h = 1469598103934665603UL;
        for (int step = 0; step < day.Length; step++)
        {
            var t0 = Stopwatch.GetTimestamp();
            if (step == e.Rp.paso_tormenta || step == e.Rp.paso_fin_tormenta)
            {
                bool on = step == e.Rp.paso_tormenta;
                var tu = Stopwatch.GetTimestamp(); sec.Update(sec.DirtyOf(g.SetStorm(on))); r.StormUpdateMs = Math.Max(r.StormUpdateMs, Stopwatch.GetElapsedTime(tu).TotalMilliseconds);
                cache.Clear();
                if (on) for (int i = 0; i < lastWet.Length; i++) if (lastWet[i]) { queue.Enqueue((new Req(i, lastReq[i].Src, lastReq[i].Dst, 5), step)); r.Replans++; }
                // fields are rebuilt off the step (background); the prototype rebuilds them here but does not time it inside the step
                var stamp = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; double rb = BuildFields(); r.FieldRebuildMs = Math.Max(r.FieldRebuildMs, rb);
                t0 = Stopwatch.GetTimestamp() - (long)(stamp * Stopwatch.Frequency / 1000);
            }
            foreach (var q in day[step]) queue.Enqueue((q, step));
            r.MaxQueue = Math.Max(r.MaxQueue, queue.Count);
            batch.Clear(); int take = cap == 0 ? queue.Count : Math.Min(cap, queue.Count);
            for (int i = 0; i < take; i++) batch.Add(queue.Dequeue());
            // phase 1 (sequential, request order): components, cache, duplicates inside the batch
            res.Clear(); work.Clear(); owner.Clear(); var dupOf = new int[batch.Count];
            for (int i = 0; i < batch.Count; i++)
            {
                var q = batch[i].q; dupOf[i] = -1; r.MaxWait = Math.Max(r.MaxWait, step - batch[i].enq);
                long key = ((long)q.Src << 32) | (uint)q.Dst;
                if (!sec.Reachable(q.Src, q.Dst)) { res.Add(Unreach); r.Unreachable++; continue; }
                if (cache.TryGetValue(key, out var hit)) { res.Add(hit); r.CacheHits++; continue; }
                if (owner.TryGetValue(key, out int o)) { res.Add(null); dupOf[i] = o; r.CacheHits++; continue; }
                owner[key] = i; res.Add(null); work.Add(i);
            }
            // phase 2 (parallel): contiguous chunks, one searcher per worker
            var ts = Stopwatch.GetTimestamp();
            int nw = Math.Min(threads, work.Count);
            if (nw <= 1) Chunk(0, 0, work.Count);
            else Parallel.For(0, nw, new ParallelOptions { MaxDegreeOfParallelism = nw }, w => Chunk(w, w * work.Count / nw, (w + 1) * work.Count / nw));
            r.SearchMsTotal += Stopwatch.GetElapsedTime(ts).TotalMilliseconds;
            r.Searches += work.Count;
            // phase 3 (sequential, request order): cache insertion and publication
            for (int i = 0; i < batch.Count; i++)
            {
                var q = batch[i].q; var v = res[i] ?? res[dupOf[i]]!;
                if (dupOf[i] < 0 && res[i] != null && !ReferenceEquals(v, Unreach)) cache[((long)q.Src << 32) | (uint)q.Dst] = v;
                lastWet[q.Col] = v[1] != 0; lastReq[q.Col] = q;
                ulong vh = 0; for (int k = 2; k < v.Length; k++) vh = vh * 1099511628211UL + (uint)v[k];
                h = XxHash64.Of4(h, (ulong)q.Col, (ulong)(uint)v[0], vh, (ulong)step);
            }
            r.StepMs.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            if (step == e.Rp.paso_tormenta) r.StormStepMs = r.StepMs[^1];
        }
        for (int t = 0; t < threads; t++) { r.FieldHits += fh[t]; r.Fallbacks += fb[t]; fh[t] = fb[t] = 0; r.NodePeakBytes = Math.Max(r.NodePeakBytes, srch[t].S.PeakBytes); }
        r.Pending = queue.Count; r.Hash = h; r.CacheEntries = cache.Count;
        foreach (var kv in cache) r.CacheBytes += 8 + 24 + kv.Value.Length * 4L + 16;   // memory estimate only; the order does not matter
        r.WorstSteps = r.StepMs.Select((v, i) => (v, i)).OrderByDescending(x => x.v).Take(5).Select(x => x.i).ToArray();
        if (g.Storm) sec.Update(sec.DirtyOf(g.SetStorm(false)));
        return r;

        void Chunk(int w, int from, int to)
        {
            for (int k = from; k < to; k++) { int i = work[k]; var q = batch[i].q; res[i] = Solve(w, q.Src, q.Dst, ref fh[w], ref fb[w]); }
        }
    }
}
