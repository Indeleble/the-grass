// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿subrejilla de 8 m con refinado local automático a 2 m donde hay obras finas? / Fecha: 2026-11-28
// Scenarios of spike-agua-refinado-local: detection (false positives), synthetic colony (refined cells and counted cost), determinism with
// works, and the cost of re-detecting after edits. NO wall-clock results (spike-agua-7 measures time on this machine).
using Base.Valle;

namespace Base;

public static class Refinado
{
    private static string F(double v, string fmt = "0.###") => Registro.F(v, fmt);

    // ------------------------------------------------------------------ detection: refined coarse cells on the natural valley (no works)
    public static void Detectar(Args a, Cfg c, Registro log, int th)
    {
        var r = c.refinado; uint seed = a.UInt("seed", 42);
        var cases = new List<(string, Grid)>
        {
            ($"4 km (noise {c.valle.ruido_amplitud_m} m, the 'coste' valley)", Escenarios.Valley(c.coste.lado_m, c.coste.celda_m, seed, c.valle, th)),
            ($"1 km (noise {c.fidelidad.ruido_amplitud_m} m, the 'fid' valley)", Escenarios.Valley(c.fidelidad.lado_m, c.fidelidad.celda_cand_m, seed, c.valle.With(c.fidelidad.ruido_amplitud_m, c.fidelidad.jitter_centro_m), th)),
        };
        foreach (var (label, g) in cases)
            foreach (int f in new[] { 4, 2 })
            {
                int nx = g.Nx / f, ny = g.Ny / f; var b = new float[nx * ny]; var st = new float[nx * ny]; long ops = 0;
                var opsRow = new long[ny];
                Parallel.For(0, ny, new ParallelOptions { MaxDegreeOfParallelism = th }, cy =>
                {
                    for (int cx = 0; cx < nx; cx++) { b[cy * nx + cx] = SubWater.BarrierOf(g.Z, g.Nx, cx, cy, f, out st[cy * nx + cx], out int o); opsRow[cy] += o; }
                });
                ops = opsRow.Sum();
                long n = (long)(nx - 2) * ny; // inlet and outlet columns never refine
                bool Interior(int i) => i % nx != 0 && i % nx != nx - 1;
                var parts = r.umbrales_barrera_detectar.Select(t => { long k = Enumerable.Range(0, nx * ny).LongCount(i => Interior(i) && b[i] >= t); return $"B>={F(t, "0.00")}: {k} ({F(100.0 * k / n, "0.00")} %)"; });
                long ke = Enumerable.Range(0, nx * ny).LongCount(i => Interior(i) && st[i] >= r.umbral_escalon_m);
                var bs = Enumerable.Range(0, nx * ny).Where(Interior).Select(i => (double)b[i]).OrderBy(x => x).ToArray();
                log.Line($"DETECTAR {label} coarse {g.Cell * f} m ({n:N0} interior cells): {string.Join(" | ", parts)} | step>={r.umbral_escalon_m} m (variant e): {ke} ({F(100.0 * ke / n, "0.00")} %) | B p50={F(bs[bs.Length / 2], "0.000")} p99={F(bs[(int)(bs.Length * 0.99)], "0.000")} p99.9={F(bs[(int)(bs.Length * 0.999)], "0.000")} max={F(bs[^1], "0.000")} | detection ops={ops:N0} ({F((double)ops / n, "0")} per cell)");
            }
    }

    // ------------------------------------------------------------------ synthetic colony (fixed before measuring; data in refinado.colonia_*)
    public sealed record Obra(string Type, List<(int fx, int fy, float z)> Cells, bool Wall);

