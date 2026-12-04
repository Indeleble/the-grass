// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) coste, determinismo y equivalencia de la GPU / Fecha: 2026-12-03
// S-7f: bench=canales mode=estab (K7: DA, DQ, S2-GR on TFx with the remedies of rem=…) and mode=estabcoste (K8: 4 km, TFx with and without remedies)
// S-7b: bench=canales mode=coste (4 km, groups per load), mode=coste8 (8 km), mode=equivb (K6/K7, quantized geometry, all layouts)
// bench=canales mode=coste  : M16/M17 — ms per substep at 4 km, every tile dispatched, modes none/dense/sparse with N acequias
// bench=canales mode=equiv  : M19/M20 — the twin's cases on the GPU with the twin's substep counts: hash run 1 = run 2 = split, GPU vs twin
// bench=canales mode=fuentes: M20 (integers) — apply_sources B/BT: GPU = twin bit for bit; cost with 1k / 10k entries
using Canales;
using Godot;

namespace SpikeGodot;

public static class Bench
{
    public static void Run(string mode, Cfg c, Action<string> log)
    {
        var rd = RenderingServer.CreateLocalRenderingDevice();
        log($"# device='{rd.GetDeviceName()}' (local RenderingDevice, no render)");
        try
        {
            if (mode == "coste") Coste(rd, c, log, false);
            else if (mode == "coste8") Coste(rd, c, log, true);
            else if (mode == "equivb") EquivB(rd, c, log);
            else if (mode == "equiv") Equiv(rd, c, log, ["D-1x1-w1", "SCs-1x1-w1", "S-1x1-w1", "C3KF", "C2", "compuerta"]);
            else if (mode == "equivc") Equiv(rd, c, log, Libre.DetCases); // S-7c: A6-2
            else if (mode == "fuentes") FuentesGpu(rd, c, log);
            // S-7e: G10 (S2 only: S1 holds its pond level with a twin-only boundary) and G11
            else if (mode == "gate") { Equiv(rd, c, log, ["S2-F2", "S2-GK", "S2-GR"]); Equiv(rd, c, log, ["S2-GK", "S2-GR"], 4, true); }
            else if (mode == "gatecoste") GateCoste(rd, c, log);
            else if (mode == "estab") Equiv(rd, c, log, ["DA", "DQ", "S2-GR"], 4, false, true); // S-7f K7
            else if (mode == "estabcoste") EstabCoste(rd, c, log); // S-7f K8
            else if (mode == "remcoste8") RemCoste8(rd, c, log); // S-7g: 8 km, TFx without / with theta / with theta + th_h
            else log("modes: coste equiv fuentes");
        }
        finally { rd.Free(); }
    }

    // ------------------------------------------------------------------ K1, K3, K4, K5 (S-7b)
    public static readonly (string name, int mode, bool flag)[] Variants =
        [("none", 0, false), ("dense", 1, false), ("S7", 2, false), ("S7F", 2, true), ("P", 3, false), ("PF", 3, true), ("TF", 4, true)];

