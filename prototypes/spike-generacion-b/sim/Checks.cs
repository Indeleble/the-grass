// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Guarantee function (pruebas.md, «Garantías»): the closed subset of CA listed in the ficha (M5, M7).
// ε = 1 unit (0.1 mm ≈ the 1e-4 m of pruebas.md). Slopes are compared with precomputed tangents (TR-mapa-009). Neighbourhood: 8.
namespace Gen;

public sealed class CheckResult
{
    public readonly SortedDictionary<string, (bool ok, string detail)> R = new(StringComparer.Ordinal);
    public readonly Dictionary<string, double> Metrics = new();
    public void Add(string id, bool ok, string detail = "") => R[id] = (ok, detail);
    public IEnumerable<string> Lines() => R.Select(kv => $"{kv.Key}: {(kv.Value.ok ? "OK" : "FAIL")} {kv.Value.detail}");
}

public static class Checks
{
    static readonly int[] DI8 = { 1, -1, 0, 0, 1, 1, -1, -1 }, DJ8 = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static string F2(double v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

    public static Proj ProjCell(World w, int k)
    {
        int c = (k / w.W / World.Chunk) * w.CW + (k % w.W / World.Chunk);
        double x = (k % w.W + 0.5) * World.Cell, y = (k / w.W + 0.5) * World.Cell;
        return w.Cand[c].Length > 0 ? w.Ax.Project(x, y, w.Cand[c]) : w.Ax.ProjectBrute(x, y);
    }

    /// <summary>SP-1b: projection on the channel polyline (= the valley axis in modes a and c).</summary>
    public static Proj ProjCh(World w, int k)
    {
        if (w.Ch == null) return ProjCell(w, k);
        int c = (k / w.W / World.Chunk) * w.CW + (k % w.W / World.Chunk);
        double x = (k % w.W + 0.5) * World.Cell, y = (k / w.W + 0.5) * World.Cell;
        return w.ChCand[c] != null && w.ChCand[c].Length > 0 ? w.Ch.Project(x, y, w.ChCand[c]) : w.Ch.ProjectBrute(x, y);
    }

    public static CheckResult Run(World w)
    {
        var r = new CheckResult(); var p = w.Pm; var ax = w.Ax; int W = w.W; double S = p.tamano_mapa_m, C = S / 2, cell = World.Cell;
        double t2 = DetMath.TanDeg(p.pendiente_terraza_max_grados), t03 = DetMath.TanDeg(p.pendiente_drenaje_min_grados), t12 = DetMath.TanDeg(p.pendiente_escarpe_min_grados);
        double t20 = DetMath.TanDeg(p.pendiente_natural_max_grados), t3 = DetMath.TanDeg(p.pendiente_inicio_max_grados);
        double Dist(int di, int dj) => (di != 0 && dj != 0 ? 1.4142135623730951 : 1) * cell * Units.PerMetre;
        bool Corr(int k) => (w.Flags[k] & (byte)Fl.Corregida) != 0;

        // ---- CA-03 ----
        double x0 = ax.X[0], y0 = ax.Y[0], x1 = ax.X[^1], y1 = ax.Y[^1];
        bool opp = (x0 == 0 && x1 == S) || (x0 == S && x1 == 0) || (y0 == 0 && y1 == S) || (y0 == S && y1 == 0);
        r.Add("CA-03a", opp, $"entry=({F2(x0)},{F2(y0)}) exit=({F2(x1)},{F2(y1)})");
        var pc = ax.ProjectBrute(C, C);
        r.Add("CA-03b", Math.Abs(pc.S) <= p.distancia_cauce_centro_max_m, $"dist={F2(Math.Abs(pc.S))}");
        double Corner(double x, double y) { double m = double.MaxValue; foreach (var (cx, cy) in new[] { (0.0, 0.0), (S, 0.0), (0.0, S), (S, S) }) m = Math.Min(m, Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))); return m; }
        bool straight = true; double maxDev = 0; var ch = w.Ch ?? ax;
        for (int i = 0; i < ch.N; i++)
        {
            bool head = ch.T[i] <= p.tramo_recto_borde_rio_m, tail = ch.Length - ch.T[i] <= p.tramo_recto_borde_rio_m;
            if (!head && !tail) continue;
            double dev = ch.Orientation < 2 ? Math.Abs(ch.Y[i] - (head ? y0 : y1)) : Math.Abs(ch.X[i] - (head ? x0 : x1));
            maxDev = Math.Max(maxDev, dev); if (dev > cell / 2) straight = false;
        }
        r.Add("CA-03c", Corner(x0, y0) >= p.distancia_esquina_rio_min_m && Corner(x1, y1) >= p.distancia_esquina_rio_min_m && straight, $"corner_min={F2(Math.Min(Corner(x0, y0), Corner(x1, y1)))} straight_dev={F2(maxDev)}");
        var cauce = new List<int>(); for (int k = 0; k < w.N; k++) if (w.Form[k] == (byte)F.Cauce) cauce.Add(k);
        var tc = new Dictionary<int, double>(); foreach (int k in cauce) tc[k] = ProjCh(w, k).T;
        int touch = 0;
        foreach (int k in cauce) for (int d = 0; d < 8; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; if (tc.TryGetValue(n, out double tn) && Math.Abs(tn - tc[k]) > 20) touch++;
            }
        r.Add("CA-03d", ch.Sinuosity <= p.sinuosidad_max && touch == 0, $"sinuosity={F2(ch.Sinuosity)} touching_pairs={touch}");
        r.Metrics["sinuosidad"] = ch.Sinuosity;