    /// <summary>4-connected raster line (a 1-cell wall drawn this way is watertight for face flow).</summary>
    private static List<(int, int)> Line(float x0, float y0, float x1, float y1, float cell)
    {
        var l = new List<(int, int)>(); float len = MathF.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); int n = Math.Max(1, (int)(len / (cell * 0.25f)));
        int px = int.MinValue, py = 0;
        for (int k = 0; k <= n; k++)
        {
            int fx = (int)MathF.Floor((x0 + (x1 - x0) * k / n) / cell), fy = (int)MathF.Floor((y0 + (y1 - y0) * k / n) / cell);
            if (fx == px && fy == py) continue;
            if (px != int.MinValue && fx != px && fy != py) l.Add((fx, py));
            l.Add((fx, fy)); px = fx; py = fy;
        }
        return l;
    }

    public static List<Obra> Colony(int size, Grid g, Terrain terr, Cfg c, uint seed)
    {
        var r = c.refinado; var e = c.subrejilla; var v = g.P; float cell = g.Cell; int nx = g.Nx, ny = g.Ny;
        var rng = new Rng(seed ^ 0xC0109A5u ^ (uint)size * 0x9E3779B9u);
        float U(ref Rng q, float lo, float hi) => lo + (hi - lo) * q.NextFloat();
        bool In(int fx, int fy)
        {
            if (fx < 1 || fy < 1 || fx >= nx - 1 || fy >= ny - 1) return false;
            float px = (fx + 0.5f) * cell; if (px < r.colonia_x_m[0] || px >= r.colonia_x_m[1]) return false;
            return MathF.Abs(terr.SignedDistance(fx, fy)) < r.colonia_distancia_cauce_m && !g.IsChannel(fx, fy);
        }
        (float x, float y) Spot(ref Rng q)
        {
            while (true)
            {
                float x = U(ref q, r.colonia_x_m[0], r.colonia_x_m[1]), y = U(ref q, 0, ny * cell);
                if (In((int)(x / cell), (int)(y / cell))) return (x, y);
            }
        }
        var obras = new List<Obra>();
        // terraces with parapet (100 x 100 m on one bank, benches as spike 6)
        int nb = (int)MathF.Round(r.colonia_bancales_ha[size] * 1e4f / (r.colonia_bancal_lado_m * r.colonia_bancal_lado_m));
        for (int k = 0; k < nb; k++)
        {
            float px0 = U(ref rng, r.colonia_x_m[0], r.colonia_x_m[1] - r.colonia_bancal_lado_m), s0 = U(ref rng, r.colonia_bancal_s_m[0], r.colonia_bancal_s_m[1] - r.colonia_bancal_lado_m);
            float side = rng.NextFloat() < 0.5f ? -1f : 1f;
            int fx0 = (int)(px0 / cell), fx1 = (int)((px0 + r.colonia_bancal_lado_m) / cell);
            var zb = new Dictionary<int, float>();
            for (int fy = 1; fy < ny - 1; fy++) for (int fx = fx0; fx < fx1; fx++)
                {
                    float sd = terr.SignedDistance(fx, fy), s = MathF.Abs(sd);
                    if (MathF.Sign(sd) != side || s < s0 || s >= s0 + r.colonia_bancal_lado_m || g.IsChannel(fx, fy)) continue;
                    int bench = (int)MathF.Floor((s - s0) / e.bancal_ancho_m); float px = (fx + 0.5f) * cell;
                    zb[fy * nx + fx] = v.cota_origen_m - v.pendiente_cauce * px + Terrain.Profile(v, s0) + bench * e.bancal_escalon_m;
                }
            float Zb(int i) => zb.TryGetValue(i, out var z) ? z : g.Z[i];
            var benches = new List<(int, int, float)>(); var lips = new List<(int, int, float)>();
            foreach (var (i, z) in zb.OrderBy(p => p.Key))
            {
                bool lip = Zb(i - 1) < z - 0.01f || Zb(i + 1) < z - 0.01f || Zb(i - nx) < z - 0.01f || Zb(i + nx) < z - 0.01f;
                if (lip) lips.Add((i % nx, i / nx, z + e.bancal_pretil_m)); else benches.Add((i % nx, i / nx, z));
            }
            obras.Add(new Obra("bancal", benches, false)); obras.Add(new Obra("bancal", lips, true));
        }
        // ditches (1 cell 0.5 m below the ground) with a 1-cell bank +0.3 m on the downhill side
        for (float done = 0; done < r.colonia_acequias_km[size] * 1000;)
        {
            var (x0, y0) = Spot(ref rng); float len = U(ref rng, r.colonia_acequia_tramo_m[0], r.colonia_acequia_tramo_m[1]), ang = U(ref rng, 0, MathF.PI);
            var line = Line(x0, y0, x0 + len * MathF.Cos(ang), y0 + len * MathF.Sin(ang), cell).Where(p => In(p.Item1, p.Item2)).ToList();
            var set = new HashSet<(int, int)>(line); var ditch = new List<(int, int, float)>(); var bank = new List<(int, int, float)>();
            (int dx, int dy) nrm = MathF.Abs(MathF.Sin(ang)) > MathF.Abs(MathF.Cos(ang)) ? (1, 0) : (0, 1);
            foreach (var (fx, fy) in line)
            {
                ditch.Add((fx, fy, g.Z[fy * nx + fx] - r.colonia_acequia_profundidad_m));
                int ax = fx + nrm.dx, ay = fy + nrm.dy, bx = fx - nrm.dx, by = fy - nrm.dy;
                if (!In(ax, ay) || !In(bx, by)) continue;
                var (lx, ly) = g.Z[ay * nx + ax] < g.Z[by * nx + bx] ? (ax, ay) : (bx, by);
                if (!set.Contains((lx, ly))) bank.Add((lx, ly, g.Z[ly * nx + lx] + r.colonia_caballon_m));
            }
            obras.Add(new Obra("acequia", ditch, false)); obras.Add(new Obra("acequia", bank.Distinct().ToList(), true)); done += len;
        }
        // walls 1 cell thick +1.5 m, straight runs at any angle
        for (float done = 0; done < r.colonia_muros_km[size] * 1000;)
        {
            var (x0, y0) = Spot(ref rng); float len = U(ref rng, r.colonia_muro_tramo_m[0], r.colonia_muro_tramo_m[1]), ang = U(ref rng, 0, 2 * MathF.PI);
            var cells = Line(x0, y0, x0 + len * MathF.Cos(ang), y0 + len * MathF.Sin(ang), cell).Where(p => In(p.Item1, p.Item2)).Select(p => (p.Item1, p.Item2, g.Z[p.Item2 * nx + p.Item1] + r.colonia_muro_altura_m)).ToList();
            obras.Add(new Obra("muro", cells, true)); done += len;
        }
        // buildings: half loose, half in rows of 4-8 with a 2 m gap
        void Building(float x, float y, float side, List<(int, int, float)> into)
        {
            int s = Math.Max(1, (int)MathF.Round(side / cell)), fx0 = (int)(x / cell), fy0 = (int)(y / cell);
            for (int j = 0; j < s; j++) for (int i = 0; i < s; i++) if (In(fx0 + i, fy0 + j)) into.Add((fx0 + i, fy0 + j, g.Z[(fy0 + j) * nx + fx0 + i] + r.colonia_edificio_altura_m));
        }
        int nBuild = r.colonia_edificios[size], loose = nBuild / 2, placed = 0;
        for (int k = 0; k < loose; k++) { var (x, y) = Spot(ref rng); var l = new List<(int, int, float)>(); Building(x, y, U(ref rng, r.colonia_edificio_lado_m[0], r.colonia_edificio_lado_m[1]), l); obras.Add(new Obra("edificio", l, true)); placed++; }
        while (placed < nBuild)
        {
            var (x, y) = Spot(ref rng); int n = Math.Min(nBuild - placed, r.colonia_fila_n[0] + (int)(rng.NextFloat() * (r.colonia_fila_n[1] - r.colonia_fila_n[0] + 1)));
            bool alongX = rng.NextFloat() < 0.5f; var l = new List<(int, int, float)>(); float side = U(ref rng, r.colonia_edificio_lado_m[0], r.colonia_edificio_lado_m[1]);
            for (int k = 0; k < n; k++) { Building(x, y, side, l); if (alongX) x += side + r.colonia_fila_hueco_m; else y += side + r.colonia_fila_hueco_m; placed++; }
            obras.Add(new Obra("fila", l, true));
        }
        return obras;
    }

    public static void Apply(SubWater m, IEnumerable<Obra> obras)
    {
        foreach (var o in obras) { if (o.Cells.Count == 0) continue; if (o.Wall) m.SetWall(o.Cells); else m.SetFine(o.Cells); }
    }

    public static void Colonia(Args a, Cfg c, Registro log, int th)
    {
        uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        var terr = new Terrain(c.coste.lado_m, c.coste.celda_m, seed, c.valle, th); var g = Grid.From(terr);
        foreach (int size in a.Str("tamanos", "0,1").Split(',').Select(int.Parse))
        {
            var obras = Colony(size, g, terr, c, seed);
            string label = size == 0 ? "pequeña" : "grande";
            log.Line($"COLONIA {label} on {c.coste.lado_m} m: " + string.Join(" ", obras.GroupBy(o => o.Type).Select(gr => $"{gr.Key}={gr.Sum(o => o.Cells.Count)} fine cells")));
            foreach (var spec in a.Str("methods", "rl8,rl8e,rl4,rl4e").Split(','))
            {
                var m = (SubWater)Escenarios.Make(spec, g, c, th, Array.Empty<float>());
                int natural = m.RefinedCount; long ncells = (long)m.Nx * m.Ny;
                Apply(m, obras);
                var parts = obras.GroupBy(o => o.Type).Select(gr =>
                {
                    var touched = new HashSet<int>(gr.SelectMany(o => o.Cells).Select(p => (p.fy / m.F) * m.Nx + p.fx / m.F));
                    int refd = touched.Count(m.IsRefined);
                    return $"{gr.Key}: touched {touched.Count} refined {refd} ({F(100.0 * refd / Math.Max(1, touched.Count), "0")} %)";
                });
                log.Line($"  {spec} (coarse {m.Dx} m, {ncells:N0} cells): refined natural={natural} with colony={m.RefinedCount} ({F(100.0 * m.RefinedCount / ncells, "0.000")} % of the map; {m.RefinedCount * m.M:N0} fine cells) interface={m.InterfaceCount} | {string.Join(" | ", parts)}");
            }
            if (!a.Flag("coste")) continue;
            foreach (var spec in a.Str("coste-methods", "sg8,rl8,rl8g").Split(','))
            {
                if (!a.Flag("no-pico"))
                {
                // peak: warm-up + measured steps
                var m = (SubWater)Escenarios.Make(spec, g, c, th, Array.Empty<float>()); Apply(m, obras);
                float q = c.agua.QPico; m.InitChannel(q);
                int warm = (int)(a.Dbl("warm-h", c.coste.horas_calentamiento) * 3600 / dt);
                for (int s = 0; s < warm; s++) m.Advance(dt, q);
                var w = new List<Escenarios.Work>();
                for (int s = 0; s < a.Int("steps", c.coste.pasos_medidos); s++) { m.Advance(dt, q); w.Add(Escenarios.WorkOf(m)); }
                log.Line($"COLONIA-COSTE {label} {spec} pico: " + SummPublic(w) + $" | refined={m.RefinedCount} balance={m.Imbalance()} hash=0x{m.Hash():X16}");
                }
                // storm 100 % runoff in one step, estiaje inflow
                var ms = (SubWater)Escenarios.Make(spec, g, c, th, Array.Empty<float>()); Apply(ms, obras);
                ms.InitChannel(c.agua.QEstiaje);
                var mask = Water2.RunoffMask(g.Cell, 1f, c.tormenta.escala_parche_m, seed); float rain = c.agua.lamina_tormenta_mm * 1e-3f;
                var ws = new List<Escenarios.Work>();
                double spreadH = a.Dbl("reparto-h", 0); int nRain = spreadH > 0 ? (int)Math.Round(spreadH * 3600 / dt) : 1;
                int stSteps = spreadH > 0 ? c.subrejilla.pasos_coste_reparto : c.tormenta.pasos_coste;
                for (int s = 0; s < stSteps; s++)
                {
                    var rf = Escenarios.RainAt(s, nRain, rain, g.Cell, c.agua.UnitM3, mask); if (rf != null) ms.Rain(rf);
                    ms.Advance(dt, c.agua.QEstiaje); ws.Add(Escenarios.WorkOf(ms));
                }
                log.Line($"COLONIA-COSTE {label} {spec} tormenta 100 % over {nRain} step(s): " + SummPublic(ws) + $" | balance={ms.Imbalance()} hash=0x{ms.Hash():X16}");
                log.Line($"  first 10 steps: " + SummPublic(ws.Take(10).ToList()));
            }
        }
    }

    private static string SummPublic(List<Escenarios.Work> w) => Escenarios.SummOf(w);

    // ------------------------------------------------------------------ determinism with works (1 km): diagonal wall, terraces with parapet, row
    public static List<Obra> Obras1km(Grid gc, Terrain terr, ValleParams v, Cfg c)
    {
        var e = c.subrejilla; int nx = gc.Nx, ny = gc.Ny; float cell = gc.Cell;
        int xw = (int)MathF.Round(e.muro_x_m / cell);
        float crest = v.cota_origen_m - v.pendiente_cauce * e.muro_x_m - v.profundidad_cauce_m + e.muro_altura_m;
        var wall = new List<(int, int, float)>();
        for (int fy = 0; fy < ny; fy++) for (int fx = 0; fx < nx; fx++) if (fx - fy == xw - ny / 2) wall.Add((fx, fy, MathF.Max(gc.Z[fy * nx + fx], crest)));
        var (benches, lips, _) = Escenarios.BancalCells(true, gc, terr, v, e);
        int thick = (int)MathF.Round(e.fila_grueso_m / cell), xr = (int)MathF.Round(e.fila_x_m / cell * 0.6f); xr = xr - xr % 4 + 1;
        var row = new List<(int, int, float)>();
        for (int fy = 0; fy < ny; fy++) for (int fx = xr; fx < xr + thick; fx++) { float s = MathF.Abs(terr.SignedDistance(fx, fy)); if (s >= e.fila_hueco_m / 2 && s <= e.fila_alcance_m) row.Add((fx, fy, gc.Z[fy * nx + fx] + e.edificio_altura_m)); }
        return new List<Obra> { new("muro", wall, true), new("bancal", benches, false), new("bancal", lips, true), new("fila", row, true) };
    }

    public static void DetRl(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s, rain = c.agua.lamina_tormenta_mm * 1e-3f;
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var terr = new Terrain(f.lado_m, f.celda_cand_m, seed, v, th); var g = Grid.From(terr);
        var obras = Obras1km(g, terr, v, c);
        var mask = Water2.RunoffMask(g.Cell, 0.25f, c.tormenta.escala_parche_m, seed);
        foreach (var spec in a.Str("methods", "rl8,rl8e,rl8g,rl4").Split(','))
        {
            var res = new List<string>(); string info = "";
            foreach (var (label, t) in new[] { ("4t_a", 4), ("4t_b", 4), ("2t", 2), ("1t", 1) })
            {
                var m = (SubWater)Escenarios.Make(spec, g, c, t, Array.Empty<float>()); Apply(m, obras);
                m.InitChannel(c.agua.QEstiaje);
                for (int s = 0; s < 60; s++) { if (s == 5) m.Rain((x, y) => mask(x, y) ? rain : 0f); m.Advance(dt, s < 30 ? c.agua.QPico : c.agua.QEstiaje); }
                res.Add($"{label}=0x{m.Hash():X16}(imb={m.Imbalance()})"); info = m.RefInfo();
            }
            bool same = res.Select(x => x[(x.IndexOf('=') + 1)..x.IndexOf('(')]).Distinct().Count() == 1;
            log.Line($"DET-RL {spec} 1 km with diagonal wall + terraces with parapet + row, 60 steps (pico 30 + estiaje 30, storm 25 % at step 5): {string.Join("  ", res)} -> {(same ? "IDENTICAL" : "DIFFERENT")} |{info}");
        }
    }

    // ------------------------------------------------------------------ cost of re-detecting after edits (1, 100, 10 000 fine cells) and determinism
    public static void EditarRl(Args a, Cfg c, Registro log, int th)
    {
        var f = c.fidelidad; var e = c.subrejilla; uint seed = a.UInt("seed", 42); float dt = c.agua.paso_mundo_s;
        var v = c.valle.With(f.ruido_amplitud_m, f.jitter_centro_m);
        var terr = new Terrain(f.lado_m, f.celda_cand_m, seed, v, th); var g = Grid.From(terr);
        int nx = g.Nx, ny = g.Ny;
        // edits: 1 cell (+3 m), a row of 100 cells (+3 m, fine column 1 of 4, across the floodplain), a 200 x 200 m terraforming (-1 m)
        int xr = (int)(600 / g.Cell); xr = xr - xr % 4 + 1; int y0 = ny / 2 - 50;
        var one = new List<(int, int, float)> { (nx / 3, ny / 2 + 30, g.Z[(ny / 2 + 30) * nx + nx / 3] + e.edificio_altura_m) };
        var row = Enumerable.Range(y0, 100).Select(fy => (xr, fy, g.Z[fy * nx + xr] + e.edificio_altura_m)).ToList();
        int sd = (int)(200 / g.Cell), sx = (int)(300 / g.Cell) + 1, sy = ny / 2 - sd / 2 + 1;
        var terra = new List<(int, int, float)>(); for (int fy = sy; fy < sy + sd; fy++) for (int fx = sx; fx < sx + sd; fx++) terra.Add((fx, fy, g.Z[fy * nx + fx] + e.terraformacion_desnivel_m));
        var rowBack = row.Select(p => (p.Item1, p.Item2, g.Z[p.Item2 * nx + p.Item1])).ToList();
        var edits = new (int step, string name, List<(int, int, float)> cells)[] { (10, "1 cell (+3 m)", one), (11, "row of 100 cells (+3 m)", row), (12, "terraform 200x200 m = 10 000 cells (-1 m)", terra), (20, "row removed (100 cells back)", rowBack) };
        foreach (var spec in a.Str("methods", "rl8,rl8e,rl4").Split(','))
        {
            var hashes = new List<string>();
            foreach (int t in new[] { 4, 4, 1 })
            {
                var m = (SubWater)Escenarios.Make(spec, g, c, t, Array.Empty<float>());
                m.InitChannel(c.agua.QPico);
                var lines = new List<string>();
                for (int s = 0; s < 40; s++)
                {
                    foreach (var (step, name, cells) in edits)
                    {
                        if (s != step) continue;
                        long before = m.UnitsStored(); int rb = m.RefinedCount;
                        var cost = m.SetFine(cells); var re = m.LastRefineEdit;
                        long listScan = re.ToRefined + re.ToCoarse > 0 ? (long)m.Nx * m.Ny : 0;
                        lines.Add($"{name}: coarse tables={cost.CoarseCells} values_sorted={cost.ValuesSorted} strips={cost.Strips} | re-detected={re.Detected} detect_ops={re.DetectOps:N0} to_refined={re.ToRefined} to_coarse={re.ToCoarse} units_moved={re.UnitsMoved:N0} faces_zeroed={re.FacesZeroed:N0} list_scan_cells={listScan:N0} | refined {rb}->{m.RefinedCount} stored_units_change={m.UnitsStored() - before}");
                    }
                    m.Advance(dt, c.agua.QPico);
                }
                hashes.Add($"{t}t=0x{m.Hash():X16}(imb={m.Imbalance()})");
                if (hashes.Count == 1) foreach (var l in lines) log.Line($"EDIT-RL {spec} (coarse {m.Dx} m): {l}");
            }
            bool same = hashes.Select(x => x[(x.IndexOf('=') + 1)..x.IndexOf('(')]).Distinct().Count() == 1;
            log.Line($"EDIT-RL-DET {spec}: 40 pico steps with edits at 10, 11, 12, 20: {string.Join("  ", hashes)} -> {(same ? "IDENTICAL" : "DIFFERENT")}");
        }
    }
}
