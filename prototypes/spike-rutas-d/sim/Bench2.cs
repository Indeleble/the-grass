// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6d ¿cabe en el presupuesto de rutas el ocio elegido cerca de donde está el colono (R25), sin campos de casa? / Fecha: 2026-12-07 (copiado de SP-6c y SP-6b)
// Commands of SP-6b: rutasb-micro (check 4), rutasb-dia (checks 1, 2c, 3, 5, 6, 7), rutasb-guardar (check 2a/2b).
using System.Diagnostics;
using System.Globalization;
using Base;
using Gen;

namespace Rutas;

public static class Bench2
{
    public static int Dilate = 1;
    static string F(double v, string f = "0.000") => Registro.F(v, f);

    static void OverrideRp(RP rp, Args a)
    {
        foreach (var kv in a.Str("r", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = kv.Split('='); var prop = typeof(RP).GetProperty(parts[0]) ?? throw new ArgumentException("unknown rutas param " + parts[0]);
            object v = prop.PropertyType == typeof(int[])
                ? parts[1].Split(';').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray()
                : Convert.ChangeType(parts[1], prop.PropertyType, CultureInfo.InvariantCulture);
            prop.SetValue(rp, v);
        }
    }

    public static EdgeMode Mode(Args a) => a.Str("modo", "exact") switch { "centroid" => EdgeMode.Centroid, "estimate" => EdgeMode.Estimate, _ => EdgeMode.Exact };

    public static Env Make(Args a, P p, Registro log)
    {
        var rp = Json.Load<RP>(Json.Path_(a, "rutas", "rutas.params.json")); OverrideRp(rp, a); Dilate = a.Int("dilate", 1);
        if (a.Flag("sin-cambios")) { rp.paso_camino_terminado = -1; rp.paso_crecida = int.MaxValue / 2; rp.paso_fin_crecida = int.MaxValue / 2 + 1; }
        var t0 = Stopwatch.GetTimestamp();
        var w = new World(p, a.Str("seed", "valle-1")) { Threads = Environment.ProcessorCount }; w.Run();
        double genMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        var e = new Env { Rp = rp, G = new Nav(w, rp) };
        e.C = new Colony(e.G, w.StartCell, XxHash64.OfText("colonia-" + a.Str("seed", "valle-1")));
        e.G.InitWorld(w);
        e.NewRoad = e.C.NewRoadCells(); e.Bridges = e.C.FootbridgeCells();
        var g = e.G;
        log.Line($"world: W={g.W} cells={g.N} gen_ms={F(genMs, "0")} start=({e.C.Cx},{e.C.Cy}) wet={g.WaterDepth.Count(x => x > 0)} floodable={g.Floodable.Length} road_cells={e.C.RoadCells} footbridge_cells={e.Bridges.Count} new_road_cells={e.NewRoad.Count} wall_faces={e.C.WallFaces} buildings={e.C.Rects.Count} dilate={Dilate}");
        log.Line($"leisure (R25): colonos={rp.colonos} houses={e.C.Home.Count} puestos={e.C.Work.Count} pick={(rp.leisure_pick == 1 ? "nearest" : "ring")} R_m={rp.leisure_radius_m} N={rp.leisure_candidates} rmin_m={rp.leisure_rmin_m} bound={rp.leisure_bound_factor}xR retries={rp.leisure_retries_max} legs={rp.leisure_legs_max} puesto_dispersion_m={rp.puesto_dispersion_m} shift_stagger={rp.shift_stagger_steps} leisure_stagger={rp.leisure_stagger_steps}");
        log.Line($"rutas params: delay={rp.flow_field_delay_steps} radius_m={rp.flow_field_radius_m} count_cap={rp.routes_max_per_step} work_cap={rp.route_work_max_per_step} work_unit_lb_ms={rp.route_work_unit_lower_bound_ms} block={rp.batch_block_size} cadence={rp.road_sheet_cadence_steps} flood={rp.paso_crecida}-{rp.paso_pico_crecida}-{rp.paso_fin_crecida} max_mm={rp.crecida_nivel_max_mm} road_step={rp.paso_camino_terminado} mud={rp.factor_barro}");
        GC.Collect();
        return e;
    }

    static double Pct(List<double> v, double q) { if (v.Count == 0) return 0; var s = v.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, Math.Max(0, (int)Math.Ceiling(q * s.Count) - 1))]; }

    static int RandomCellAt(Nav g, ref Xs rng, int cx, int cy, double dMinM, double dMaxM)
    {
        for (int t = 0; t < 50; t++)
        {
            double a = rng.Dbl() * 2 * Math.PI, r = (dMinM + rng.Dbl() * (dMaxM - dMinM)) / 2;
            int x = cx + (int)Math.Round(Math.Cos(a) * r), y = cy + (int)Math.Round(Math.Sin(a) * r);
            if ((uint)x >= (uint)g.W || (uint)y >= (uint)g.W) continue;
            int c = y * g.W + x; if (g.Slow[c] != 0) return c;
        }
        return -1;
    }

    // ------------------------------------------------------------------ check 4: improved corridor
    public static void Micro(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var g = e.G; int pairs = a.Int("pairs", 100); int thr = a.Int("hilos", 4);
        var modes = new[] { EdgeMode.Centroid, EdgeMode.Exact, EdgeMode.Estimate };
        var secs = new Sectors[3];
        for (int m = 0; m < 3; m++)
        {
            var t0 = Stopwatch.GetTimestamp(); secs[m] = new Sectors(g, 16, modes[m]); secs[m].Build(thr); double ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
            var t1 = Stopwatch.GetTimestamp(); var s1 = new Sectors(g, 16, modes[m]); s1.Build(1); double ms1 = Stopwatch.GetElapsedTime(t1).TotalMilliseconds;
            log.Line($"sectors {modes[m]}: build_ms(threads={thr})={F(ms, "0")} edge_costs_ms={F(secs[m].LastEdgeCostMs, "0")} | build_ms(1 thread)={F(ms1, "0")} edge_costs_ms={F(s1.LastEdgeCostMs, "0")} regions={secs[m].RCount} edges={secs[m].Edges_()} bytes={secs[m].Bytes}");
        }
        // edit cost per mode (5x5 building near the colony, then removal), the D3 update in the step
        var rngE = new Xs(33);
        for (int m = 0; m < 3; m++)
        {
            var te = new List<double>(); var tc = new List<double>(); var rr = rngE;
            for (int k = 0; k < 20; k++)
            {
                int c0 = RandomCellAt(g, ref rr, e.C.Cx, e.C.Cy, 50, 800); if (c0 < 0) continue;
                var cells = new List<int>(); var old = new List<ushort>();
                for (int j = 0; j < 5; j++) for (int i = 0; i < 5; i++) { int c = c0 + j * g.W + i; cells.Add(c); old.Add(g.Slow[c]); g.Slow[c] = 0; }
                var t0 = Stopwatch.GetTimestamp(); secs[m].Update(secs[m].DirtyOf(cells)); te.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); tc.Add(secs[m].LastEdgeCostMs);
                for (int i = 0; i < cells.Count; i++) g.Slow[cells[i]] = old[i];
                secs[m].Update(secs[m].DirtyOf(cells));
            }
            log.Line($"  edit 5x5 {modes[m]}: update_ms p50={F(Pct(te, .5))} max={F(te.Max())} of_which_edge_costs p50={F(Pct(tc, .5))}");
        }
        var classes = new List<int> { 100, 300, 1000, 2000 }; if (g.W >= 4000) classes = a.Flag("solo-largas") ? new List<int> { 5000 } : new List<int> { 100, 300, 1000, 2000, 5000 };
        var rng = new Xs(6); var srch = new Searcher(g); var names = new[] { "C-sp6", "C-exact", "C-estim" };
        bool warm = false;
        foreach (int dist in classes)
        {
            var list = new List<(int s, int d)>();
            for (int t = 0; list.Count < pairs && t < pairs * 200; t++)
            {
                int s = RandomCellAt(g, ref rng, e.C.Cx, e.C.Cy, 0, dist >= 2000 ? 600 : 1500); if (s < 0) continue;
                int d = RandomCellAt(g, ref rng, s % g.W, s / g.W, dist * 0.9, dist * 1.1); if (d < 0 || !secs[0].Reachable(s, d)) continue;
                list.Add((s, d));
            }
            if (!warm) { foreach (var (s, d) in list.Take(10)) for (int m = 0; m < 3; m++) Corr(m, s, d, out _, out _, out _); warm = true; }
            var ms = names.Select(_ => new List<double>()).ToArray(); var cms = names.Select(_ => new List<double>()).ToArray();
            var exc = names.Select(_ => new List<double>()).ToArray(); var work = names.Select(_ => new List<double>()).ToArray();
            var aMs = new List<double>(); int fb = 0; var worst = new (double ex, int s, int d)[3];
            foreach (var (s, d) in list)
            {
                var t0 = Stopwatch.GetTimestamp(); int opt = srch.AStar(s, d, 100, false); aMs.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
                for (int m = 0; m < 3; m++)
                {
                    int cost = Corr(m, s, d, out double tot, out double cor, out int wk); if (cost < 0) { fb++; continue; }
                    ms[m].Add(tot); cms[m].Add(cor); work[m].Add(wk);
                    double x = 100.0 * (cost - opt) / opt; exc[m].Add(x); if (x > worst[m].ex) worst[m] = (x, s, d);
                }
            }
            log.Line($"class {dist} m: pairs={list.Count} A_ms p50={F(Pct(aMs, .5))} p95={F(Pct(aMs, .95))} corridor_failed={fb}");
            for (int m = 0; m < 3; m++)
                log.Line($"  {names[m],-8} ms p50={F(Pct(ms[m], .5))} p95={F(Pct(ms[m], .95))} max={F(ms[m].DefaultIfEmpty().Max())} | corridor_ms p50={F(Pct(cms[m], .5))} p95={F(Pct(cms[m], .95))} | work(sectors) p50={Pct(work[m], .5)} max={work[m].DefaultIfEmpty().Max()} | excess% p50={F(Pct(exc[m], .5), "0.00")} p95={F(Pct(exc[m], .95), "0.00")} max={F(exc[m].DefaultIfEmpty().Max(), "0.00")} n={exc[m].Count} worst=({worst[m].s % g.W},{worst[m].s / g.W})->({worst[m].d % g.W},{worst[m].d / g.W})");
        }
        log.Line($"memory: gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");

        int Corr(int m, int s, int d, out double totMs, out double corMs, out int wk)
        {
            var t0 = Stopwatch.GetTimestamp(); var lst = new List<int>(); wk = 1;
            int cost;
            if (secs[m].SecOf(s) == secs[m].SecOf(d)) { corMs = 0; cost = srch.AStar(s, d, 100, false); }
            else
            {
                bool ok = srch.CorridorList(secs[m], s, d, Dilate, lst); corMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; wk = lst.Count;
                cost = ok ? srch.AStar(s, d, 100, true) : -1;
            }
            totMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; return cost;
        }
    }

    // ------------------------------------------------------------------ the day
    sealed class Day { public Router2 R = null!; public double CloseMudMs, CloseEdgeMs; public int CloseMudCells; }

    static Day NewDay(Env e, List<Req>[] day, Args a, int threads, double pace, St? state = null)
    {
        var g = e.G; var mode = Mode(a);
        g.ResetDay(e.NewRoad, mud: false);
        // close of the previous day (roads.daily, phase 3): mud on, then the directed region costs of the whole map (parallel close)
        var t0 = Stopwatch.GetTimestamp(); int mudCells = a.Flag("sin-cambios") ? 0 : g.SetMud(true); double mudMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        var sec = new Sectors(g, 16, mode); sec.Build(threads);
        var r = new Router2(e, day, threads, a.Int("hilos-campo", 2), pace, mode, state, sec);
        return new Day { R = r, CloseMudMs = mudMs, CloseEdgeMs = sec.LastEdgeCostMs, CloseMudCells = mudCells };
    }

    public static void Dia(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var day = e.C.Day(); int threads = a.Int("hilos", 4), passes = a.Int("pasadas", 3);
        double speed = a.Dbl("ritmo", 0), pace = speed > 0 ? 1000.0 / (2.4 * speed) : 0;   // 1x = 2.4 steps/s; 50x = 120 steps/s = 8.33 ms (ADR-0002 D9)
        log.Line($"day: requests={day.Sum(l => l.Count)} threads={threads} field_threads={a.Int("hilos-campo", 2)} pace_ms={F(pace, "0.00")} mode={Mode(a)} passes={passes}");
        { var w = NewDay(e, day, a, threads, pace); w.R.RunDay(); w.R.Finish(); log.Line($"warm-up hash={w.R.D.Hash:X16}"); w.R.Dispose(); }
        var res = new List<(DayStats d, Day x)>();
        for (int pass = 0; pass < passes; pass++)
        {
            GC.Collect(); var x = NewDay(e, day, a, threads, pace); x.R.RunDay(); x.R.Finish();
            x.R.Dispose();
            res.Add((x.R.D, x)); log.Line(PassLine(pass, x.R.D, x, e.Rp));
        }
        Summary(log, res, e.Rp);
        log.Line($"memory: nav_bytes={e.G.Bytes} sectors_bytes={res[^1].x.R.Sec.Bytes} cache_entries_max={res[^1].d.CacheEntriesMax} field_copy_bytes_day={res[^1].d.CopyBytes} gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");
    }

    // ------------------------------------------------------------------ SP-6d: what each pass reports
    static bool Normal(StepM m) => m.Frontier == 0;                 // R23: stagger windows are frontier
    static bool NormalSp6c(StepM m) => m.FrontierSp6c == 0;         // SP-6b/6c definition (single shift and band steps)
    static IEnumerable<int> Window(int start, int len) => Enumerable.Range(start, Math.Max(1, len));
    static int[] LeisWin(RP rp) => Window(rp.leisure_start_step, rp.leisure_stagger_steps).ToArray();
    static int[] ShiftWin(RP rp) => rp.pasos_turno.SelectMany(t => Window(t, rp.shift_stagger_steps)).ToArray();
    static readonly int[] Canteen = [360, 780, 1200];

    sealed class PassM
    {
        public double RoutesP99, RoutesP99Sp6c, RoutesMax, RoutesP50, IdxP99, ChoiceP99All, ChoiceMax, IdxChoiceP99, TotalP99, LeisWinMax, LeisWinRoutesMax, ShiftWinRoutesMax, ShiftWinIdxMax;
        public double SearchesP99, SearchesMax, LeisSearchesMax, LeisSearchP50, LeisSearchP99, LeisSearchMax, LegP50, LegMax, RejectedPct;
    }

    static PassM Measure(DayStats d, RP rp)
    {
        var st = d.Steps; var norm = st.Where(Normal).ToList(); var n6 = st.Where(NormalSp6c).ToList();
        var lw = LeisWin(rp); var sw = ShiftWin(rp);
        return new PassM
        {
            RoutesP99 = Pct(norm.Select(m => m.Routes).ToList(), .99), RoutesP50 = Pct(norm.Select(m => m.Routes).ToList(), .5), RoutesMax = norm.Max(m => m.Routes),
            RoutesP99Sp6c = Pct(n6.Select(m => m.Routes).ToList(), .99),
            IdxP99 = Pct(norm.Select(m => m.Idx).ToList(), .99),
            ChoiceP99All = Pct(st.Select(m => m.Leisure).ToList(), .99), ChoiceMax = st.Max(m => m.Leisure),
            IdxChoiceP99 = Pct(norm.Select(m => m.Idx + m.Leisure).ToList(), .99),
            TotalP99 = Pct(norm.Select(m => m.Routes + m.Idx + m.Leisure).ToList(), .99),
            LeisWinMax = lw.Max(k => st[k].Routes + st[k].Leisure), LeisWinRoutesMax = lw.Max(k => st[k].Routes),
            ShiftWinRoutesMax = sw.Max(k => st[k].Routes), ShiftWinIdxMax = sw.Max(k => st[k].Idx),
            SearchesP99 = Pct(st.Select(m => (double)m.Searches).ToList(), .99), SearchesMax = st.Max(m => m.Searches), LeisSearchesMax = st.Max(m => m.LeisSearches),
            LeisSearchP50 = Pct(d.LeisSearchMs, .5), LeisSearchP99 = Pct(d.LeisSearchMs, .99), LeisSearchMax = d.LeisSearchMs.DefaultIfEmpty().Max(),
            LegP50 = Pct(d.LeisLegM, .5), LegMax = d.LeisLegM.DefaultIfEmpty().Max(),
            RejectedPct = d.LeisRequested == 0 ? 0 : 100.0 * d.LeisRejected / d.LeisRequested,
        };
    }

    static string PassLine(int pass, DayStats d, Day x, RP rp)
    {
        var q = Measure(d, rp); var waits = d.WaitsRoute.Select(w => (double)w).ToList();
        return $"pass {pass}: normal_steps={d.Steps.Count(Normal)} routes_ms p50={F(q.RoutesP50)} p99={F(q.RoutesP99)} max={F(q.RoutesMax)} | p99_sp6c_definition={F(q.RoutesP99Sp6c)}"
            + $" | idx p99={F(q.IdxP99)} | choice p99_all={F(q.ChoiceP99All)} max={F(q.ChoiceMax)} | idx+choice p99={F(q.IdxChoiceP99)} | total p99={F(q.TotalP99)}"
            + $" | leisure_window max routes+choice={F(q.LeisWinMax)} routes={F(q.LeisWinRoutesMax)} | shift_windows max routes={F(q.ShiftWinRoutesMax)} idx={F(q.ShiftWinIdxMax)}"
            + $" | wait_route max={d.MaxWaitRoute} p99={Pct(waits, .99)} wait_cost max={d.MaxWaitCost} queue_max={d.MaxQueue} pending_end={d.PendingEnd}"
            + $" | searches/step p99={q.SearchesP99} max={q.SearchesMax} leisure_searches/step max={q.LeisSearchesMax} | leisure_search_ms p50={F(q.LeisSearchP50)} p99={F(q.LeisSearchP99)} max={F(q.LeisSearchMax)} n={d.LeisSearchMs.Count}"
            + $" | leisure: decisions={d.LeisDecisions} requested={d.LeisRequested} ok={d.LeisOk} rejected={d.LeisRejected} ({F(q.RejectedPct, "0.00")}%) retries={d.LeisRetries} back_rejected={d.LeisBackRejected} no_candidate={d.LeisNoCandidate} cand_mean={F(d.LeisDecisions == 0 ? 0 : (double)d.LeisCandidatesSum / d.LeisDecisions, "0.00")} corridor_cut_fallbacks={d.LeisFallbacks} field_hits={d.LeisFieldHits} cache_hits={d.LeisCacheHits} dups={d.LeisDups} leg_m p50={F(q.LegP50, "0")} max={F(q.LegMax, "0")}"
            + $" | route_req={d.RouteReq} cost_req={d.CostReq} searches={d.Searches} cache_hits={d.CacheHits} dups={d.Dups} field_hits={d.FieldHits} unreachable={d.Unreachable} replans={d.Replans} fallbacks={d.Fallbacks}"
            + $" | fields pending: daily={d.FieldPendDaily} sheet={d.FieldPendSheet} road={d.FieldPendRoad} waits={d.FieldWaits} wait_ms max={F(d.FieldWaitMaxMs, "0.0")}"
            + $" | demands={d.Demands} done={d.DemandsDone} demand_wait_max={d.DemandWaitMax} chooses={d.Chooses} choose_wait_max={d.ChooseWaitMax}"
            + $" | hash={d.Hash:X16}";
    }

    static void Summary(Registro log, List<(DayStats d, Day x)> res, RP rp)
    {
        var ms = res.Select(r => Measure(r.d, rp)).ToList();
        string MR(Func<PassM, double> f) { var v = ms.Select(f).ToList(); return $"{F(Banco.Mediana(v))} [{F(v.Min())}–{F(v.Max())}]"; }
        string MD(Func<DayStats, double> f) { var v = res.Select(r => f(r.d)).ToList(); return $"{F(Banco.Mediana(v), "0.##")} [{F(v.Min(), "0.##")}–{F(v.Max(), "0.##")}]"; }
        log.Line($"SUMMARY median [min–max of passes]: routes_p99_normal={MR(q => q.RoutesP99)} routes_max_normal={MR(q => q.RoutesMax)} routes_p99_sp6c={MR(q => q.RoutesP99Sp6c)} idx_p99_normal={MR(q => q.IdxP99)} choice_p99_all={MR(q => q.ChoiceP99All)} choice_max={MR(q => q.ChoiceMax)} idx_choice_p99_normal={MR(q => q.IdxChoiceP99)} total_p99_normal={MR(q => q.TotalP99)}"
            + $" leisure_window_max={MR(q => q.LeisWinMax)} shift_window_routes_max={MR(q => q.ShiftWinRoutesMax)} shift_window_idx_max={MR(q => q.ShiftWinIdxMax)}"
            + $" wait_route_max={MD(d => d.MaxWaitRoute)} pending_end={MD(d => d.PendingEnd)} searches_step_p99={MR(q => q.SearchesP99)} searches_step_max={MR(q => q.SearchesMax)} leisure_searches_step_max={MR(q => q.LeisSearchesMax)}"
            + $" leisure_search_ms_p50={MR(q => q.LeisSearchP50)} leisure_search_ms_p99={MR(q => q.LeisSearchP99)} leisure_search_ms_max={MR(q => q.LeisSearchMax)}"
            + $" leisure_requested={MD(d => d.LeisRequested)} rejected_pct={MR(q => q.RejectedPct)} back_rejected={MD(d => d.LeisBackRejected)} no_candidate={MD(d => d.LeisNoCandidate)} leg_m_p50={MR(q => q.LegP50)} field_waits={MD(d => d.FieldWaits)}"
            + $" hashes={string.Join(",", res.Select(r => r.d.Hash.ToString("X16")).Distinct())}");
        // frontier classes and the windows of R23, step by step (median over passes)
        string StepCell(int k) => $"{k}:routes={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Routes).ToList()), "0.00")}/idx={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Idx).ToList()), "0.00")}/choice={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Leisure).ToList()), "0.00")}/searches={res[0].d.Steps[k].Searches}/batch={res[0].d.Steps[k].Batch}";
        var classes = new (int bit, string name)[] { (1, "daily"), (4, "band"), (8, "general_flood") };
        foreach (var (bit, name) in classes)
        {
            var steps = Enumerable.Range(0, 1440).Where(k => (res[0].d.Steps[k].Frontier & bit) != 0).ToList();
            log.Line($"FRONTIER {name}: count={steps.Count} {string.Join(" ", steps.Select(StepCell))}");
        }
        log.Line($"WINDOW shift (R23): {string.Join(" ", ShiftWin(rp).Select(StepCell))}");
        log.Line($"WINDOW leisure (R23): {string.Join(" ", LeisWin(rp).Select(StepCell))}");
        log.Line($"CANTEEN steps (not staggered by R1): {string.Join(" ", Canteen.Select(StepCell))}");
        var mid = res.OrderBy(r => Measure(r.d, rp).RoutesP99).ElementAt(res.Count / 2).d;
        var worst = Enumerable.Range(0, 1440).Where(k => Normal(mid.Steps[k])).OrderByDescending(k => mid.Steps[k].Routes).Take(12);
        log.Line("WORST normal steps (median pass): " + string.Join(" ", worst.Select(k => $"{k}:routes={F(mid.Steps[k].Routes, "0.00")}/p1={F(mid.Steps[k].Phase1, "0.00")}/p2={F(mid.Steps[k].Phase2, "0.00")}/conn={F(mid.Steps[k].Conn, "0.00")}/copy={F(mid.Steps[k].Copy, "0.00")}/choice={F(mid.Steps[k].Leisure, "0.00")}/searches={mid.Steps[k].Searches}/leis_searches={mid.Steps[k].LeisSearches}/batch={mid.Steps[k].Batch}")));
    }

    // ------------------------------------------------------------------ check 2: save and load mid-day
    public static void Guardar(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var day = e.C.Day(); int threads = a.Int("hilos", 4);
        // reference day, recording at each step the conditions of the cuts of ADR-0014 criterion 6
        var cond = new (int queue, int costInQueue, int nextCmd, int resp, int pending, int usable)[1440];
        var refd = NewDay(e, day, a, threads, 0);
        refd.R.RunDay(0, 1440, k =>
        {
            var S = refd.R.S; int q = 0, cq = 0; for (int i = S.Head; i < S.Queue.Count; i++) if (!S.Queue[i].Dead) { q++; if (S.Queue[i].Ord != 0 || S.Queue[i].Label != 0) cq++; }
            cond[k] = (q, cq, S.NextCommands.Count, S.Responses.Count, S.FieldUsable.Count(u => !u), S.FieldUsable.Count(u => u));
        });
        refd.R.Finish(); ulong refHash = refd.R.D.Hash; refd.R.Dispose();
        log.Line($"reference: hash={refHash:X16}");
        int roadStep = e.Rp.paso_camino_terminado;
        int peak = Enumerable.Range(1081, 40).OrderByDescending(k => cond[k].queue).First();
        int pend = Enumerable.Range(e.Rp.paso_crecida + 1, 200).First(k => cond[k].pending > 0 && (k - e.Rp.paso_crecida) % e.Rp.road_sheet_cadence_steps != 0);
        int cmd = Enumerable.Range(1, 1438).FirstOrDefault(k => (cond[k].costInQueue > 0 || cond[k].nextCmd > 0) && cond[k].resp > 0);
        var cuts = new (int step, string why)[] { (0, "daily change step with mud"), (peak, "middle of the leisure peak"), (roadStep, "cost-only change (road finished)"), (pend, "a field pending"), (cmd, "cost requests queued and unread responses") };
        foreach (var (cut, why) in cuts)
        {
            var A = NewDay(e, day, a, threads, 0); A.R.RunDay(0, cut + 1);
            var saved = A.R.S.Clone(); var live = A.R.LiveFields(); A.R.Dispose();
            // load: the route grid is rebuilt from its inputs, and so are sectors, cache (empty) and fields
            var before = (ushort[])e.G.Slow.Clone(); e.G.RebuildAll(); bool gridSame = before.AsSpan().SequenceEqual(e.G.Slow);
            var sec = new Sectors(e.G, 16, Mode(a)); sec.Build(threads);
            var B = new Router2(e, day, threads, a.Int("hilos-campo", 2), 0, Mode(a), saved, sec);
            int diffs = B.RestoreFields(live);
            B.RunDay(cut + 1, 1440); B.Finish(); B.Dispose();
            var c = cond[cut];
            log.Line($"cut step {cut} ({why}): queue={c.queue} cost_requests_in_queue={c.costInQueue} commands_for_next_step={c.nextCmd} unread_responses={c.resp} fields pending={c.pending} usable={c.usable} | grid_rebuilt_equal={gridSame} rebuilt_usable_fields_differ={diffs} | hash={B.D.Hash:X16} same_as_reference={B.D.Hash == refHash}");
        }
    }
}
