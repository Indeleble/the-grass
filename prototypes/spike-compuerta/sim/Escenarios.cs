// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) canales de cara y obras hidráulicas en el solver / Fecha: 2026-12-03
// Scenarios P1 (diagonal line), P2 (conduit under a wall), P3 (gate) and the determinism runs (M18). Each builder returns a Caso that
// the Godot bench can rebuild to run the GPU kernel with the same substep counts.
using System.Diagnostics;

namespace Canales;

public sealed class Caso
{
    public string Name = ""; public Geo G = null!; public int[] V0 = []; public double Q; public int Steps;
    public bool PlannerMinLength;
    public bool PlannerChannelAware; // S-7b option SCp
    public Action<Caso, int>? BeforeStep; // ChannelEdits at a step boundary (gate)
    public Action<CanalWater>? AfterSub; // S-7e: fixed-level pond (Dirichlet boundary), after every substep
    public Func<Geo, int, bool> CountsEast = (_, _) => false; // control column (E faces) for the discharge
    public HashSet<int> Canal = new();
}

public static class Escenarios
{
    // ------------------------------------------------------------------ P1: straight line at 45° (1,1) or 1:2 (2,1)
    public sealed record LineSpec(int Ax, int Ay, float W, double Q, string Opt);

    public static Caso Linea(Cfg c, LineSpec s)
    {
        var a = c.linea; bool reference = s.Opt == "ref";
        float cell2 = a.celda_m, cell = reference ? a.celda_ref_m : cell2;
        int y0c = (int)(a.margen_m / cell2);
        double dl = Math.Sqrt(s.Ax * s.Ax + s.Ay * s.Ay);
        int K = (int)Math.Round(a.largo_m / (cell2 * dl));
        int x1 = s.Ax * K, y1 = y0c + s.Ay * K;
        int nx2 = x1 + 1, ny2 = y1 + y0c + 1;
        int f = (int)Math.Round(cell2 / cell), nx = nx2 * f, ny = ny2 * f;
        double ox = cell2 / 2.0, oy = y0c * cell2 + cell2 / 2.0, dxu = s.Ax / dl, dyu = s.Ay / dl, Lc = K * cell2 * dl;
        double T(double px, double py) => (px - ox) * dxu + (py - oy) * dyu;
        double S(double px, double py) => -(px - ox) * dyu + (py - oy) * dxu; // > 0: field side (falls)
        float Ground(double px, double py) => (float)(-a.pendiente_acequia * T(px, py) - a.pendiente_campo * S(px, py));
        var z = new float[nx * ny];
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) z[y * nx + x] = Ground((x + 0.5) * cell, (y + 0.5) * cell);
        var cs = new Caso { Name = $"{s.Opt}-{s.Ax}x{s.Ay}-w{s.W}", Q = s.Q, Steps = (int)Math.Round(a.horas * 3600 / c.agua.paso_mundo_s) };
        Geo g;
        if (reference)
        {
            double cosA = Math.Abs(dxu), sinA = Math.Abs(dyu), wEff = Math.Max(s.W, cell * (cosA + sinA));
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
            {
                double px = (x + 0.5) * cell, py = (y + 0.5) * cell, ss = S(px, py), t = T(px, py);
                if (ss >= -wEff / 2 && ss < wEff / 2 && t >= -cell && t <= Lc + cell) { z[y * nx + x] -= a.profundidad_zanja_m; cs.Canal.Add(y * nx + x); }
            }
            g = new Geo(nx, ny, cell, z);
            foreach (int i in cs.Canal) { double t = T((i % nx + 0.5) * cell, (i / nx + 0.5) * cell); if (t < 1.0) g.Inlet[i] = true; if (t > Lc - 1.0) g.Sink[i] = true; }
        }
        else
        {
            g = new Geo(nx, ny, cell, z);
            bool diag = s.Opt.StartsWith('D');
            var chain = Trazado.Chain(0, y0c, x1, y1, diag, nx);
            double nominal = 0; var links = new List<(int owner, int d, double tm)>();
            for (int k = 0; k + 1 < chain.Count; k++)
            {
                var (owner, d) = Trazado.LinkOf(chain[k], chain[k + 1], nx);
                nominal += Geo.DefaultLength(cell, d);
                double mx = (chain[k].x + chain[k + 1].x + 1) * cell / 2.0, my = (chain[k].y + chain[k + 1].y + 1) * cell / 2.0;
                links.Add((owner, d, T(mx, my)));
            }
            float corr = s.Opt is "SC" or "SC*" or "SCp" or "DC" ? (float)(Lc / nominal) : 1f;
            foreach (var (owner, d, tm) in links)
                g.SetChannel(owner, d, s.W, (float)(-a.pendiente_acequia * tm) - a.profundidad_zanja_m, Geo.DefaultLength(cell, d) * corr);
            foreach (var p in chain) cs.Canal.Add(p.y * nx + p.x);
            g.Inlet[chain[0].y * nx + chain[0].x] = true; g.Sink[chain[^1].y * nx + chain[^1].x] = true;
            cs.PlannerMinLength = s.Opt == "SC*";
            cs.PlannerChannelAware = s.Opt == "SCp";
        }
        g.Derive(); cs.G = g; cs.V0 = new int[g.N];
        return cs;
    }

    public static bool SinRef;
    public static string[] Opts = ["S", "SC", "SC*", "D", "DC"]; // S-7b: --opts SC,SC*,SCp
    public static void RunLinea(Cfg c, Log log, int threads)
    {
        var a = c.linea;
        log.Line($"LINEA largo={a.largo_m} m, acequia slope {a.pendiente_acequia}, field slope {a.pendiente_campo}, trench {a.profundidad_zanja_m} m, {a.horas} h, controls t={string.Join('/', a.controles_m)} m (|s| <= {a.banda_control_m} m), alpha={c.agua.alfa_cfl} R={c.agua.retardo_r}");
        foreach (var (ax, ay) in new[] { (1, 1), (2, 1) })
            for (int wi = 0; wi < a.anchos_m.Length; wi++)
            {
                float w = a.anchos_m[wi]; double q = a.caudales_m3s[wi];
                log.Line($"== line {ax}:{ay} (angle {Log.F(Math.Atan2(ay, ax) * 180 / Math.PI, "0.0")} deg), width {w} m, inflow {q} m3/s");
                Res? rf = null;
                if (!SinRef) { var cr = Linea(c, new LineSpec(1, 0, w, q, "ref")); rf = RunLine(c, cr, threads, true, 0f); Report(log, "ref (0.5 m, R=1, same canal aligned with the grid)", rf, null, q, a); }
                foreach (var (load, floor) in new[] { ("aislada", 0f), ("con-rio", a.h_rio_m) })
                    foreach (var opt in Opts)
                    {
                        if (opt == "DC" && ax == ay) continue; // DC == D at 45°
                        var cs = Linea(c, new LineSpec(ax, ay, w, q, opt));
                        var r = RunLine(c, cs, threads, false, floor);
                        Report(log, $"{opt} [{load}]", r, rf, q, a);
                    }
            }
    }

    public sealed class Res
    {
        public double[][] Qc = []; public double Field, Stored, Ms; public long Imb, Neg, CapHits, Substeps; public float CMaxC, CMaxS, CMaxSlot;
        public ulong Hash, HashV; public List<int> N = new(); public int SignFlips;
        public float WarmC, WarmS; public long WarmCap; // values during the first 2R steps (start-up with the lagged summary)
        public string CourantText => $"courant_max all ch={Log.F(Math.Max(WarmC, CMaxC), "0.00")} surf={Log.F(Math.Max(WarmS, CMaxS), "0.00")} after_2R ch={Log.F(CMaxC, "0.00")} surf={Log.F(CMaxS, "0.00")} cap_hits first_2R={WarmCap} after={CapHits}";
    }

    /// <summary>At step 2R the diagnostics so far are kept as the start-up values and reset (the rest is the regime).</summary>
    private static void SplitWarm(Res r, CanalWater m, int s, AguaP p)
    {
        if (s != 2 * p.retardo_r) return;
        r.WarmC = m.MaxCourantChannel; r.WarmS = m.MaxCourantSurface; r.WarmCap = m.CapHits;
        m.MaxCourantChannel = 0; m.MaxCourantSurface = 0; m.CapHits = 0;
    }

    private static Res RunLine(Cfg c, Caso cs, int threads, bool reference, float floor)
    {
        var a = c.linea; var g = cs.G; var p = c.agua;
        if (reference) { p = System.Text.Json.JsonSerializer.Deserialize<AguaP>(System.Text.Json.JsonSerializer.Serialize(c.agua))!; p.retardo_r = 1; } // the reference plans with the previous step (as P4)
        var m = new CanalWater(g, p, cs.V0) { Threads = threads, PlannerUsesMinLength = cs.PlannerMinLength, PlannerChannelAware = cs.PlannerChannelAware, PlannerFloorH = floor };
        // control columns: E faces at the column boundary and SE links crossing it, within |s| <= band
        int nc = a.controles_m.Length; var cols = new int[nc];
        double dl = Math.Sqrt(2), ox = a.celda_m / 2.0; // ox is the same for every resolution (x origin = centre of the first 2 m cell)
        var r = new Res { Qc = Enumerable.Range(0, nc).Select(_ => new double[cs.Steps]).ToArray() };
        var lineCells = cs.Canal; // band test done with the canal cells' rows: count every row whose cell at the column is within band
        int[][] rows = new int[nc][];
        for (int k = 0; k < nc; k++)
        {
            // column where the line crosses x = ox + t·cos: the boundary between cells b-1 and b
            var geoLine = LineGeom(c, cs);
            double xm = ox + a.controles_m[k] * geoLine.cos, ym = geoLine.oy + a.controles_m[k] * geoLine.sin;
            int b = (int)Math.Round(xm / g.Dx); cols[k] = b;
            var rr = new List<int>();
            for (int y = 0; y < g.Ny; y++) if (Math.Abs((y + 0.5) * g.Dx - ym) * geoLine.cos <= a.banda_control_m) rr.Add(y);
            rows[k] = rr.ToArray();
        }
        long[] acc = new long[nc];
        m.AfterSubstep = _ =>
        {
            for (int k = 0; k < nc; k++)
            {
                int b = cols[k];
                foreach (int y in rows[k]) { int i = y * g.Nx + b - 1; acc[k] += m.MoveOf(0, i) + m.MoveOf(2, i); }
            }
        };
        double carry = 0; var ms = new List<double>();
        for (int s = 0; s < cs.Steps; s++)
        {
            Array.Clear(acc); SplitWarm(r, m, s, p);
            int n = m.PlanSubsteps(); var u = CanalWater.InflowUnits(ref carry, cs.Q, n, p.paso_mundo_s, p.UnitM3);
            var t0 = Stopwatch.GetTimestamp(); m.Advance(n, u); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            for (int k = 0; k < nc; k++) r.Qc[k][s] = acc[k] * p.UnitM3 / p.paso_mundo_s;
        }
        double field = 0;
        if (reference) { float depth = a.profundidad_zanja_m; for (int i = 0; i < g.N; i++) { float ground = g.Z[i] + (cs.Canal.Contains(i) ? depth : 0f); field += Math.Max(0, m.Eta(i, m.V[i]) - ground) * g.Dx * g.Dx; } }
        else for (int i = 0; i < g.N; i++) field += m.AboveGround(i);
        Fill(r, m, ms, p); r.Field = field;
        return r;
    }

    private static (double cos, double sin, double oy) LineGeom(Cfg c, Caso cs)
    {
        // parse the direction from the case name "<opt>-<ax>x<ay>-w<w>"
        var parts = cs.Name.Split('-'); var d = parts[1].Split('x'); int ax = int.Parse(d[0]), ay = int.Parse(d[1]);
        double dl = Math.Sqrt(ax * ax + ay * ay); int y0c = (int)(c.linea.margen_m / c.linea.celda_m);
        return (ax / dl, ay / dl, y0c * c.linea.celda_m + c.linea.celda_m / 2.0);
    }

    private static void Fill(Res r, CanalWater m, List<double> ms, AguaP p)
    {
        r.Stored = m.Stored() * p.UnitM3; r.Ms = Median(ms); r.Imb = m.Imbalance(); r.Neg = m.Negatives; r.CapHits = m.CapHits; r.Substeps = m.Substeps;
        r.CMaxC = m.MaxCourantChannel; r.CMaxS = m.MaxCourantSurface; r.CMaxSlot = m.MaxCourantSlot; r.Hash = m.Hash(); r.HashV = m.HashV(); r.N = m.NHistory; r.SignFlips = m.SignFlips;
    }

    public static double Median(List<double> v) { var s = v.OrderBy(x => x).ToArray(); return s.Length == 0 ? 0 : s[s.Length / 2]; }

    private static void Report(Log log, string name, Res r, Res? rf, double q, LineaP a)
    {
        var parts = new List<string>();
        for (int k = 0; k < r.Qc.Length; k++)
        {
            var s = r.Qc[k]; double steady = s.Skip(s.Length - 10).Average(); int t50 = Array.FindIndex(s, v => v >= 0.5 * q);
            string cmp = "";
            if (rf != null)
            {
                var sr = rf.Qc[k]; double steadyR = sr.Skip(sr.Length - 10).Average(); int t50R = Array.FindIndex(sr, v => v >= 0.5 * q);
                cmp = $" err={Log.F(100 * (steady - steadyR) / steadyR, "0.0")}% t50_diff_min={(t50 < 0 || t50R < 0 ? "n/a" : Log.F(t50 - t50R, "0"))}" + (t50R > 0 && t50 >= 0 ? $" ({Log.F(100.0 * (t50 - t50R) / t50R, "0")}%)" : "");
            }
            parts.Add($"t={a.controles_m[k]}: steady={Log.F(steady, "0.0000")} m3/s ({Log.F(100 * steady / q, "0.0")}% of inflow) t50_min={(t50 < 0 ? "never" : t50.ToString())}{cmp}");
        }
        string st = rf == null ? "" : $" ({Log.F(100 * (r.Stored - rf.Stored) / rf.Stored, "0.0")}% vs ref)";
        log.Line($"LINEA {name}: {string.Join(" | ", parts)} | stored_m3={Log.F(r.Stored, "0.0")}{st} field_m3={Log.F(r.Field, "0.00")} {r.CourantText} negatives={r.Neg} substeps_total={r.Substeps} substeps_last={r.N[^1]} ms_per_step={Log.F(r.Ms, "0.0")} imbalance_units={r.Imb} hash={r.Hash:x16}");
    }

    // ------------------------------------------------------------------ P2: conduit under a wall
    public static Caso Conducto(Cfg c, string opt, float slotFrac)
    {
        var a = c.conducto; int side = a.lado_embalse_celdas, wallX = side, nx = side + 1 + a.largo_aguas_abajo_celdas, ny = side, row = side / 2;
        float cell = 2f; var z = new float[nx * ny];
        float ZDown(int x) => a.cota_aguas_abajo_m - a.pendiente_aguas_abajo * (x - wallX - 1) * cell;
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) z[y * nx + x] = x < wallX ? 0f : x == wallX ? a.altura_muro_m : ZDown(x);
        var g = new Geo(nx, ny, cell, z) { SlotFrac = slotFrac };
        float hcond = opt == "C2" ? a.altura_conducto_m : float.PositiveInfinity;
        if (opt.StartsWith("C3")) g.SetChannel(row * nx + wallX - 1, 4, a.ancho_m, 0f, 0f, a.altura_conducto_m, opt.StartsWith("C3K") ? a.perdida_k : 0f); // one link over the wall cell
        if (opt == "C3KF") g.Free[4][row * nx + wallX - 1] = true; // (C3 variants never carve the wall cell)
        if (opt is "C1" or "C2") { g.SetChannel(row * nx + wallX - 1, 0, a.ancho_m, 0f, 0f, hcond); g.SetChannel(row * nx + wallX, 0, a.ancho_m, -0.01f, 0f, hcond); }
        for (int x = wallX + 1; x < nx - 1; x++) g.SetChannel(row * nx + x, 0, a.ancho_m, MathF.Min(ZDown(x), ZDown(x + 1)) - a.profundidad_zanja_m);
        g.Sink[row * nx + nx - 1] = true;
        g.Derive();
        var v0 = new int[g.N]; int per = (int)Math.Round(a.lamina_inicial_m * cell * cell / c.agua.UnitM3);
        for (int y = 0; y < ny; y++) for (int x = 0; x < wallX; x++) v0[y * nx + x] = per;
        return new Caso { Name = $"conducto-{opt}-slot{slotFrac}", G = g, V0 = v0, Q = 0, Steps = (int)Math.Round(a.horas * 3600 / c.agua.paso_mundo_s) };
    }

    public static void RunConducto(Cfg c, Log log, int threads)
    {
        var a = c.conducto; double A = a.lado_embalse_celdas * a.lado_embalse_celdas * 4.0, H0 = a.lamina_inicial_m;
        log.Line($"CONDUCTO reservoir {a.lado_embalse_celdas * 2} x {a.lado_embalse_celdas * 2} m ({A} m2), {H0} m deep, wall +{a.altura_muro_m} m 2 m thick, channel w={a.ancho_m} m, conduit h={a.altura_conducto_m} m, {a.horas} h");
        foreach (var cd in a.cd)
        {
            log.Line($"ANALYTIC Cd={cd}: notch (C1) t50_min={Log.F(Analytic(H0, A, h => cd * 2.0 / 3.0 * Math.Sqrt(2 * 9.81) * a.ancho_m * Math.Pow(h, 1.5)) / 60, "0.0")} | orifice (C2) t50_min={Log.F(Analytic(H0, A, h => h > a.altura_conducto_m ? cd * a.ancho_m * a.altura_conducto_m * Math.Sqrt(2 * 9.81 * (h - a.altura_conducto_m / 2)) : cd * 2.0 / 3.0 * Math.Sqrt(2 * 9.81) * a.ancho_m * Math.Pow(h, 1.5)) / 60, "0.0")}");
        }
        var runs = new List<(string, float)> { ("C0", 0f), ("C1", 0f) }; foreach (var s in a.ranuras_frac) runs.Add(("C2", s)); runs.Add(("C3", 0f)); runs.Add(("C3K", 0f)); runs.Add(("C3KF", 0f));
        foreach (var (opt, slot) in runs)
        {
            var cs = Conducto(c, opt, slot); var r = RunConductoCase(c, cs, threads, out double t50, out double wallTop, out double qPeak);
            log.Line($"CONDUCTO {opt} slot={slot}: t50_min={(t50 < 0 ? "never" : Log.F(t50 / 60, "0.0"))} peak_Q_m3s={Log.F(qPeak, "0.000")} wall_top_water_max_m3={Log.F(wallTop, "0.000")} sign_flips_conduit_face={r.SignFlips} courant_max ch={Log.F(r.CMaxC, "0.00")} surf={Log.F(r.CMaxS, "0.00")} slot={Log.F(r.CMaxSlot, "0.00")} cap_hits={r.CapHits} negatives={r.Neg} substeps_total={r.Substeps} imbalance_units={r.Imb} hash={r.Hash:x16}");
        }
    }

    private static double Analytic(double h0, double area, Func<double, double> q)
    {
        double h = h0, t = 0, dt = 0.5;
        while (h > h0 / 2) { h -= q(h) * dt / area; t += dt; if (t > 1e6) return -1; }
        return t;
    }

    public static Res RunConductoCase(Cfg c, Caso cs, int threads, out double t50, out double wallTop, out double qPeak)
    {
        var g = cs.G; var p = c.agua; int side = c.conducto.lado_embalse_celdas, row = side / 2;
        var m = new CanalWater(g, p, cs.V0) { Threads = threads, WatchLink = cs.Name.Contains("-C3") ? 4 : 0, WatchCell = row * g.Nx + side - 1 };
        double A = side * side * 4.0, H0 = c.conducto.lamina_inicial_m; double tt = 0, found = -1, wt = 0, qp = 0; float dtk = 0; long prev = 0;
        long Res0() { long s = 0; for (int y = 0; y < side; y++) for (int x = 0; x < side; x++) s += m.V[y * g.Nx + x]; return s; }
        prev = Res0();
        m.AfterSubstep = _ =>
        {
            tt += dtk; long r = Res0(); double h = r * p.UnitM3 / A;
            qp = Math.Max(qp, (prev - r) * p.UnitM3 / dtk); prev = r;
            if (found < 0 && h <= H0 / 2) found = tt;
        };
        var ms = new List<double>();
        for (int s = 0; s < cs.Steps; s++)
        {
            int n = m.PlanSubsteps(); dtk = p.paso_mundo_s / n;
            var t0 = Stopwatch.GetTimestamp(); m.Advance(n, new int[n]); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            for (int y = 0; y < g.Ny; y++) wt = Math.Max(wt, m.AboveGround(y * g.Nx + side));
        }
        var res = new Res(); Fill(res, m, ms, p); t50 = found; wallTop = wt; qPeak = qp;
        return res;
    }

    // ------------------------------------------------------------------ P3: gate (three openings as ChannelEdits)
    public static Caso Compuerta(Cfg c)
    {
        var a = c.compuerta; float cell = 2f; int nx = (int)(a.largo_m / cell), ny = (int)(a.ancho_m / cell), yA = (int)(a.y_acequia_m / cell);
        var z = new float[nx * ny];
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) z[y * nx + x] = (float)(-c.linea.pendiente_acequia * (x + 0.5) * cell + c.linea.pendiente_campo * (a.y_acequia_m - (y + 0.5) * cell));
        var g = new Geo(nx, ny, cell, z);
        float[] bed = new float[nx];
        for (int x = 0; x + 1 < nx; x++) { int i = yA * nx + x; bed[x] = MathF.Min(z[i], z[i + 1]) - c.linea.profundidad_zanja_m; g.SetChannel(i, 0, a.ancho_canal_m, bed[x]); }
        g.Inlet[yA * nx] = true; g.Sink[yA * nx + nx - 1] = true; g.Derive();
        int gate = yA * nx + (int)(a.x_compuerta_m / cell) - 1; int ctl = (int)(a.x_control_m / cell);
        var cs = new Caso { Name = "compuerta", G = g, V0 = new int[g.N], Q = a.caudal_m3s, Steps = a.pasos_por_fase * a.aperturas.Length };
        cs.BeforeStep = (k, s) =>
        {
            if (s % a.pasos_por_fase != 0) return;
            float ap = a.aperturas[s / a.pasos_por_fase];
            k.G.SetChannel(gate, 0, a.ancho_canal_m * ap, bed[gate % nx]); // F2: width × opening; 0 removes the channel
            if (ap <= 0f) k.G.W[0][gate] = 0f;
            k.G.Derive();
        };
        cs.CountsEast = (gg, i) => i % gg.Nx == ctl - 1;
        return cs;
    }

    public static void RunCompuerta(Cfg c, Log log, int threads)
    {
        var a = c.compuerta; var cs = Compuerta(c); var g = cs.G; var p = c.agua; int yA = (int)(a.y_acequia_m / 2f);
        int gate = yA * g.Nx + (int)(a.x_compuerta_m / 2f) - 1;
        log.Line($"COMPUERTA canal {a.largo_m} m, w={a.ancho_canal_m} m, Q={a.caudal_m3s} m3/s, gate at x={a.x_compuerta_m} m, openings {string.Join('/', a.aperturas)} every {a.pasos_por_fase} steps, control x={a.x_control_m} m");
        var m = new CanalWater(g, p, cs.V0) { Threads = threads };
        long acc = 0; long gateMoves = 0;
        m.AfterSubstep = _ => { for (int y = 0; y < g.Ny; y++) { int i = y * g.Nx + (int)(a.x_control_m / 2f) - 1; acc += m.MoveOf(0, i); } gateMoves += m.MoveOf(0, gate); };
        double carry = 0; var q = new List<double>(); float wC = 0, wS = 0; long wCap = 0;
        for (int s = 0; s < cs.Steps; s++)
        {
            cs.BeforeStep!(cs, s); if (s == 2 * p.retardo_r) { wC = m.MaxCourantChannel; wS = m.MaxCourantSurface; wCap = m.CapHits; m.MaxCourantChannel = 0; m.MaxCourantSurface = 0; m.CapHits = 0; }
            if (s % a.pasos_por_fase == 0) gateMoves = 0;
            acc = 0; int n = m.PlanSubsteps(); var u = CanalWater.InflowUnits(ref carry, cs.Q, n, p.paso_mundo_s, p.UnitM3); m.Advance(n, u);
            q.Add(acc * p.UnitM3 / p.paso_mundo_s);
            if ((s + 1) % a.pasos_por_fase == 0)
            {
                float ap = a.aperturas[s / a.pasos_por_fase]; int up = gate; double field = 0; for (int i = 0; i < g.N; i++) field += m.AboveGround(i);
                log.Line($"COMPUERTA phase opening={ap}: Q_control_last10={Log.F(q.Skip(q.Count - 10).Average(), "0.0000")} m3/s ({Log.F(100 * q.Skip(q.Count - 10).Average() / a.caudal_m3s, "0.0")}% of inflow) gate_face_m3_phase={Log.F(gateMoves * p.UnitM3, "0.0")} level_above_trench_bottom_upstream_m={Log.F(m.Eta(up, m.V[up]) - g.Zc[up], "0.000")} field_m3={Log.F(field, "0.00")} imbalance_units={m.Imbalance()} negatives={m.Negatives}");
            }
        }
        log.Line($"COMPUERTA end: courant_max all ch={Log.F(Math.Max(wC, m.MaxCourantChannel), "0.00")} surf={Log.F(Math.Max(wS, m.MaxCourantSurface), "0.00")} after_2R ch={Log.F(m.MaxCourantChannel, "0.00")} surf={Log.F(m.MaxCourantSurface, "0.00")} cap_hits first_2R={wCap} after={m.CapHits} hash={m.Hash():x16}");
    }

    // ------------------------------------------------------------------ M18: twin determinism (two runs, 16 and 1 threads)
    public static void RunDet(Cfg c, Log log)
    {
        foreach (var name in new[] { "D-1x1-w1", "SC-2x1-w1", "C2", "compuerta" })
        {
            var hs = new List<string>();
            foreach (int th in new[] { 16, 16, 1 })
            {
                ulong h = RunTwin(c, Build(c, name), th, out _).Hash();
                hs.Add($"{h:x16}");
            }
            log.Line($"DET twin {name}: threads 16/16/1 hashes {string.Join(' ', hs)} identical={hs.Distinct().Count() == 1}");
        }
    }

    public static Caso Build(Cfg c, string name) => name switch
    {
        "D-1x1-w1" => Linea(c, new LineSpec(1, 1, 1f, 0.06, "D")),
        "SC-1x1-w1" => Linea(c, new LineSpec(1, 1, 1f, 0.06, "SC")),
        "SC-2x1-w1" => Linea(c, new LineSpec(2, 1, 1f, 0.06, "SC")),
        "S-1x1-w1" => Linea(c, new LineSpec(1, 1, 1f, 0.06, "S")),
        "SCs-1x1-w1" => Linea(c, new LineSpec(1, 1, 1f, 0.06, "SC*")),
        "C2" => Conducto(c, "C2", c.conducto.ranuras_frac[0]),
        "C1" => Conducto(c, "C1", 0f),
        "C3" => Conducto(c, "C3", 0f),
        "C3K" => Conducto(c, "C3K", 0f),
        "C3KF" => Conducto(c, "C3KF", 0f),
        "compuerta" => Compuerta(c),
        _ when name.StartsWith("S1-") || name.StartsWith("S2-") => Gates.Named(c, name), // S-7e
        _ => throw new ArgumentException(name)
    };

    /// <summary>Generic twin run of a case (used for determinism and by the GPU bench as the reference and source of substep counts).</summary>
    public static CanalWater RunTwin(Cfg c, Caso cs, int threads, out List<int> ns)
    {
        var p = c.agua; var m = new CanalWater(cs.G, p, cs.V0) { Threads = threads, PlannerUsesMinLength = cs.PlannerMinLength, PlannerChannelAware = cs.PlannerChannelAware }; // S-7c: SCp too
        if (cs.AfterSub != null) m.AfterSubstep = _ => cs.AfterSub(m);
        double carry = 0;
        for (int s = 0; s < cs.Steps; s++)
        {
            cs.BeforeStep?.Invoke(cs, s);
            int n = m.PlanSubsteps(); var u = CanalWater.InflowUnits(ref carry, cs.Q, n, p.paso_mundo_s, p.UnitM3); m.Advance(n, u);
        }
        ns = m.NHistory; return m;
    }
}