        // ---- CA-04 ----
        int f2 = 0;
        for (int i = 0; i + 1 < ch.N; i++) { double req = p.pendiente_cauce_min * (ch.T[i + 1] - ch.T[i]) * Units.PerMetre; if (ch.ZU[i + 1] > ch.ZU[i] - req + 1) f2++; }
        int noLower8 = 0, noLower4 = 0;
        foreach (int k in cauce)
        {
            if ((w.Water[k] & 32) != 0) continue; // exit cells
            bool l8 = false, l4 = false;
            for (int d = 0; d < 8; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; byte fn = w.Form[n];
                if ((fn == (byte)F.Cauce || fn == (byte)F.Conexion) && w.H[n] < w.H[k]) { l8 = true; if (d < 4) l4 = true; }
            }
            if (!l8) noLower8++; if (!l4) noLower4++;
        }
        r.Add("CA-04a", f2 == 0, $"pairs_failing_F2={f2}");
        r.Add("V14-lecho-descendente", noLower8 == 0, $"cauce_cells={cauce.Count} without_lower_neighbour_8={noLower8} with_4={noLower4}");
        int rF2 = 0, rNoMouth = 0;
        foreach (var s in w.Ramblas)
        {
            for (int q = 1; q < s.Zr.Length; q++) if (s.Zr[q] - s.Zr[q - 1] < p.pendiente_rambla_min - 1e-12) rF2++;
        }
        var ramCells = new List<int>(); for (int k = 0; k < w.N; k++) if (w.Form[k] == (byte)F.Rambla) ramCells.Add(k);
        foreach (var s in w.Ramblas)
        {
            int m = w.CellAt(s.Ax, s.Ay); bool touches = false;
            for (int dj = -3; dj <= 3 && !touches; dj++) for (int di = -3; di <= 3 && !touches; di++)
                {
                    int i = m % W + di, j = m / W + dj; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                    if (w.Form[j * W + i] == (byte)F.Lecho) touches = true;
                }
            if (!touches) rNoMouth++;
        }
        r.Add("CA-04c", rF2 == 0 && rNoMouth == 0, $"rambla_pairs_failing={rF2} without_mouth_on_lecho={rNoMouth}");
        r.Add("CA-12h-cuenta", w.Ramblas.Count == p.ramblas_laterales, $"ramblas={w.Ramblas.Count}/{p.ramblas_laterales}");

