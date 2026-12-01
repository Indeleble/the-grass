// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1b ¿qué tolerancias de rejilla de 2 m hacen compatibles CA-05c, CA-05d, CA-05f y CA-09a? / Fecha: 2026-12-01
// Grid tolerances measured on the same terrain (criteria, not generators). Slopes compared with precomputed tangents (ADR-0004).
//   Drain neighbour (CA-05d, CA-09a): T0 literal 8-neighbours; T1 any cell within 3 cells; T2 angular tolerance of the
//   8-neighbourhood (tan 0.3° × cos 22.5°); T3 Horn 3×3 gradient ≥ 0.99 × tan 0.3° plus a strictly lower 8-neighbour (D8 outlet);
//   T4 window of k = 3 cells with the angular tolerance of T2 (finer directions, longer baseline).
//   Net drop (CA-05f): F-e literal ε; F-g grid tolerance √2·cell·tan; F-c compared with the profile at the two cell centres.
//   Scarp-top height (CA-05c): C-e literal ε; C-g ε + √2·cell·tan; C-c profile at the cell centre; (b) also C-ch: on the channel.
namespace Gen;

public static class Tolerancias
{
    static readonly int[] DI8 = { 1, -1, 0, 0, 1, 1, -1, -1 }, DJ8 = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static string F2(double v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

    public static List<string> Dbg2 = new();
    public static void Run(World w, CheckResult r)
    {
        Dbg2.Clear();
        var p = w.Pm; var ax = w.Ax; int W = w.W; double cell = World.Cell, S = p.tamano_mapa_m;
        double t03 = DetMath.TanDeg(p.pendiente_drenaje_min_grados), t2 = DetMath.TanDeg(p.pendiente_terraza_max_grados);
        double t12 = DetMath.TanDeg(p.pendiente_escarpe_min_grados), t20 = DetMath.TanDeg(p.pendiente_natural_max_grados), t3 = DetMath.TanDeg(p.pendiente_inicio_max_grados);
        double cos225 = 0.92387953251128674; // cos(22.5°), precomputed constant of the 8-neighbourhood
        double U = Units.PerMetre;
        bool Corr(int k) => (w.Flags[k] & (byte)Fl.Corregida) != 0;
        double D(int di, int dj) => Math.Sqrt(di * di + dj * dj) * cell * U;

        // drain-neighbour variants for one cell
        (bool t0, bool t1, bool t2v, bool t3v, bool t4v) Drain(int k)
        {
            int ci = k % W, cj = k / W, hk = w.H[k]; bool b0 = false, b2 = false, lower = false;
            for (int d = 0; d < 8; d++)
            {
                int i = ci + DI8[d], j = cj + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; double dist = D(DI8[d], DJ8[d]); int dh = hk - w.H[n];
                if (dh >= dist * t03) b0 = true; if (dh >= dist * t03 * cos225) b2 = true; if (dh > 0) lower = true;
            }
            bool b1 = b0, b4 = b2;
            for (int dj = -3; dj <= 3 && !(b1 && b4); dj++) for (int di = -3; di <= 3 && !(b1 && b4); di++)
                {
                    if (di == 0 && dj == 0 || di * di + dj * dj > 9) continue;
                    int i = ci + di, j = cj + dj; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                    int drop = hk - w.H[j * W + i]; double dd = D(di, dj);
                    if (drop >= dd * t03) b1 = true; if (drop >= dd * t03 * cos225) b4 = true;
                }
            bool b3 = false;
            if (lower && ci > 0 && cj > 0 && ci < W - 1 && cj < W - 1)
            {
                int H(int di, int dj) => w.H[(cj + dj) * W + ci + di];
                double gx = ((H(1, -1) + 2.0 * H(1, 0) + H(1, 1)) - (H(-1, -1) + 2.0 * H(-1, 0) + H(-1, 1))) / (8 * cell * U);
                double gy = ((H(-1, 1) + 2.0 * H(0, 1) + H(1, 1)) - (H(-1, -1) + 2.0 * H(0, -1) + H(1, -1))) / (8 * cell * U);
                double thr = 0.99 * t03; b3 = gx * gx + gy * gy >= thr * thr;
            }
            return (b0, b1, b2, b3, b4);
        }

        // ---- CA-05d (all parts) with T0..T3 ----
        int surf = 0, steep = 0, escNoMin = 0, escOverMax = 0; var nd = new int[5];
        for (int k = 0; k < w.N; k++)
        {
            byte f = w.Form[k]; if ((f != (byte)F.Terraza && f != (byte)F.Escarpe) || Corr(k)) continue;
            byte lv = w.Level[k]; int ci = k % W, cj = k / W, hk = w.H[k];
            if (f == (byte)F.Terraza)
            {
                surf++; bool st = false;
                for (int d = 0; d < 8; d++)
                {
                    int i = ci + DI8[d], j = cj + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                    int n = j * W + i; if (w.Form[n] == (byte)F.Terraza && w.Level[n] == lv && !Corr(n) && Math.Abs(w.H[n] - hk) > D(DI8[d], DJ8[d]) * t2) st = true;
                }
                if (st) steep++;
                var (a0, a1, a2, a3, a4) = Drain(k); if (!a0) nd[0]++; if (!a1) nd[1]++; if (!a2) nd[2]++; if (!a3) nd[3]++; if (!a4) nd[4]++;
                if (!a2 && Dbg2.Count < 12) { var pr = Checks.ProjCell(w, k); var bb = w.BandsAt(pr.T, pr.S >= 0 ? 1 : -1); int best = int.MinValue; for (int d = 0; d < 8; d++) { int i = ci + DI8[d], j = cj + DJ8[d]; if ((uint)i < (uint)W && (uint)j < (uint)W) best = Math.Max(best, hk - w.H[j * W + i]); } Dbg2.Add($"({ci},{cj}) lv={lv} s={F2(Math.Abs(pr.S))} t={F2(pr.T)} stop={F2(bb.STop[lv - 1])} sin={F2(bb.SInner[lv - 1])} best_drop_u={best} flags={w.Flags[k]}"); }
            }
            else
            {
                bool mn = false, mx = false;
                for (int d = 0; d < 8; d++)
                {
                    int i = ci + DI8[d], j = cj + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                    int n = j * W + i, dh = Math.Abs(w.H[n] - hk); double dist = D(DI8[d], DJ8[d]);
                    if (dh >= dist * t12) mn = true;
                    if (w.Form[n] == (byte)F.Escarpe && w.Level[n] == lv && !Corr(n) && dh > dist * t20) mx = true;
                }
                if (!mn) escNoMin++; if (mx) escOverMax++;
            }
        }
        bool rest05d = steep == 0 && escNoMin == 0 && escOverMax == 0;
        var ok05d = new bool[5];
        for (int v = 0; v < 5; v++) { ok05d[v] = rest05d && nd[v] == 0; r.Add($"TOL-05d-T{v}", ok05d[v], $"surface={surf} no_drain={nd[v]} ({F2(100.0 * nd[v] / Math.Max(1, surf))}%) rest_ok={rest05d}" + (v == 2 && Environment.GetEnvironmentVariable("SP1B_DBG") == "1" ? " " + string.Join(" ; ", Dbg2) : "")); r.Metrics[$"tol05d_T{v}_pct"] = 100.0 * nd[v] / Math.Max(1, surf); }

        // ---- CA-09a with T0..T3 ----
        bool relSlope = true; var rnd = new int[5]; int rel = 0;
        for (int k = 0; k < w.N; k++)
        {
            if ((w.Flags[k] & (byte)Fl.Rellano) == 0) continue; rel++;
            for (int d = 0; d < 8; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; if ((w.Flags[n] & (byte)Fl.Rellano) != 0 && Math.Abs(w.H[n] - w.H[k]) > D(DI8[d], DJ8[d]) * t3) relSlope = false;
            }
            var (a0, a1, a2, a3, a4) = Drain(k); if (!a0) rnd[0]++; if (!a1) rnd[1]++; if (!a2) rnd[2]++; if (!a3) rnd[3]++; if (!a4) rnd[4]++;
        }
        double rr = (p.radio_inicio_llano_m + p.ancho_fundido_remate_m) / cell; int notT1 = 0; int si = w.StartCell % W, sj = w.StartCell / W;
        for (int j = sj - (int)rr - 1; j <= sj + (int)rr + 1; j++) for (int i = si - (int)rr - 1; i <= si + (int)rr + 1; i++)
            {
                if ((i - si) * (i - si) + (j - sj) * (j - sj) > rr * rr || (uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int k = j * W + i; if (!(w.Form[k] == (byte)F.Terraza && w.Level[k] == 1)) notT1++;
            }
        var ok09 = new bool[5];
        for (int v = 0; v < 5; v++) { ok09[v] = relSlope && notT1 == 0 && rnd[v] == 0; r.Add($"TOL-09a-T{v}", ok09[v], $"cells={rel} no_drain={rnd[v]} slope_ok={relSlope} not_t1={notT1}"); }

        // ---- CA-05f: F-e, F-g, F-c ----
        double expect = p.ancho_terraza_m * t03, gridTol = 1.4142135623730951 * cell * t03, drainEff = t03 * p.tec_factor_caida_terraza;
        int perps = 0, fe = 0, fg = 0, fc = 0, fStep = 0; double maxC = 0;
        double Exp(int k, int lv)
        {
            var pr = Checks.ProjCell(w, k); var b = w.BandsAt(pr.T, pr.S >= 0 ? 1 : -1);
            return ax.ZAt(pr.T) + p.altura_llanura_sobre_cauce_m + lv * p.altura_escalon_terraza_m + (Math.Abs(pr.S) - b.STop[lv - 1]) * t03; // the specification's drop, not the generator's (× factor)
        }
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
                    double drop = (w.H[c] - w.H[a]) / U, dev = Math.Abs(drop - expect);
                    double devC = Math.Abs((w.H[c] - w.H[a]) - (Units.Q(Exp(c, k + 1)) - Units.Q(Exp(a, k + 1))));
                    maxC = Math.Max(maxC, devC / 10);
                    if (dev > 1e-4) fe++; if (dev > gridTol) fg++; if (devC > 2) fc++; if (drop >= p.altura_escalon_terraza_m) fStep++;
                }
            }
        bool okFe = fe == 0 && fStep == 0, okFg = fg == 0 && fStep == 0, okFc = fc == 0 && fStep == 0;
        r.Add("TOL-05f-Fe", okFe, $"perps={perps} fail={fe}"); r.Add("TOL-05f-Fg", okFg, $"fail={fg}"); r.Add("TOL-05f-Fc", okFc, $"fail={fc} max_dev_mm={F2(maxC)}");

        // ---- CA-05c: C-e, C-g, C-c and, with a channel, C-ch (nearest channel point) ----
        int top = 0, ce = 0, cg = 0, cc = 0, che = 0, chg = 0; double chMax = 0;
        double gTolU = gridTol * U + 1;
        for (int k = 0; k < w.N; k++)
        {
            if (w.Form[k] != (byte)F.Terraza || Corr(k)) continue;
            byte lv = w.Level[k]; bool isTop = false;
            for (int d = 0; d < 8 && !isTop; d++)
            {
                int i = k % W + DI8[d], j = k / W + DJ8[d]; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int n = j * W + i; if (w.Form[n] == (byte)F.Escarpe && w.Level[n] == lv) isTop = true;
            }
            if (!isTop) continue; top++;
            var pr = Checks.ProjCell(w, k);
            double lvl = p.altura_llanura_sobre_cauce_m + lv * p.altura_escalon_terraza_m;
            int lit = w.H[k] - Units.Q(ax.ZAt(pr.T) + lvl), atC = w.H[k] - Units.Q(Exp(k, lv));
            if (Math.Abs(lit) > 1) ce++; if (Math.Abs(lit) > gTolU) cg++; if (Math.Abs(atC) > 1) cc++;
            if (w.Ch != null)
            {
                var pc = w.Ch.ProjectBrute((k % W + 0.5) * cell, (k / W + 0.5) * cell);
                int litCh = w.H[k] - Units.Q(w.Ch.ZAt(pc.T) + lvl);
                if (Math.Abs(litCh) > 1) che++; if (Math.Abs(litCh) > gTolU) chg++; chMax = Math.Max(chMax, Math.Abs(litCh) / 10.0);
            }
        }
        bool okCe = ce == 0, okCg = cg == 0, okCc = cc == 0;
        r.Add("TOL-05c-Ce", okCe, $"top={top} fail={ce}"); r.Add("TOL-05c-Cg", okCg, $"fail={cg}"); r.Add("TOL-05c-Cc", okCc, $"fail={cc}");
        if (w.Ch != null) { r.Add("TOL-05c-Cch-e", che == 0, $"fail={che} max_mm={F2(chMax)}"); r.Add("TOL-05c-Cch-g", chg == 0, $"fail={chg}"); r.Metrics["tol05c_ch_max_mm"] = chMax; }

        // ---- the four at once ----
        void Combo(string name, int t, bool f05, bool c05) => r.Add("TOL-ALL-" + name, ok05d[t] && ok09[t] && f05 && c05, "");
        Combo("T0-Fe-Ce", 0, okFe, okCe);
        Combo("T1-Fg-Cg", 1, okFg, okCg);
        Combo("T2-Fg-Cg", 2, okFg, okCg);
        Combo("T2-Fc-Cc", 2, okFc, okCc);
        Combo("T3-Fg-Cg", 3, okFg, okCg);
        Combo("T3-Fc-Cc", 3, okFc, okCc);
        Combo("T4-Fg-Cg", 4, okFg, okCg);
        Combo("T4-Fc-Cc", 4, okFc, okCc);
    }
}
