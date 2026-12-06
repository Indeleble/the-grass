// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Measurements of the closed list. Each writes one file in resultados/.
using System.Diagnostics;
using Gen;

namespace Base;

public static class Experiments
{
    static World Make(P p, string seed, Args a)
    {
        var w = new World(p, seed) { Threads = a.Int("threads", Environment.ProcessorCount), ChunkOrder = a.Str("orden", "filas"), OrderSalt = (ulong)a.Int("salt", 1) };
        return w;
    }

    static string Phases(World w) => string.Join(" ", w.PhaseMs.Select(kv => $"{kv.Key}={Registro.F(kv.Value / 1000, "0.000")}s")) + $" total={Registro.F(w.PhaseMs.Values.Sum() / 1000, "0.000")}s";

    public static void Summary(World w, Registro log)
    {
        var ax = w.Ax;
        log.Line($"axis: length={Registro.F(ax.Length, "0.0")} straight={Registro.F(ax.StraightDistance, "0.0")} sinuosity={Registro.F(ax.Sinuosity, "0.000")} min_radius={Registro.F(ax.MinRadius, "0")} apex_radius={Registro.F(ax.ApexRadius, "0")} shrinks={ax.MeanderShrinks} orient={ax.Orientation} outer={ax.OuterSign}");
        if (w.Ch != null) log.Line($"channel: length={Registro.F(w.Ch.Length, "0.0")} sinuosity={Registro.F(w.Ch.Sinuosity, "0.000")} periods={w.Ch.Periods} straight_periods={w.Ch.StraightPeriods} vmax={Registro.F(w.ChVMax, "0.0")} ratio_min={Registro.F(w.ChRatioMin, "0.000")} valley_slope={Registro.F(ax.PImposed, "0.000000")} drop_m={Registro.F(ax.PImposed * ax.Length, "0.00")}");
        log.Line($"start: cell={w.StartCell} s={Registro.F(w.StartS, "0.0")} ramblas={w.Ramblas.Count} meanders={w.Meanders.Count} outcrops={w.Outcrops.Count}/{w.OutcropTarget} area_km2={Registro.F(w.OutcropAreaKm2, "0.00")}");
        log.Line($"remate: drain_rounds=[{string.Join(",", w.DrainRoundsLog)}] drain_passes={w.DrainPasses} pits_left={w.PitsAfterDrain} drain_raised={w.DrainRaised} piece_violations={w.PieceRaiseViolations} registro_cells={w.RegCells.Length} registro_bytes={w.RegCells.Length * 9} eps4={w.Eps4} eps8={w.Eps8}");
        log.Line($"veg: arranque={w.ArranqueCount} madera={Registro.F(w.MaderaM3, "0.0")} lena={Registro.F(w.LenaM3, "0.0")}/{Registro.F(w.LenaObjetivoM3, "0.0")} zone_ha={Registro.F(w.ZoneHa, "0.0")} nopal={w.NopalCount} nopal_radius_m={Registro.F(w.NopalRadiusM, "0.0")} nopal_in_rellano_pct={Registro.F(w.NopalInRellanoPct, "0.0")} ribera={w.RiberaCount}/{w.RiberaTarget} dispersa={w.DispersaCount}");
        var byForm = new long[13]; var raise = new long[13]; long maxRaise = 0;
        for (int n = 0; n < w.RegCells.Length; n++) { int k = w.RegCells[n]; byForm[w.Form[k]]++; raise[w.Form[k]] += w.RegDelta[n]; maxRaise = Math.Max(maxRaise, w.RegDelta[n]); }
        log.Line("registro_by_form: " + string.Join(" ", Enumerable.Range(1, 12).Where(f => byForm[f] > 0).Select(f => $"{(F)f}={byForm[f]}(mean_raise_m={Registro.F(raise[f] / (double)byForm[f] / 1e4, "0.000")})")) + $" max_raise_m={Registro.F(maxRaise / 1e4, "0.00")}");
        var piecesV = new long[13]; for (int k = 0; k < w.N; k++) if ((w.Flags[k] & (byte)Fl.Pieza) != 0 && (w.Flags[k] & (byte)Fl.Corregida) != 0) piecesV[w.Form[k]]++;
        log.Line("piece_viol_by_form: " + string.Join(" ", Enumerable.Range(1, 12).Where(f => w.PieceViolByForm[f] > 0).Select(f => $"{(F)f}={w.PieceViolByForm[f]}")) + " cells: " + string.Join(",", w.PieceViolCells.Select(k => $"({k % w.W},{k / w.W} f={(F)w.Form[k]} fl={w.Flags[k]} sdm={w.SDm[k]})")));
        log.Line($"settle: depth_m={Registro.F(w.SettleDepthM, "0.000")} view_bytes={w.ViewBytes} max_cancel_gap_ms={Registro.F(w.Ctx.MaxGapMs, "0.0")}");
    }