    /// <summary>Cost map of S-7 (same seeds); side in cells; cluster > 0 puts every acequia inside a centred square of that side.</summary>
    public static (Geo g, int[] v0) CostMap(Cfg c, int side, int acequias, bool diagonal, int cluster = 0, int gates = 0)
    {
        var k = c.coste; int n = side; var rng = new Rng(k.semilla);
        var z = new float[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) z[y * n + x] = -0.001f * 2f * (x + y) + (float)(rng.Unit() * 0.1 - 0.05);
        var g = new Geo(n, n, 2f, z);
        var ar = new Rng(k.semilla + 1);
        int span = cluster > 0 ? cluster : n, off = cluster > 0 ? (n - cluster) / 2 : 0;
        for (int a = 0; a < acequias; a++)
        {
            int kind = ar.Int(3), x0 = off + ar.Int(span - k.celdas_por_acequia - 2), y0 = off + ar.Int(span - k.celdas_por_acequia - 2), len = k.celdas_por_acequia;
            List<(int x, int y)> chain = kind switch
            {
                0 => Enumerable.Range(0, len).Select(t => (x0 + t, y0)).ToList(),
                1 => Enumerable.Range(0, len).Select(t => (x0, y0 + t)).ToList(),
                _ => Trazado.Chain(x0, y0, x0 + len / 2, y0 + len / 2, diagonal, n)
            };
            for (int t = 0; t + 1 < chain.Count; t++)
            {
                var (o, d) = Trazado.LinkOf(chain[t], chain[t + 1], n); int j = g.Nb(o, d);
                g.SetChannel(o, d, 0.5f, MathF.Min(z[o], z[j]) - 0.3f);
                if (t == 0 && a < gates) // S-7e: a GR gate at mid opening on the first face of the acequia
                {
                    g.SetChannel(o, d, 0.5f, MathF.Min(z[o], z[j]) - 0.3f, 0f, 0.5f * c.gate.profundidad_acequia_m, c.gate.perdida_compuerta);
                    g.Free[d][o] = true; g.Gate[d][o] = true; g.GateFace[d][o] = true;
                }
            }
        }
        g.Derive();
        var v0 = new int[g.N]; int sheet = (int)Math.Round(k.lamina_m * 4f / c.agua.UnitM3);
        for (int i = 0; i < g.N; i++) v0[i] = sheet + (g.Wc[i] > 0 ? (int)(g.Wc[i] * g.Lc[i] * (g.Z[i] - g.Zc[i]) / (float)c.agua.UnitM3) : 0);
        return (g, v0);
    }

    /// <summary>K1/K3: one group per load; "none" is measured inside every group; passes interleaved across the group.</summary>
    private static void Coste(RenderingDevice rd, Cfg c, Action<string> log, bool eight)
    {
        var k = c.coste;
        var loads = eight
            ? new List<(string, int, int, int)> { ("8km-N0", 4000, 0, 0), ("8km-N800", 4000, 800, 0), ("8km-N8000", 4000, 8000, 0) }
            : new List<(string, int, int, int)> { ("4km-N0", 2000, 0, 0), ("4km-N200", 2000, 200, 0), ("4km-N200-agrupada", 2000, 200, 500), ("4km-N2000", 2000, 2000, 0) };
        string[] pick = eight ? ["none", "S7", "PF", "TF"] : Variants.Select(v => v.name).ToArray();
        log($"COSTE sheet {k.lamina_m} m everywhere, dt {k.dt_s} s, warm {k.calentamiento}, {k.pasadas} passes x {k.subpasos} substeps interleaved, acequias of {k.celdas_por_acequia} cells (straight E, straight S, 45° chain; seeds of S-7), every tile dispatched");
        foreach (var (load, side, na, cluster) in loads)
        {
            var (g, v0) = CostMap(c, side, na, false, cluster);
            var group = new List<(string name, GpuCanal s)>();
            try
            {
                foreach (var (name, mode, flag) in Variants.Where(v => pick.Contains(v.name))) group.Add((name, new GpuCanal(rd, g, c.agua, mode, v0, flag)));
                foreach (var (_, s) in group) s.Time(k.dt_s, k.calentamiento);
                var res = group.ToDictionary(v => v.name, _ => new List<double>());
                for (int pass = 0; pass < k.pasadas; pass++) foreach (var (name, s) in group) res[name].Add(s.Time(k.dt_s, k.subpasos));
                double baseMed = Med(res["none"]); int tiles = ((side + 15) / 16) * ((side + 15) / 16);
                foreach (var (name, s) in group)
                {
                    double med = Med(res[name]), max = res[name].Max();
                    log($"COSTE {load} {name}: ms_per_substep median={Log.F(med, "0.000")} max={Log.F(max, "0.000")} passes={string.Join('/', res[name].Select(x => Log.F(x, "0.000")))} vs_none={Log.F(100 * (med - baseMed) / baseMed, "0.0")}% channel_cells={s.Channels} marked_tiles={s.MarkedTiles}/{tiles} ({Log.F(100.0 * s.MarkedTiles / tiles, "0.0")}%) channel_bytes_MB={Log.F(s.ChannelBytes / 1048576.0, "0.0")} imbalance={s.Imbalance()}");
                }
            }
            finally { foreach (var (_, s) in group) s.Dispose(); }
        }
    }