        // ---- CA-05a, b, e: walk the perpendicular through the start ----
        var (nx, ny) = ax.NormalAt(ax.Apex); double axx = ax.X[ax.Apex], axy = ax.Y[ax.Apex];
        List<(double s, byte f, byte lv, int k)> Walk(int side)
        {
            var l = new List<(double, byte, byte, int)>();
            for (double s = 0; ; s += 1)
            {
                double x = axx + side * nx * s, y = axy + side * ny * s; if (x < 0 || y < 0 || x >= S || y >= S) break;
                int k = w.CellAt(x, y); l.Add((s, w.Form[k], w.Level[k], k));
            }
            return l;
        }
        int Rank(byte f, byte lv) => f switch { (byte)F.Cauce => 0, (byte)F.Lecho => 1, (byte)F.Llanura => 2, (byte)F.Terraza or (byte)F.Escarpe => 2 + lv, (byte)F.Ladera => 3 + p.niveles_terraza, (byte)F.Meseta => 4 + p.niveles_terraza, _ => -1 };
        bool seqOk = true; string seqStart = "";
        foreach (int side in new[] { ax.OuterSign, -ax.OuterSign })
        {
            int last = -1; var seq = new List<string>();
            foreach (var (s, f, lv, k) in Walk(side))
            {
                int rk = Rank(f, lv); if (rk < 0) continue;
                if (rk != last) seq.Add(((F)f).ToString() + (lv > 0 ? lv.ToString() : ""));
                if (rk < last) seqOk = false; last = rk;
            }
            if (side == ax.OuterSign) seqStart = string.Join(">", seq);
        }
        r.Add("CA-05a", seqOk, seqStart);
        var walkStart = Walk(ax.OuterSign);
        int levels = walkStart.Where(a => a.f == (byte)F.Terraza).Select(a => a.lv).Distinct().Count();
        r.Add("CA-05b", levels == p.niveles_terraza, $"levels={levels}");
        // CA-05e
        int ic = 0; double bd = double.MaxValue; for (int i = 0; i < ax.N; i++) { double d = (ax.X[i] - C) * (ax.X[i] - C) + (ax.Y[i] - C) * (ax.Y[i] - C); if (d < bd) { bd = d; ic = i; } }
        double kap = ax.CurvatureAt(ic); double radius = kap == 0 ? double.PositiveInfinity : 1 / Math.Abs(kap);
        bool onCurve = radius <= p.tec_radio_curva_def_m && Math.Sign(kap) == -ax.OuterSign;
        int startSide = Math.Sign(w.SDm[w.StartCell]);
        double lechoEdge = 0; bool llanuraBetween = false; double escW = 0; bool inEsc = false, passedLecho = false;
        foreach (var (s, f, lv, k) in walkStart)
        {
            if (f == (byte)F.Charca || f == (byte)F.Conexion || f == (byte)F.Meandro || f == (byte)F.Rambla) continue;
            if (f == (byte)F.Cauce || f == (byte)F.Lecho) { lechoEdge = s; continue; }
            passedLecho = true;
            if (f == (byte)F.Llanura) llanuraBetween = true;
            if (f == (byte)F.Escarpe && lv == 1) { escW += 1; inEsc = true; } else if (inEsc) break;
        }
        double escLecho = (p.altura_llanura_sobre_cauce_m + p.altura_escalon_terraza_m - p.profundidad_cauce_m) / t12;
        double wIni = p.ancho_lecho_seco_m / 2 + escLecho + p.radio_inicio_llano_m + p.ancho_fundido_remate_m;
        double wIniMax = p.ancho_lecho_seco_m / 2 + escLecho + p.ancho_terraza_m - p.radio_inicio_llano_m - p.ancho_fundido_remate_m;
        double sStart = Math.Abs(w.SDm[w.StartCell]) / 10.0;
        double cOff = ((C - axx) * nx + (C - axy) * ny) * ax.OuterSign;
        bool centreOther = cOff < 0;
        bool e = onCurve && startSide == ax.OuterSign && !llanuraBetween && lechoEdge <= p.ancho_lecho_seco_m / 2 + cell && escW <= escLecho + cell && sStart <= wIniMax + cell && (!centreOther || sStart <= wIni + cell);
        r.Add("CA-05e", e, $"closest_idx={ic} apex={ax.Apex} radius={F2(radius)} outer_ok={startSide == ax.OuterSign} llanura_between={llanuraBetween} lecho_edge={F2(lechoEdge)} esc_w={F2(escW)}/{F2(escLecho)} s_start={F2(sStart)} w_ini={F2(wIni)} w_ini_max={F2(wIniMax)} centre_other_side={centreOther}");