    public static void Gen(Args a, P p, Registro log)
    {
        var w = Make(p, a.Str("seed", "valle-1"), a);
        w.Run();
        log.Line($"phases: {Phases(w)}");
        Summary(w, log);
        log.Line($"hash: {w.StateHash(out _)}");
        if (a.Flag("check")) { var r = Checks.Run(w); foreach (var l in r.Lines()) log.Line(l); }
        if (a.Flag("dbg")) Dbg.Scarp(w, log);
    }

    // M1, M2, M8, M9: seconds per phase (median and max of N after one warm-up), cancellation gap, peak memory.
    public static void Tiempo(Args a, P p, Registro log)
    {
        int reps = a.Int("reps", 5); string seed = a.Str("seed", "valle-1");
        var all = new List<Dictionary<string, double>>(); double gap = 0;
        for (int r = -1; r < reps; r++)
        {
            var w = Make(p, seed, a); w.Run();
            if (r < 0) { log.Line($"warmup: {Phases(w)}"); continue; }
            all.Add(new Dictionary<string, double>(w.PhaseMs)); gap = Math.Max(gap, w.Ctx.MaxGapMs);
            log.Line($"rep {r}: {Phases(w)} max_cancel_gap_ms={Registro.F(w.Ctx.MaxGapMs, "0.0")}");
            if (r == reps - 1) { Summary(w, log); log.Line($"hash: {w.StateHash(out _)}"); }
            w = null!; GC.Collect();
        }
        foreach (var ph in all[0].Keys)
        {
            var v = all.Select(d => d[ph]).ToList();
            log.Line($"phase {ph}: median_s={Registro.F(Banco.Mediana(v) / 1000, "0.000")} max_s={Registro.F(v.Max() / 1000, "0.000")}");
        }
        var tot = all.Select(d => d.Values.Sum()).ToList();
        log.Line($"total_cpu: median_s={Registro.F(Banco.Mediana(tot) / 1000, "0.000")} max_s={Registro.F(tot.Max() / 1000, "0.000")} max_cancel_gap_ms={Registro.F(gap, "0.0")} peak_working_set_mb={Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)}");
    }

    // M3 (and CA-15): same hash with other chunk orders and thread counts.
    public static void Det(Args a, P p, Registro log)
    {
        string seed = a.Str("seed", "valle-1");
        var configs = new (string orden, int threads, int salt)[] { ("filas", 24, 1), ("filas", 24, 1), ("inverso", 24, 1), ("barajado", 24, 1), ("barajado", 8, 2), ("filas", 1, 1), ("barajado", 1, 3) };
        string? first = null; bool all = true;
        foreach (var (orden, th, salt) in configs)
        {
            var w = new World(p, seed) { ChunkOrder = orden, Threads = th, OrderSalt = (ulong)salt }; w.Run();
            string h = w.StateHash(out var parts); first ??= h; all &= h == first;
            log.Line($"orden={orden} threads={th} salt={salt} hash={h} {string.Join(" ", parts.OrderBy(k => k.Key, StringComparer.Ordinal).Select(kv => kv.Key + "=" + kv.Value))}");
        }
        log.Line($"all_equal={all}");
        string HashOf(string s) { var w = new World(p, s); w.Run(settle: false, view: false); return w.StateHash(out _); }
        string h1 = HashOf("valle-1"), h2 = HashOf("  valle-1 "), h3 = HashOf("Valle-1"), h4 = HashOf("valle 1");
        log.Line($"CA-15a same={h1 == h2} CA-15b distinct={h1 != h3 && h1 != h4}");
    }

    // M4: regenerate chunks alone (R2) and compare.
    public static void Trozo(Args a, P p, Registro log)
    {
        var w = Make(p, a.Str("seed", "valle-1"), a); w.Run(settle: false, view: false);
        int n = a.Int("n", 64); ulong pur = KeyedRandom.Purpose("spike.trozo");
        var chunks = Enumerable.Range(0, w.NC).OrderBy(c => w.Rnd.Bits(pur, (ulong)c)).Take(n).ToList();
        // include chunks that hold the start, the charca and an outcrop
        chunks.Add((w.StartCell / w.W / World.Chunk) * w.CW + w.StartCell % w.W / World.Chunk);
        chunks.Add((w.CharcaNearestCell / w.W / World.Chunk) * w.CW + w.CharcaNearestCell % w.W / World.Chunk);
        int oc = w.Outcrops[0].Cells[w.Outcrops[0].Cells.Count / 2]; chunks.Add((oc / w.W / World.Chunk) * w.CW + oc % w.W / World.Chunk);
        var ms = new List<double>(); int bad = 0, diffs = 0;
        foreach (int c in chunks)
        {
            var t0 = Stopwatch.GetTimestamp(); var cd = w.RegenerateChunk(c); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            int d = w.CompareChunk(c, cd); diffs += d; if (d > 0) { bad++; log.Line($"chunk {c} far={w.Far[c]} diffs={d}"); }
        }
        log.Line($"chunks={chunks.Count} identical={chunks.Count - bad} field_diffs={diffs} regen_ms_median={Registro.F(Banco.Mediana(ms), "0.00")} max={Registro.F(ms.Max(), "0.00")} registro_cells={w.RegCells.Length} registro_bytes_9B={w.RegCells.Length * 9}");
    }