    /// <summary>S-7e G11: TF without gates vs TF with one GR gate (mid opening) per acequia, interleaved passes, 4 km.</summary>
    private static void GateCoste(RenderingDevice rd, Cfg c, Action<string> log)
    {
        var k = c.coste;
        log($"GATECOSTE sheet {k.lamina_m} m everywhere, dt {k.dt_s} s, warm {k.calentamiento}, {k.pasadas} passes x {k.subpasos} substeps interleaved; TF with 0 gates vs one GR gate (roof {0.5f * c.gate.profundidad_acequia_m} m, K {c.gate.perdida_compuerta}) per acequia");
        foreach (int na in new[] { 200, 2000 })
        {
            var (g0, v0) = CostMap(c, 2000, na, false); var (g1, v1) = CostMap(c, 2000, na, false, 0, na);
            var group = new List<(string name, GpuCanal s)>();
            try
            {
                group.Add(("none", new GpuCanal(rd, g0, c.agua, 0, v0))); group.Add(("TF", new GpuCanal(rd, g0, c.agua, 4, v0, true))); group.Add(("TF+gates", new GpuCanal(rd, g1, c.agua, 4, v1, true)));
                foreach (var (_, s) in group) s.Time(k.dt_s, k.calentamiento);
                var res = group.ToDictionary(v => v.name, _ => new List<double>());
                for (int pass = 0; pass < k.pasadas; pass++) foreach (var (name, s) in group) res[name].Add(s.Time(k.dt_s, k.subpasos));
                double tf = Med(res["TF"]), none = Med(res["none"]);
                foreach (var (name, s) in group)
                    log($"GATECOSTE N{na} {name}: ms_per_substep median={Log.F(Med(res[name]), "0.000")} max={Log.F(res[name].Max(), "0.000")} passes={string.Join('/', res[name].Select(x => Log.F(x, "0.000")))} vs_none={Log.F(100 * (Med(res[name]) - none) / none, "0.0")}% vs_TF={Log.F(100 * (Med(res[name]) - tf) / tf, "0.00")}% extended_cells={s.ExtendedCells} imbalance={s.Imbalance()}");
            }
            finally { foreach (var (_, s) in group) s.Dispose(); }
        }
    }

    /// <summary>S-7f K8: TFx (TF + XL of S-7d) without remedies vs TFx with theta, with CL and with both; the four loads of S-7d; interleaved passes.</summary>
    private static void EstabCoste(RenderingDevice rd, Cfg c, Action<string> log)
    {
        var k = c.coste; float th = CanalWater.Rem.Theta < 1f ? CanalWater.Rem.Theta : 0.9f, cl = CanalWater.Rem.CourantBeta > 0f ? CanalWater.Rem.CourantBeta : 1f;
        var variants = new (string name, int mode, bool xl, Remedies rem)[]
        {
            ("none", 0, false, new Remedies()), ("TFx", 4, true, new Remedies()), ("TFx+theta", 4, true, new Remedies { Theta = th, ThetaMinH = CanalWater.Rem.ThetaMinH }),
            ("TFx+CL", 4, true, new Remedies { CourantBeta = cl }), ("TFx+theta+CL", 4, true, new Remedies { Theta = th, ThetaMinH = CanalWater.Rem.ThetaMinH, CourantBeta = cl })
        };
        log($"ESTABCOSTE sheet {k.lamina_m} m everywhere, dt {k.dt_s} s, warm {k.calentamiento}, {k.pasadas} passes x {k.subpasos} substeps interleaved; theta={th} th_h={CanalWater.Rem.ThetaMinH} CL beta={cl}");
        foreach (var (load, side, na, cluster) in new[] { ("4km-N0", 2000, 0, 0), ("4km-N200", 2000, 200, 0), ("4km-N200-agrupada", 2000, 200, 500), ("4km-N2000", 2000, 2000, 0) })
        {
            var (g, v0) = CostMap(c, side, na, false, cluster);
            var group = new List<(string name, GpuCanal s)>();
            try
            {
                foreach (var v in variants) group.Add((v.name, new GpuCanal(rd, g, c.agua, v.mode, v0, v.mode == 4, 4096, v.xl, v.rem)));
                foreach (var (_, s) in group) s.Time(k.dt_s, k.calentamiento);
                var res = group.ToDictionary(v => v.name, _ => new List<double>());
                for (int pass = 0; pass < k.pasadas; pass++) foreach (var (name, s) in group) res[name].Add(s.Time(k.dt_s, k.subpasos));
                double tfx = Med(res["TFx"]), none = Med(res["none"]);
                foreach (var (name, s) in group)
                    log($"ESTABCOSTE {load} {name}: ms_per_substep median={Log.F(Med(res[name]), "0.000")} max={Log.F(res[name].Max(), "0.000")} passes={string.Join('/', res[name].Select(x => Log.F(x, "0.000")))} vs_none={Log.F(100 * (Med(res[name]) - none) / none, "0.0")}% vs_TFx={Log.F(100 * (Med(res[name]) - tfx) / tfx, "0.00")}% imbalance={s.Imbalance()}");
            }
            finally { foreach (var (_, s) in group) s.Dispose(); }
        }
    }