        // ---- CA-05c: scarp-top cells, height over the nearest channel point ----
        int topCells = 0, litFail = 0, cellFail = 0; double litMax = 0, cellMax = 0;
        var tCache = new Dictionary<int, Proj>();
        Proj PC(int k) { if (!tCache.TryGetValue(k, out var pr)) { pr = ProjCell(w, k); tCache[k] = pr; } return pr; }
        double drainEff = t03 * p.tec_factor_caida_terraza;
        for (int k = 0; k < w.N; k++)
        {
            if (w.Form[k] != (byte)F.Terraza || Corr(k)) continue;
            byte lv = w.Level[k]; bool top = false;
            for (int d = 0; d < 8 && !top; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; if (w.Form[n] == (byte)F.Escarpe && w.Level[n] == lv) top = true;
            }
            if (!top) continue;
            topCells++;
            var pr = PC(k); var b = w.BandsAt(pr.T, pr.S >= 0 ? 1 : -1);
            double lvl = p.altura_llanura_sobre_cauce_m + lv * p.altura_escalon_terraza_m;
            double lit = w.H[k] - Units.Q(ax.ZAt(pr.T) + lvl);
            double atCell = w.H[k] - Units.Q(ax.ZAt(pr.T) + lvl + (Math.Abs(pr.S) - b.STop[lv - 1]) * drainEff);
            if (Math.Abs(lit) > 1) litFail++; if (Math.Abs(atCell) > 1) cellFail++;
            litMax = Math.Max(litMax, Math.Abs(lit)); cellMax = Math.Max(cellMax, Math.Abs(atCell));
        }
        r.Add("CA-05c", litFail == 0, $"top_cells={topCells} literal_fail={litFail} literal_max_mm={F2(litMax / 10)} at_cell_position_fail={cellFail} at_cell_max_mm={F2(cellMax / 10)}");
        r.Metrics["ca05c_literal_max_mm"] = litMax / 10; r.Metrics["ca05c_cell_max_mm"] = cellMax / 10;

        // ---- CA-05d and M7 (steps between meanders) ----
        int surf = 0, steep = 0, steepMedial = 0, noDrain8 = 0, noDrain4 = 0, esc = 0, escNoMin = 0, escOverMax = 0;
        for (int k = 0; k < w.N; k++)
        {
            byte f = w.Form[k]; if ((f != (byte)F.Terraza && f != (byte)F.Escarpe) || Corr(k)) continue;
            byte lv = w.Level[k]; int ci = k % W, cj = k / W; int hk = w.H[k];
            bool isSteep = false, medial = false, d8 = false, d4 = false, escMin = false, escMax = false;
            for (int d = 0; d < 8; d++)
            {
                int i = ci + DI8[d], j = cj + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; double dist = Dist(DI8[d], DJ8[d]); int dh = w.H[n] - hk;
                if (f == (byte)F.Terraza)
                {
                    if (w.Form[n] == (byte)F.Terraza && w.Level[n] == lv && !Corr(n) && Math.Abs(dh) > dist * t2)
                    { isSteep = true; if (Math.Abs(PC(n).T - PC(k).T) > 10) medial = true; }
                    if (-dh >= dist * t03) { d8 = true; if (d < 4) d4 = true; }
                }
                else
                {
                    if (Math.Abs(dh) >= dist * t12) escMin = true;
                    if (w.Form[n] == (byte)F.Escarpe && w.Level[n] == lv && !Corr(n) && Math.Abs(dh) > dist * t20) escMax = true;
                }
            }
            if (f == (byte)F.Terraza) { surf++; if (isSteep) { steep++; if (medial) steepMedial++; } if (!d8) noDrain8++; if (!d4) noDrain4++; }
            else { esc++; if (!escMin) escNoMin++; if (escMax) escOverMax++; }
        }
        r.Add("CA-05d", steep == 0 && noDrain8 == 0 && escNoMin == 0 && escOverMax == 0,
            $"surface_cells={surf} steeper_than_max={steep} (medial_steps={steepMedial}) without_drain_neighbour_8={noDrain8} ({F2(100.0 * noDrain8 / Math.Max(1, surf))}%) with_4={noDrain4} scarp_cells={esc} scarp_without_min={escNoMin} scarp_over_max={escOverMax}");
        r.Metrics["ca05d_steps"] = steep; r.Metrics["ca05d_medial_steps"] = steepMedial; r.Metrics["ca05d_nodrain8_pct"] = 100.0 * noDrain8 / Math.Max(1, surf);