    // M5, M7: guarantees over the fixed seed list (CA-02 over the hashes).
    public static void Garantias(Args a, P p, Registro log)
    {
        int count = a.Int("count", 100), from = a.Int("from", 0);
        var pass = new SortedDictionary<string, int>(StringComparer.Ordinal); var hashes = new HashSet<string>(); int n = 0;
        var metrics = new Dictionary<string, List<double>>(); var tot = new List<double>();
        for (int s = from; s < from + count; s++)
        {
            string seed = $"s-{s:000}";
            var w = Make(p, seed, a); w.Run(settle: true, view: false);
            var r = Checks.Run(w); n++; hashes.Add(w.StateHash(out _)); tot.Add(w.PhaseMs.Values.Sum());
            DrainMetrics(w, r);
            foreach (var kv in r.R) { pass.TryAdd(kv.Key, 0); if (kv.Value.ok) pass[kv.Key]++; }
            foreach (var kv in r.Metrics) { if (!metrics.ContainsKey(kv.Key)) metrics[kv.Key] = new(); metrics[kv.Key].Add(kv.Value); }
            var fails = r.R.Where(kv => !kv.Value.ok).Select(kv => kv.Key + "[" + kv.Value.detail + "]");
            log.Line($"{seed}: radius_min={Registro.F(w.Ax.MinRadius, "0")} sinu_valley={Registro.F(w.Ax.Sinuosity, "0.000")} sinu_channel={Registro.F((w.Ch ?? w.Ax).Sinuosity, "0.000")} drop_m={Registro.F(w.Ax.PImposed * w.Ax.Length, "0.00")} registro={w.RegCells.Length} t={Registro.F(w.PhaseMs.Values.Sum() / 1000, "0.00")}s FAILS: {string.Join(" | ", fails)}");
        }
        log.Line("=== summary ===");
        foreach (var kv in pass) log.Line($"{kv.Key}: {kv.Value}/{n}");
        foreach (var kv in metrics) log.Line($"metric {kv.Key}: min={Registro.F(kv.Value.Min(), "0.###")} median={Registro.F(Banco.Mediana(kv.Value), "0.###")} max={Registro.F(kv.Value.Max(), "0.###")} seeds_nonzero={kv.Value.Count(v => v > 0)}");
        log.Line($"CA-02 distinct_hashes={hashes.Count}/{n}");
        log.Line($"time_s: median={Registro.F(Banco.Mediana(tot) / 1000, "0.00")} max={Registro.F(tot.Max() / 1000, "0.00")}");
    }

    /// <summary>SP-1b B7: what the remate touches (registro), split by form, raise and lowering.</summary>
    static void DrainMetrics(World w, CheckResult r)
    {
        long up = 0, down = 0, mes = 0, mesCells = 0, deep = 0, roca = 0; double sumUp = 0, sumDown = 0; int maxUp = 0, maxDown = 0;
        for (int k = 0; k < w.N; k++) { if (w.Form[k] == (byte)F.Meseta) mesCells++; if ((w.Flags[k] & (byte)Fl.Roca) != 0) roca++; }
        for (int n = 0; n < w.RegCells.Length; n++)
        {
            int d = w.RegDelta[n], k = w.RegCells[n];
            if (d > 0) { up++; sumUp += d; maxUp = Math.Max(maxUp, d); } else if (d < 0) { down++; sumDown -= d; maxDown = Math.Max(maxDown, -d); if (-d > 10000) deep++; }
            if (d != 0 && w.Form[k] == (byte)F.Meseta) mes++;
        }
        r.Metrics["drn_touched_pct"] = 100.0 * w.RegCells.Length / w.N;
        r.Metrics["drn_raised_pct"] = 100.0 * up / w.N; r.Metrics["drn_lowered_pct"] = 100.0 * down / w.N;
        r.Metrics["drn_meseta_touched_pct_of_meseta"] = 100.0 * mes / Math.Max(1, mesCells);
        r.Metrics["drn_mean_raise_m"] = up == 0 ? 0 : sumUp / up / 1e4; r.Metrics["drn_max_raise_m"] = maxUp / 1e4;
        r.Metrics["drn_mean_lower_m"] = down == 0 ? 0 : sumDown / down / 1e4; r.Metrics["drn_max_lower_m"] = maxDown / 1e4;
        r.Metrics["drn_lowered_over_1m_cells"] = deep; r.Metrics["roca_marked_cells"] = roca;
        r.Metrics["registro_mb_9B"] = w.RegCells.Length * 9 / 1e6; r.Metrics["remate_s"] = w.PhaseMs["remate"] / 1000;
    }

    // B6: nopalera placement modes on the same worlds (only the mode in params enters the hash).
    public static void Nopalera(Args a, P p, Registro log)
    {
        int count = a.Int("count", 100); var agg = new Dictionary<int, List<NopalStats>>();
        for (int s = 0; s < count; s++)
        {
            string seed = $"s-{s:000}"; var w = Make(p, seed, a); w.Run(settle: false, view: false);
            var parts = new List<string>();
            for (int m = 0; m <= 5; m++)
            {
                var st = w.NopalMeasure(w.NopalSim(m)); if (!agg.ContainsKey(m)) agg[m] = new(); agg[m].Add(st);
                parts.Add($"N{m}[n={st.Count} rel={Registro.F(st.InRellanoPct, "0.0")}% relfund={Registro.F(st.InFundidoPct, "0.0")}% med={Registro.F(st.MedianDistM, "0")} r90={Registro.F(st.R90M, "0")} maxha={st.MaxPerHa}]");
            }
            log.Line($"{seed}: " + string.Join(" ", parts));
        }
        log.Line("=== summary (median / worst over seeds) ===");
        foreach (var (m, l) in agg)
        {
            List<double> V(Func<NopalStats, double> f) => l.Select(f).ToList();
            log.Line($"N{m}: placed_min={l.Min(x => x.Count)} seeds_with_974={l.Count(x => x.Count >= p.nopalera_plantas_min)}/{l.Count} in_rellano_pct med={Registro.F(Banco.Mediana(V(x => x.InRellanoPct)), "0.0")} max={Registro.F(l.Max(x => x.InRellanoPct), "0.0")} in_rellano_fundido_pct med={Registro.F(Banco.Mediana(V(x => x.InFundidoPct)), "0.0")} median_dist_m med={Registro.F(Banco.Mediana(V(x => x.MedianDistM)), "0")} mean_dist_m med={Registro.F(Banco.Mediana(V(x => x.MeanDistM)), "0")} r90_m med={Registro.F(Banco.Mediana(V(x => x.R90M)), "0")} max={Registro.F(l.Max(x => x.R90M), "0")} max_per_ha med={Registro.F(Banco.Mediana(V(x => x.MaxPerHa)), "0")} max={Registro.F(l.Max(x => x.MaxPerHa), "0")}");
        }
    }

    // M6: CA-05g — the relief noise never reaches terraces or scarps.
    public static void Ca05g(Args a, P p, Registro log)
    {
        foreach (var seed in new[] { "valle-1", "valle-2", "valle-3" })
        {
            World Gen(ulong variant)
            {
                var q = Json.Load<P>(Json.Path_(a, "params", "params.json")); q.ruido_variante = variant; q.ruido_amplificador = a.Dbl("amp", 8);
                var w = new World(q, seed); w.Run(settle: false, view: false); return w;
            }
            var A = Gen(11); var B = Gen(22);
            int set = 0, preDiff = 0, postDiff = 0, postUnreg = 0;
            for (int k = 0; k < A.N; k++)
            {
                bool ta = A.Form[k] == (byte)F.Terraza || A.Form[k] == (byte)F.Escarpe, tb = B.Form[k] == (byte)F.Terraza || B.Form[k] == (byte)F.Escarpe;
                if (!ta || !tb) continue; set++;
                if (A.Base[k] != B.Base[k]) preDiff++;
                if (A.H[k] != B.H[k]) { postDiff++; if ((A.Flags[k] & (byte)Fl.Corregida) == 0 && (B.Flags[k] & (byte)Fl.Corregida) == 0) postUnreg++; }
            }
            log.Line($"{seed}: terrace_scarp_cells={set} pre_remate_diff={preDiff} post_diff={postDiff} post_diff_not_in_registro={postUnreg} pits_A={Checks.CountDepressions(A)} pits_B={Checks.CountDepressions(B)}");
        }
    }
}