    /// <summary>
    /// S-7g (2026-12-04): cost of the S-7f remedy per substep on the 8 km map (4000² cells; the cost map of S-7 at 8 km, S-7b coste8),
    /// TFx without remedy, with theta (every wet surface face) and with theta only on faces >= th_h; 0, 200 and 2,000 acequias; interleaved passes.
    /// Then the GPU hash between passes: two fresh TFx+theta instances run the same substeps (one of them split in 7) and must agree.
    /// </summary>
    private static void RemCoste8(RenderingDevice rd, Cfg c, Action<string> log)
    {
        var k = c.coste; float th = CanalWater.Rem.Theta < 1f ? CanalWater.Rem.Theta : 0.9f, thH = CanalWater.Rem.ThetaMinH;
        var variants = new (string name, int mode, Remedies rem)[]
        {
            ("none", 0, new Remedies()), ("TFx", 4, new Remedies()), ("TFx+theta", 4, new Remedies { Theta = th }), ("TFx+theta_h", 4, new Remedies { Theta = th, ThetaMinH = thH })
        };
        log($"REMCOSTE8 sheet {k.lamina_m} m everywhere, dt {k.dt_s} s, warm {k.calentamiento}, {k.pasadas} passes x {k.subpasos} substeps interleaved; theta={th} th_h={thH}");
        foreach (var (load, side, na) in new[] { ("8km-N0", 4000, 0), ("8km-N200", 4000, 200), ("8km-N2000", 4000, 2000) })
        {
            var (g, v0) = CostMap(c, side, na, false);
            var group = new List<(string name, GpuCanal s)>();
            try
            {
                foreach (var v in variants) group.Add((v.name, new GpuCanal(rd, g, c.agua, v.mode, v0, v.mode == 4, 4096, v.mode == 4, v.rem)));
                foreach (var (_, s) in group) s.Time(k.dt_s, k.calentamiento);
                var res = group.ToDictionary(v => v.name, _ => new List<double>());
                for (int pass = 0; pass < k.pasadas; pass++) foreach (var (name, s) in group) res[name].Add(s.Time(k.dt_s, k.subpasos));
                double tfx = Med(res["TFx"]), none = Med(res["none"]);
                foreach (var (name, s) in group)
                    log($"REMCOSTE8 {load} {name}: ms_per_substep median={Log.F(Med(res[name]), "0.000")} max={Log.F(res[name].Max(), "0.000")} passes={string.Join('/', res[name].Select(x => Log.F(x, "0.000")))} vs_none={Log.F(100 * (Med(res[name]) - none) / none, "0.0")}% vs_TFx={Log.F(100 * (Med(res[name]) - tfx) / tfx, "0.00")}% imbalance={s.Imbalance()}");
            }
            finally { foreach (var (_, s) in group) s.Dispose(); }
            // GPU hash between passes (fresh instances, same substeps; the third split in 7 dispatch groups)
            var hashes = new List<string>(); long imb = 0;
            foreach (int split in new[] { 0, 0, 7 })
            {
                using var s = new GpuCanal(rd, g, c.agua, 4, v0, true, 4096, true, new Remedies { Theta = th });
                int n = (int)MathF.Round(c.agua.paso_mundo_s / k.dt_s); var none0 = new int[n]; // the cost dt (0.4 s): 150 substeps per world step
                for (int st = 0; st < 2; st++) s.Step(n, none0, split);
                imb = s.Imbalance(); hashes.Add($"{Fnv.Add(Fnv.Seed, s.ReadV()):x16}");
            }
            log($"REMCOSTE8 {load} TFx+theta hash run1/run2/split7={string.Join('/', hashes)} deterministic={hashes.Distinct().Count() == 1} imbalance={imb}");
        }
    }