        // ---- CA-05f: net drop of each terrace along perpendiculars ----
        int perps = 0, fEps = 0, fGrid = 0, fStep = 0; double fMax = 0; double expect = p.ancho_terraza_m * t03;
        double gridTol = 1.4142135623730951 * cell * t03;
        for (int i = 0; i < ax.N; i += 5)
            foreach (int side in new[] { 1, -1 })
            {
                var b = w.BandsAt(ax.T[i], side); var (vx, vy) = ax.NormalAt(i);
                for (int k = 0; k < p.niveles_terraza; k++)
                {
                    double sx = ax.X[i] + side * vx * (b.STop[k] + 0.01), sy = ax.Y[i] + side * vy * (b.STop[k] + 0.01);
                    double ix = ax.X[i] + side * vx * (b.SInner[k] - 0.01), iy = ax.Y[i] + side * vy * (b.SInner[k] - 0.01);
                    if (sx < 0 || sy < 0 || ix < 0 || iy < 0 || sx >= S || sy >= S || ix >= S || iy >= S) continue;
                    int a = w.CellAt(sx, sy), c = w.CellAt(ix, iy);
                    if (Corr(a) || Corr(c) || w.Form[a] != (byte)F.Terraza || w.Form[c] != (byte)F.Terraza || w.Level[a] != k + 1 || w.Level[c] != k + 1) continue;
                    perps++;
                    double drop = (w.H[c] - w.H[a]) / (double)Units.PerMetre, dev = Math.Abs(drop - expect);
                    fMax = Math.Max(fMax, dev); if (dev > 1e-4) fEps++; if (dev > gridTol) fGrid++; if (drop >= p.altura_escalon_terraza_m) fStep++;
                }
            }
        r.Add("CA-05f", fGrid == 0 && fStep == 0, $"perpendiculars={perps} expected_m={F2(expect)} max_dev_mm={F2(fMax * 1000)} fail_eps={fEps} fail_grid_tol({F2(gridTol * 1000)}mm)={fGrid} not_below_step={fStep}");
        r.Metrics["ca05f_maxdev_mm"] = fMax * 1000;

        // ---- CA-07 ----
        var charca = new List<int>(); var conn = new List<int>(); for (int k = 0; k < w.N; k++) { if (w.Form[k] == (byte)F.Charca) charca.Add(k); if (w.Form[k] == (byte)F.Conexion) conn.Add(k); }
        bool nbOk = true; foreach (int k in charca) for (int d = 0; d < 8; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                byte fn = w.Form[j * W + i];
                if (!(fn == (byte)F.Charca || fn == (byte)F.Conexion || fn == (byte)F.Cauce || fn == (byte)F.Lecho || fn == (byte)F.Llanura || (fn == (byte)F.Escarpe && w.Level[j * W + i] == 1))) nbOk = false;
            }
        double dch = Math.Sqrt(Dist2(w, w.CharcaNearestCell, w.StartCell)) * cell;
        r.Add("CA-07a", charca.Count > 0 && nbOk && dch <= p.distancia_charca_inicio_max_m, $"cells={charca.Count} neighbours_ok={nbOk} dist_m={F2(dch)}");
        int zf = Units.Q(w.Conexion.Zr[0]); int minCh = charca.Count > 0 ? charca.Min(k => w.H[k]) : 0;
        bool connOk = conn.Count > 0 && conn.All(k => w.H[k] <= zf); // connection bottom = channel bed at the junction (cells may be lower only where the charca walls cut them)
        r.Add("CA-07b", charca.Count > 0 && Math.Abs(minCh - (zf - Units.Q(p.profundidad_charca_m))) <= 1 && connOk, $"bottom_dev_u={minCh - (zf - Units.Q(p.profundidad_charca_m))} connection_cells={conn.Count} connection_ok={connOk}");
        int mTouch = 0, mRim = 0;
        foreach (var m in w.Meanders)
        {
            int rimMin = int.MaxValue; int bank = Units.Q(w.Ax.ZAt(m.Tc) + p.profundidad_cauce_m);
            for (int k = w.CellAt(m.MinX, m.MinY); k < w.N; k++)
            {
                int i0 = k % W, j0 = k / W; double x = (i0 + 0.5) * cell, y = (j0 + 0.5) * cell;
                if (y > m.MaxY) break; if (x < m.MinX || x > m.MaxX) continue;
                if (w.Form[k] != (byte)F.Meandro) continue;
                for (int d = 0; d < 8; d++)
                {
                    int i = i0 + DI8[d], j = j0 + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                    int n = j * W + i; if (w.Form[n] == (byte)F.Cauce) mTouch++;
                    if (w.Form[n] != (byte)F.Meandro) rimMin = Math.Min(rimMin, w.H[n]);
                }
            }
            if (rimMin < bank - 1) mRim++;
        }
        r.Add("CA-07c", w.Meanders.Count == p.meandros_abandonados && mTouch == 0 && mRim == 0, $"meanders={w.Meanders.Count}/{p.meandros_abandonados} touching_cauce={mTouch} rim_below_bank={mRim}");

