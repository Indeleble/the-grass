// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6c ¿cabe el campo local de la casa (ADR-0014 D8, R1) en el reparto 3+0,5+0,5, el retraso de 270 pasos, el cambio diario de 25 ms y 256 MB? / Fecha: 2026-12-07 (copiado de SP-6b)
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
        log.Line($"house fields: houses={e.C.Home.Count} mode={rp.house_field_mode} radius_m={rp.house_field_radius_m} shift_stagger={rp.shift_stagger_steps} leisure_stagger={rp.leisure_stagger_steps} radio_casas_m={rp.radio_casas_m}");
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
            x.R.D.HouseFieldBytes = x.R.HouseFieldBytesLive(); x.R.D.HouseFieldsUsableEnd = x.R.HouseFieldsUsable(); x.R.Dispose();
            res.Add((x.R.D, x)); log.Line(PassLine(pass, x.R.D, x, e.Rp));
        }
        Summary(log, res, e.Rp);
        log.Line($"memory: nav_bytes={e.G.Bytes} sectors_bytes={res[^1].x.R.Sec.Bytes} cache_entries_max={res[^1].d.CacheEntriesMax} field_copy_bytes_day={res[^1].d.CopyBytes} gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");
    }

    static bool Normal(StepM m) => m.Frontier == 0;

    static string PassLine(int pass, DayStats d, Day x, RP rp)
    {
        var st = d.Steps; var norm = st.Where(Normal).ToList();
        var r = norm.Select(m => m.Routes).ToList(); var ix = norm.Select(m => m.Idx).ToList(); var sum = norm.Select(m => m.Routes + m.Idx).ToList();
        var all = st.Select(m => m.Routes).ToList(); var p1 = norm.Select(m => m.Phase1).ToList();
        var waits = d.WaitsRoute.Select(w => (double)w).ToList();
        return $"pass {pass}: normal_steps={norm.Count} routes_ms p50={F(Pct(r, .5))} p99={F(Pct(r, .99))} max={F(r.Max())} | all_steps routes p99={F(Pct(all, .99))} max={F(all.Max())}"
            + $" | idx_ms p99={F(Pct(ix, .99))} max={F(ix.Max())} | sum p99={F(Pct(sum, .99))} | phase1 p99={F(Pct(p1, .99))} max={F(p1.Max())}"
            + $" | wait_route max={d.MaxWaitRoute} p99={Pct(waits, .99)} wait_cost max={d.MaxWaitCost} queue_max={d.MaxQueue} pending_end={d.PendingEnd}"
            + $" | route_req={d.RouteReq} cost_req={d.CostReq} (needs {d.CostRequestsNeeds}, logistics {d.CostRequestsLog}) searches={d.Searches} cache_hits={d.CacheHits} dups={d.Dups} field_hits={d.FieldHits} unreachable={d.Unreachable} replans={d.Replans} requeued={d.Requeued} fallbacks={d.Fallbacks} search_because_field_pending={d.SearchBecausePending} cache_clears={d.CacheClears} cache_checked={d.CacheChecked} cache_mismatch={d.CacheMismatch}"
            + $" | fields pending: daily={d.FieldPendDaily} sheet={d.FieldPendSheet} road={d.FieldPendRoad} waits={d.FieldWaits} wait_ms total={F(d.FieldWaitMs, "0.0")} max={F(d.FieldWaitMaxMs, "0.0")} copy_max_ms={F(d.CopyMaxMs)} pending_steps=[{string.Join(",", d.FieldPendingSteps.Take(12))}] pending_flood_steps=[{string.Join(",", d.FieldPendingFloodSteps.Take(12))}] house_pending_steps_mean={F(d.FieldPendingSteps.Skip(12).DefaultIfEmpty().Average(), "0")}"
            + $" | demands={d.Demands} done={d.DemandsDone} rounds_max={d.DemandRoundsMax} demand_wait_max={d.DemandWaitMax} chooses={d.Chooses} choose_wait_max={d.ChooseWaitMax}"
            + $" | sheet_readings={d.SheetReadings} general_floods={d.GeneralFloods} max_dirty_sectors={d.MaxDirtySectors} close: mud_cells={x.CloseMudCells} mud_ms={F(x.CloseMudMs, "0.0")} edge_costs_ms={F(x.CloseEdgeMs, "0.0")}"
            + $" | leisure: legs={d.LeisLegs} by_house_field={d.LeisHouse} queue_away_from_home_or_window={d.LeisAway} queue_field_pending={d.LeisPending} queue_dest_outside={d.LeisOutside} discarded={d.LeisDiscard} queue_mode0={d.LeisQueueNoMode} leisure_ms p99={F(Pct(norm.Select(m => m.Leisure).ToList(), .99))} max={F(st.Max(m => m.Leisure))} routes+leisure p99={F(Pct(norm.Select(m => m.Routes + m.Leisure).ToList(), .99))}"
            + $" | house fields pending: daily={d.HPendDaily} sheet={d.HPendSheet} road={d.HPendRoad} max_per_change={d.HPendMaxPerChange} usable_end={d.HouseFieldsUsableEnd} bytes_live_end={d.HouseFieldBytes}"
            + $" | build latency ms house p50={F(PctD(d.LatHouseMs, .5), "0.0")} p99={F(PctD(d.LatHouseMs, .99), "0.0")} max={F(d.LatHouseMs.DefaultIfEmpty().Max(), "0.0")} n={d.LatHouseMs.Count} shared p99={F(PctD(d.LatSharedMs, .99), "0.0")} max={F(d.LatSharedMs.DefaultIfEmpty().Max(), "0.0")} (steps at 50x = ms / 8.33)"
            + $" | hash={d.Hash:X16}";
    }

    static double PctD(List<double> v, double q) => Pct(v, q);

    static void Summary(Registro log, List<(DayStats d, Day x)> res, RP rp)
    {
        string MR(Func<DayStats, double> f) { var v = res.Select(r => f(r.d)).ToList(); return $"{F(Banco.Mediana(v))} [{F(v.Min())}–{F(v.Max())}]"; }
        List<double> N(DayStats d, Func<StepM, double> f) => d.Steps.Where(Normal).Select(f).ToList();
        log.Line($"SUMMARY median [min–max of passes]: routes_p99_normal={MR(d => Pct(N(d, m => m.Routes), .99))} routes_max_normal={MR(d => N(d, m => m.Routes).Max())} idx_p99_normal={MR(d => Pct(N(d, m => m.Idx), .99))} sum_p99_normal={MR(d => Pct(N(d, m => m.Routes + m.Idx), .99))} phase1_p99_normal={MR(d => Pct(N(d, m => m.Phase1), .99))} routes_p99_all={MR(d => Pct(d.Steps.Select(m => m.Routes).ToList(), .99))} wait_route_max={MR(d => d.MaxWaitRoute)} wait_cost_max={MR(d => d.MaxWaitCost)} demand_wait_max={MR(d => d.DemandWaitMax)} choose_wait_max={MR(d => d.ChooseWaitMax)} field_waits={MR(d => d.FieldWaits)} field_wait_max_ms={MR(d => d.FieldWaitMaxMs)} leisure_p99_normal={MR(d => Pct(N(d, m => m.Leisure), .99))} routes_plus_leisure_p99_normal={MR(d => Pct(N(d, m => m.Routes + m.Leisure), .99))} pending_end={MR(d => d.PendingEnd)} house_build_latency_max_ms={MR(d => d.LatHouseMs.DefaultIfEmpty().Max())} house_build_latency_p99_ms={MR(d => Pct(d.LatHouseMs, .99))} hashes={string.Join(",", res.Select(r => r.d.Hash.ToString("X16")).Distinct())}");
        // frontier steps: per class, cost of each (median over passes)
        var classes = new (int bit, string name)[] { (1, "daily"), (2, "shift"), (4, "band"), (8, "general_flood") };
        foreach (var (bit, name) in classes)
        {
            var steps = Enumerable.Range(0, 1440).Where(k => (res[0].d.Steps[k].Frontier & bit) != 0).ToList();
            var parts = steps.Select(k => $"{k}:routes={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Routes).ToList()), "0.00")}/idx={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Idx).ToList()), "0.00")}/conn={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Conn).ToList()), "0.00")}/edges={F(Banco.Mediana(res.Select(r => r.d.Steps[k].ConnEdge).ToList()), "0.00")}/copy={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Copy).ToList()), "0.00")}/hpend={res[0].d.Steps[k].HousePend}/sheet={F(Banco.Mediana(res.Select(r => r.d.Steps[k].Sheet).ToList()), "0.00")}");
            log.Line($"FRONTIER {name}: count={steps.Count} {string.Join(" ", parts)}");
        }
        // the 10 worst normal steps of the median pass (what dominates)
        var mid = res.OrderBy(r => Pct(N(r.d, m => m.Routes), .99)).ElementAt(res.Count / 2).d;
        var worst = Enumerable.Range(0, 1440).Where(k => Normal(mid.Steps[k])).OrderByDescending(k => mid.Steps[k].Routes).Take(10);
        log.Line("WORST normal steps (median pass): " + string.Join(" ", worst.Select(k => $"{k}:routes={F(mid.Steps[k].Routes, "0.00")}/p1={F(mid.Steps[k].Phase1, "0.00")}/p2={F(mid.Steps[k].Phase2, "0.00")}/conn={F(mid.Steps[k].Conn, "0.00")}/copy={F(mid.Steps[k].Copy, "0.00")}/hpend={mid.Steps[k].HousePend}/leis={F(mid.Steps[k].Leisure, "0.00")}/replan={F(mid.Steps[k].Replan, "0.00")}/batch={mid.Steps[k].Batch}/work={mid.Steps[k].Work}")));
        var inval = Enumerable.Range(0, 1440).Where(k => mid.Steps[k].HousePend > 0).ToList();
        log.Line("INVALIDATION steps (median pass): " + string.Join(" ", inval.Select(k => $"{k}:fr={mid.Steps[k].Frontier}/hpend={mid.Steps[k].HousePend}/spend={mid.Steps[k].SharedPend}/copy={F(mid.Steps[k].Copy, "0.00")}/routes={F(mid.Steps[k].Routes, "0.00")}")));
        var normalSheet = Enumerable.Range(0, 1440).Where(k => Normal(mid.Steps[k]) && mid.Steps[k].Sheet > 0).ToList();
        log.Line($"sheet readings in normal steps: count={normalSheet.Count} routes_ms max={F(normalSheet.Select(k => mid.Steps[k].Routes).DefaultIfEmpty().Max())} conn_ms max={F(normalSheet.Select(k => mid.Steps[k].Conn).DefaultIfEmpty().Max())} copy_ms max={F(normalSheet.Select(k => mid.Steps[k].Copy).DefaultIfEmpty().Max())} sheet_ms max={F(normalSheet.Select(k => mid.Steps[k].Sheet).DefaultIfEmpty().Max())}");
    }

    // ------------------------------------------------------------------ SP-6c checks 1a and 2: cost and memory of the house fields
    public static void Campos(Args a, P p, Registro log)
    {
        var e = Make(a, p, log); var g = e.G; var rp = e.Rp; int passes = a.Int("pasadas", 3); int hr = rp.house_field_radius_m / 2;
        var sec = new Sectors(g, 16, Mode(a)); sec.Build(4);
        var homes = e.C.Home; var threadsList = a.Str("hilos-lista", "1,2,4,16").Split(',').Select(int.Parse).ToArray();
        // shared fields of D11 (12, radius flow_field_radius_m): bytes from their window sizes
        long sharedBytes = 0, sharedCopy = 0; int R = rp.flow_field_radius_m / 2;
        foreach (int d in e.C.Comedor.Concat(e.C.Almacen)) { var w = new WindowCopy(g, d, R); sharedBytes += 2 * (long)w.FW * w.FH * 5; sharedCopy += 2 * w.Bytes; }
        // warm-up
        foreach (int h in homes.Take(20)) Field.BuildFromCopy(new WindowCopy(g, h, hr), h, false, new Heap());
        var copyMs = new List<double>(); var buildMs = new List<double>(); long houseBytes = 0, houseCopy = 0; var reached = new List<double>();
        var wall = threadsList.ToDictionary(t => t, _ => new List<double>()); var cpu = new List<double>();
        for (int pass = 0; pass < passes; pass++)
        {
            GC.Collect(); double cpuSum = 0; houseBytes = 0; houseCopy = 0;
            var heap = new Heap();
            foreach (int h in homes)
            {
                var t0 = Stopwatch.GetTimestamp(); var w = new WindowCopy(g, h, hr); double c = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
                var t1 = Stopwatch.GetTimestamp(); var f = Field.BuildFromCopy(w, h, false, heap)!; double b = Stopwatch.GetElapsedTime(t1).TotalMilliseconds;
                copyMs.Add(c); buildMs.Add(b); cpuSum += c + b; houseBytes += f.Bytes; houseCopy += w.Bytes;
                if (pass == 0) reached.Add(100.0 * f.Settled / f.Gc.Length);
            }
            cpu.Add(cpuSum);
            foreach (int t in threadsList)
            {
                // rebuild all: copies taken in the step (sequential), builds on t background threads, as after the daily change
                GC.Collect(); var ws = homes.Select(h => new WindowCopy(g, h, hr)).ToList();
                using var fb = new FieldBuilder(t); var t0 = Stopwatch.GetTimestamp();
                var tasks = homes.Select((h, i) => fb.Submit(ws[i], h, false, () => false)).ToArray(); Task.WaitAll(tasks);
                wall[t].Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            }
        }
        // copies of all windows in one step (the daily change step): shared 12 + houses, sequential
        var dailyCopy = new List<double>();
        for (int pass = 0; pass < passes; pass++)
        {
            GC.Collect(); var t0 = Stopwatch.GetTimestamp(); var keep = new List<WindowCopy>();
            foreach (int d in e.C.Comedor.Concat(e.C.Almacen)) { keep.Add(new WindowCopy(g, d, R)); keep.Add(new WindowCopy(g, d, R)); }
            foreach (int h in homes) keep.Add(new WindowCopy(g, h, hr));
            dailyCopy.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
        }
        string MR(List<double> v) => $"{F(Banco.Mediana(v))} [{F(v.Min())}–{F(v.Max())}]";
        log.Line($"house field: window={2 * hr + 1}x{2 * hr + 1} cells bytes_per_field={houseBytes / homes.Count} copy_bytes_per_field={houseCopy / homes.Count} reached_cells% p50={F(Pct(reached, .5), "0.0")} min={F(reached.Min(), "0.0")}");
        log.Line($"per field (all passes): copy_ms p50={F(Pct(copyMs, .5))} p99={F(Pct(copyMs, .99))} max={F(copyMs.Max())} | build_ms p50={F(Pct(buildMs, .5))} p99={F(Pct(buildMs, .99))} max={F(buildMs.Max())}");
        log.Line($"rebuild all {homes.Count} houses: cpu_total_ms median [min–max]={MR(cpu)} | " + string.Join(" | ", threadsList.Select(t => $"wall_ms threads={t}: {MR(wall[t])} = {F(Banco.Mediana(wall[t]) / 8.333, "0")} steps at 50x")));
        log.Line($"daily change copies (12 shared + {homes.Count} houses, sequential, fresh buffers): ms median [min–max]={MR(dailyCopy)}");
        long nav = g.Bytes, secB = sec.Bytes, cacheB = 6624L * 300;   // cache: SP-6b max entries × ~300 B (key, vertices, dictionary entry)
        long total = nav + secB + sharedBytes + houseBytes + cacheB;
        log.Line($"memory MB: route_grid={nav / 1e6:0.0} sectors={secB / 1e6:0.0} shared_fields(12)={sharedBytes / 1e6:0.0} house_fields({homes.Count})={houseBytes / 1e6:0.0} cache~={cacheB / 1e6:0.0} TOTAL={total / 1e6:0.0} | with the pair (mode 2)={(total + houseBytes) / 1e6:0.0} | copies in flight after the daily change: shared={sharedCopy / 1e6:0.0} houses={houseCopy / 1e6:0.0} TOTAL+copies={(total + sharedCopy + houseCopy) / 1e6:0.0}");
        log.Line($"memory: gc_heap_bytes={GC.GetTotalMemory(false)} peak_working_set={Process.GetCurrentProcess().PeakWorkingSet64}");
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