    private static double Med(List<double> v) { var s = v.OrderBy(x => x).ToArray(); return s[s.Length / 2]; }

    // ------------------------------------------------------------------ M19, M20 (water)
    /// <summary>K6/K7: the S-7 cases with the geometry quantized to the record units; every layout, two runs and a split run.</summary>
    private static void EquivB(RenderingDevice rd, Cfg c, Action<string> log)
    {
        foreach (var name in new[] { "S-1x1-w1", "SCs-1x1-w1", "D-1x1-w1", "C3KF", "compuerta" })
        {
            var twin = Escenarios.RunTwin(c, Packing.QuantizeCase(Escenarios.Build(c, name)), 16, out var ns);
            string? refHash = null;
            foreach (var (vname, mode, flag) in Variants.Where(v => v.mode >= 2))
            {
                var hashes = new List<string>(); long imb = 0; int ext = 0, marked = 0;
                foreach (int split in new[] { 0, 0, 7 })
                {
                    var cs = Packing.QuantizeCase(Escenarios.Build(c, name));
                    using var s = new GpuCanal(rd, cs.G, c.agua, mode, cs.V0, flag);
                    double carry = 0;
                    for (int st = 0; st < ns.Count; st++)
                    {
                        if (cs.BeforeStep != null) { cs.BeforeStep(cs, st); s.UploadChannels(); }
                        var u = CanalWater.InflowUnits(ref carry, cs.Q, ns[st], c.agua.paso_mundo_s, c.agua.UnitM3);
                        s.Step(ns[st], u, split);
                    }
                    imb = Math.Max(imb, Math.Abs(s.Imbalance())); ext = s.ExtendedCells; marked = s.MarkedTiles;
                    hashes.Add($"{Fnv.Add(Fnv.Seed, s.ReadV()):x16}");
                }
                refHash ??= hashes[0];
                log($"EQUIVB {name} {vname}: steps={ns.Count} hash run1/run2/split7={string.Join('/', hashes)} deterministic={hashes.Distinct().Count() == 1} equals_S7={hashes[0] == refHash} extended_cells={ext} marked_tiles={marked} max_abs_imbalance={imb} twin_hashV={twin.HashV():x16} twin_imbalance={twin.Imbalance()}");
            }
        }
    }

    private static Caso Any(Cfg c, string name) => name.StartsWith("LIB-") ? Libre.Named(c, name) : name.StartsWith('D') ? Estabilidad.Named(c, name).Cs : Escenarios.Build(c, name);