        // ---- CA-08 ----
        var st = w.Outcrops.FirstOrDefault(o => o.Start);
        double dO = st == null ? 1e9 : st.Cells.Min(k => Math.Sqrt(Dist2(w, k, w.StartCell))) * cell;
        r.Add("CA-08a", st != null && st.VolumeCm3 >= (long)(p.volumen_afloramiento_inicio_min_m3 * 1e6) && dO <= p.distancia_afloramiento_inicio_max_m, $"volume_m3={F2((st?.VolumeCm3 ?? 0) / 1e6)} dist_m={F2(dO)}");
        int vBad = w.Outcrops.Count(o => !o.Start && (o.VolumeCm3 < p.volumen_afloramiento_min_m3 * 1e6 || o.VolumeCm3 > p.volumen_afloramiento_max_m3 * 1e6));
        r.Add("CA-08b", w.Outcrops.Count == w.OutcropTarget && vBad == 0, $"count={w.Outcrops.Count}/{w.OutcropTarget} volume_out_of_range={vBad}");

        // ---- CA-09, CA-10 ----
        var rel = new List<int>(); for (int k = 0; k < w.N; k++) if ((w.Flags[k] & (byte)Fl.Rellano) != 0) rel.Add(k);
        bool relSlope = true; int relNoDrain = 0, relNoDrain4 = 0;
        foreach (int k in rel)
        {
            bool d8 = false, d4 = false;
            for (int d = 0; d < 8; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; double dist = Dist(DI8[d], DJ8[d]); int dh = w.H[n] - w.H[k];
                if ((w.Flags[n] & (byte)Fl.Rellano) != 0 && Math.Abs(dh) > dist * t3) relSlope = false;
                if (-dh >= dist * t03) { d8 = true; if (d < 4) d4 = true; }
            }
            if (!d8) relNoDrain++; if (!d4) relNoDrain4++;
        }
        double rr = (p.radio_inicio_llano_m + p.ancho_fundido_remate_m) / cell; int notT1 = 0; int si = w.StartCell % W, sj = w.StartCell / W;
        for (int j = sj - (int)rr - 1; j <= sj + (int)rr + 1; j++) for (int i = si - (int)rr - 1; i <= si + (int)rr + 1; i++)
            {
                if ((i - si) * (i - si) + (j - sj) * (j - sj) > rr * rr || (uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int k = j * W + i; if (!(w.Form[k] == (byte)F.Terraza && w.Level[k] == 1)) notT1++;
            }
        r.Add("CA-09a", relSlope && relNoDrain == 0 && notT1 == 0, $"cells={rel.Count} slope_ok={relSlope} without_drain_neighbour_8={relNoDrain} with_4={relNoDrain4} fundido_cells_not_terrace1={notT1}");
        double dc = Math.Sqrt((w.StartX - C) * (w.StartX - C) + (w.StartY - C) * (w.StartY - C));
        r.Add("CA-09b", dc <= p.distancia_inicio_centro_max_m, $"dist_m={F2(dc)}");
        var ps = ProjCell(w, w.StartCell); int relMin = rel.Min(k => w.H[k]);
        int need = Units.Q(ax.ZAt(ps.T)) + Units.Q(p.altura_terraza_inicio_min_m);
        r.Add("CA-10a", relMin >= need - 1, $"margin_m={F2((relMin - Units.Q(ax.ZAt(ps.T))) / 1e4)}");

        // ---- CA-11 (arranque, leña, nopalera) ----
        r.Add("CA-11-lena", w.LenaM3 >= w.LenaObjetivoM3 - 1e-9 && w.MaderaM3 >= p.madera_arranque_min_m3 && w.ArranqueCount <= p.plantas_arranque_max, $"plants={w.ArranqueCount} lena={F2(w.LenaM3)}/{F2(w.LenaObjetivoM3)} madera={F2(w.MaderaM3)}");
        r.Add("CA-11-nopalera", w.NopalCount >= p.nopalera_plantas_min && w.NopalCount <= p.nopalera_plantas_max, $"nopales={w.NopalCount} radius_m={F2(w.NopalRadiusM)} in_rellano_pct={F2(w.NopalInRellanoPct)}");

        // ---- CA-12e (no depression outside the planned ones), CA-12f (earth slopes) ----
        int pits = CountDepressions(w);
        r.Add("CA-12e", pits == 0, $"depression_cells={pits}");
        double th4 = cell * t20 * Units.PerMetre, th8 = th4 * 1.4142135623730951; int steepEarth = 0;
        for (int k = 0; k < w.N; k++)
        {
            if (!Earth(w, k)) continue;
            for (int d = 0; d < 8; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; if (!Earth(w, n)) continue;
                if (Math.Abs(w.H[n] - w.H[k]) > (d < 4 ? th4 : th8)) { steepEarth++; break; }
            }
        }
        r.Add("CA-12f", steepEarth == 0, $"earth_cells_over_max={steepEarth}");

        // ---- CA-19 with S-ne ----
        if (w.WaterDepth.Length == w.N)
        {
            int vis = Units.Q(p.profundidad_visible_min_m);
            int dryC = cauce.Count(k => w.WaterDepth[k] < vis), dryP = charca.Count(k => w.WaterDepth[k] < vis);
            r.Add("CA-19a", dryC == 0, $"cauce_cells_below_visible={dryC}");
            r.Add("CA-19b", dryP == 0, $"charca_cells_below_visible={dryP}");
        }
        r.Add("remate-piezas", w.PieceRaiseViolations == 0, $"piece_cells_in_depressions={w.PieceRaiseViolations}");
        Tolerancias.Run(w, r);
        return r;
    }

    static bool Earth(World w, int k) => (w.Flags[k] & (byte)Fl.Roca) == 0 && w.Form[k] != (byte)F.Meseta && w.Form[k] != (byte)F.Aflor;

    static long Dist2(World w, int a, int b) { long dx = a % w.W - b % w.W, dy = a / w.W - b / w.W; return dx * dx + dy * dy; }

    /// <summary>Plain priority-flood (ε = 0) from the planned outlets: cells whose filled level exceeds their height are depressions.</summary>
    public static int CountDepressions(World w, bool excludePieces = false)
    {
        int W = w.W, N = w.N; var closed = new bool[N]; var open = new PriorityQueue<int, long>(); var pit = new Queue<(int, int)>(); int count = 0;
        for (int k = 0; k < N; k++) { byte f = w.Form[k]; if (f == (byte)F.Cauce || f == (byte)F.Conexion || f == (byte)F.Charca || f == (byte)F.Meandro) { closed[k] = true; open.Enqueue(k, ((long)w.H[k] << 25) | (uint)k); } }
        while (open.Count > 0 || pit.Count > 0)
        {
            int c, lvl; if (pit.Count > 0) (c, lvl) = pit.Dequeue(); else { c = open.Dequeue(); lvl = w.H[c]; }
            for (int d = 0; d < 8; d++)
            {
                int i = c % W + DI8[d], j = c / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; if (closed[n]) continue; closed[n] = true;
                if (w.H[n] < lvl) { if (!excludePieces || (w.Flags[n] & (byte)Fl.Pieza) == 0) count++; pit.Enqueue((n, lvl)); } else open.Enqueue(n, ((long)w.H[n] << 25) | (uint)n);
            }
        }
        return count;
    }
}