    private static void Equiv(RenderingDevice rd, Cfg c, Action<string> log, string[] names, int gpuMode = 2, bool quantize = false, bool xl = false)
    {
        Caso Make(string n) => quantize ? Packing.QuantizeCase(Any(c, n)) : Any(c, n);
        foreach (var name in names)
        {
            var twin = Escenarios.RunTwin(c, Make(name), 16, out var ns);
            var hashes = new List<string>(); int[]? vg = null; long imb = 0;
            foreach (int split in new[] { 0, 0, 7 })
            {
                var cs = Make(name);
                using var s = new GpuCanal(rd, cs.G, c.agua, gpuMode, cs.V0, gpuMode == 4, 4096, xl);
                double carry = 0;
                for (int st = 0; st < ns.Count; st++)
                {
                    if (cs.BeforeStep != null) { cs.BeforeStep(cs, st); s.UploadChannels(); }
                    var u = CanalWater.InflowUnits(ref carry, cs.Q, ns[st], c.agua.paso_mundo_s, c.agua.UnitM3);
                    s.Step(ns[st], u, split);
                }
                vg = s.ReadV(); imb = s.Imbalance();
                hashes.Add($"{Fnv.Add(Fnv.Seed, vg):x16}");
            }
            var vt = twin.V; long diff = 0, maxd = 0, sumG = 0, sumT = 0;
            for (int i = 0; i < vt.Length; i++) { long d = Math.Abs((long)vt[i] - vg![i]); if (d != 0) diff++; maxd = Math.Max(maxd, d); sumG += vg[i]; sumT += vt[i]; }
            log($"EQUIV {name} mode={gpuMode} xl={xl} rem=[{CanalWater.Rem}]: steps={ns.Count} substeps={ns.Sum()} gpu_hash run1/run2/split7={string.Join('/', hashes)} gpu_deterministic={hashes.Distinct().Count() == 1} twin_hashV={twin.HashV():x16} gpu_equals_twin={hashes[0] == $"{twin.HashV():x16}"} cells_differing={diff}/{vt.Length} max_cell_diff_units={maxd} volume_gpu_m3={Log.F(sumG * c.agua.UnitM3, "0.000")} volume_twin_m3={Log.F(sumT * c.agua.UnitM3, "0.000")} rel_volume_diff={Log.F(sumT == 0 ? 0 : (double)(sumG - sumT) / sumT, "0.0e0")} gpu_imbalance={imb} twin_imbalance={twin.Imbalance()}");
        }
    }

    // ------------------------------------------------------------------ M20 (integers): apply_sources
    private static void FuentesGpu(RenderingDevice rd, Cfg c, Action<string> log)
    {
        var p = c.fuentes;
        foreach (var contract in new[] { "BT", "B" })
        {
            var twin = Fuentes.Run(p, contract, 1, c.agua.retardo_r);
            foreach (bool par in new[] { false, true })
            {
                var rng = new Rng(p.semilla); Fuentes.Shadufs(p, rng); var v0 = Fuentes.Initial(p, rng);
                using var a = new GpuCanal.Apply(rd, v0, 4096);
                ulong h = Fnv.Seed;
                foreach (var list in twin.Lists) { a.Run(list, contract == "BT", par); h = Fnv.Add(h, a.Served(list.Length)); h = Fnv.Add(h, a.V()); }
                log($"FUENTES-GPU {contract} {(par ? "parallel" : "serial")}: steps={twin.Lists.Count} gpu_hash={h:x16} twin_hash={twin.Hash:x16} identical={h == twin.Hash}");
            }
        }
        // cost on a 4 km water buffer
        var big = new int[4_000_000]; var r2 = new Rng(5); for (int i = 0; i < big.Length; i++) big[i] = r2.Int(4000);
        foreach (int count in p.entradas_coste)
            foreach (bool par in new[] { false, true })
            {
                using var a = new GpuCanal.Apply(rd, big, count);
                var e = new List<Entry>(); var r3 = new Rng(9);
                for (int k = 0; k < count; k++) e.Add(new Entry { Cell = r3.Int(big.Length), Amount = 1 + r3.Int(2000), Kind = k % 10 == 0 ? 1 : k % 10 == 1 ? 2 : 0, Dest = r3.Int(big.Length), System = k % 3, Requester = k });
                var list = Fuentes.Canonical(e); var ms = new List<double>();
                for (int rep = 0; rep < 23; rep++) { double t = a.Run(list, true, par); if (rep >= 3) ms.Add(t); }
                log($"FUENTES-COSTE entries={count} {(par ? "parallel" : "serial")}: ms median={Log.F(Med(ms), "0.000")} max={Log.F(ms.Max(), "0.000")} (submit + sync, wall clock)");
            }
    }
}
