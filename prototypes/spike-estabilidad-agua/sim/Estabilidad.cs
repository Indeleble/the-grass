// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7f estabilidad del núcleo del agua (depósito profundo que oscila; Courant al reabrir) / Fecha: 2026-12-03
// Pond scenarios of part A: DA (pond with inflow and spillway), DQ (closed pond with a 1 cm bump), D1D (one cell wide),
// DA with other depths, Manning n or a deeper 1D "river" elsewhere (DR). Metrics: spatial amplitude, energy growth,
// checkerboard component, donor-cap hits on pond cells, level, Courant, balance, hash.
namespace Canales;

public static class Estabilidad
{
    public static bool Trace; // debug only: per-step line
    public sealed record Pond(Caso Cs, bool[] Mask, int[] Cells, float Crest);

    /// <summary>Flat pond of w × h cells inside a 3 m wall; optional inflow cell (west), spillway (east wall, sink cells at the crest), bump, 1D river.</summary>
    public static Pond Build(Cfg c, string kind, float depth, int w = 20, int h = 20, bool river = false)
    {
        bool inflow = kind != "DQ", bump = kind == "DQ";
        int x0 = river ? 3 : 1, nx = x0 + w + 1, ny = h + 2; const float wall = 3f; // wall height: technical, above any level here
        var z = new float[nx * ny]; Array.Fill(z, wall);
        var pond = new List<int>();
        for (int y = 1; y <= h; y++) for (int x = x0; x < x0 + w; x++) { z[y * nx + x] = 0f; pond.Add(y * nx + x); }
        if (river) for (int y = 1; y <= h; y++) z[y * nx + 1] = 0f;
        var g = new Geo(nx, ny, 2f, z);
        int spill = Math.Max(1, h / 2), sy0 = 1 + (h - spill) / 2;
        if (inflow)
        {
            for (int y = sy0; y < sy0 + spill; y++) { int i = y * nx + x0 + w; z[i] = depth; g.Sink[i] = true; }
            g.Inlet[(1 + h / 2) * nx + x0] = true;
        }
        g.Derive();
        var v0 = new int[g.N]; int per = (int)Math.Round(depth * 4f / c.agua.UnitM3);
        foreach (int i in pond) v0[i] = per;
        if (river) for (int y = 1; y <= h; y++) v0[y * nx + 1] = (int)Math.Round(1.4f * 4f / c.agua.UnitM3); // 1.4 m: the river of S-4
        if (bump) v0[(1 + h / 2) * nx + x0 + w / 2] += (int)Math.Round(0.01f * 4f / c.agua.UnitM3);
        var mask = new bool[g.N]; foreach (int i in pond) mask[i] = true;
        double q = inflow ? 0.1 * h / 20.0 : 0.0; // 0.1 m3/s for the 20-cell pond, the same per metre of spillway
        var cs = new Caso { Name = kind, G = g, V0 = v0, Q = q, Steps = 240 };
        return new Pond(cs, mask, pond.ToArray(), depth);
    }

    public static Pond Named(Cfg c, string name) => name switch
    {
        "DA" => Build(c, "DA", 0.7f),
        "DQ" => Build(c, "DQ", 0.7f),
        "D1D" => Build(c, "DA", 0.7f, 20, 1),
        "DA-2m" => Build(c, "DA", 2.0f),
        "DA-0.3m" => Build(c, "DA", 0.3f),
        "DA-0.1m" => Build(c, "DA", 0.1f), // S-7f: added after the closed list, to place the theta depth threshold (th_h)
        "DA-n" => Build(c, "DA", 0.7f),
        "DQ1D" => Build(c, "DQ", 0.7f, 20, 1),
        "DQ-n" => Build(c, "DQ", 0.7f),
        "DR" => Build(c, "DA", 0.7f, 20, 20, true),
        _ => throw new ArgumentException(name)
    };

    /// <summary>Runs a pond case and logs one line with the K2–K5 metrics.</summary>
    public static void RunOne(Cfg c, Log log, string name, float alpha, int threads)
    {
        var p = c.agua; float a0 = p.alfa_cfl, n0 = p.manning_n;
        p.alfa_cfl = alpha; if (name.EndsWith("-n")) p.manning_n = 3f * n0;
        try
        {
            var pd = Named(c, name); var cs = pd.Cs; var g = cs.G;
            var m = new CanalWater(g, p, cs.V0) { Threads = threads, PondMask = pd.Mask };
            int r2 = 2 * p.retardo_r; double carry = 0;
            var dev = new List<double>(); var en = new List<double>(); var cb = new List<double>(); var lvl = new List<double>();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int st = 0; st < cs.Steps; st++)
            {
                if (st == r2) { m.CapHits = 0; m.PondCapHits = 0; m.MaxCourantSurface = 0; m.MaxCourantChannel = 0; }
                int n = m.PlanSubsteps(); var u = CanalWater.InflowUnits(ref carry, cs.Q, n, p.paso_mundo_s, p.UnitM3); m.Advance(n, u);
                double mean = 0; foreach (int i in pd.Cells) mean += m.Eta(i, m.V[i]); mean /= pd.Cells.Length;
                double dmax = 0, e = 0, chk = 0;
                foreach (int i in pd.Cells) { double d = m.Eta(i, m.V[i]) - mean; dmax = Math.Max(dmax, Math.Abs(d)); e += d * d; chk += ((i % g.Nx + i / g.Nx) % 2 == 0 ? 1 : -1) * d; }
                dev.Add(dmax); en.Add(e); cb.Add(Math.Abs(chk) / pd.Cells.Length); lvl.Add(mean);
                if (Trace && st < 6) { var sb = new System.Text.StringBuilder(); for (int y = 0; y < g.Ny; y++) { for (int x = 0; x < g.Nx; x++) sb.Append(Log.F((m.Eta(y * g.Nx + x, m.V[y * g.Nx + x]) - mean) * 1000, "0").PadLeft(5)); sb.Append('\n'); } log.Line(sb.ToString()); }
                if (Trace && (st < 20 || st % 10 == 0)) log.Line($"TRACE st={st} n={n} dmax_mm={Log.F(dmax * 1000, "0.000")} checker_mm={Log.F(Math.Abs(chk) / pd.Cells.Length * 1000, "0.0000")} mean={Log.F(mean, "0.00000")}");
            }
            double ms = sw.Elapsed.TotalMilliseconds / cs.Steps;
            int T = cs.Steps; IEnumerable<double> Last(List<double> l) => l.Skip(T - 60); IEnumerable<double> Second(List<double> l) => l.Skip(60).Take(60);
            double amp = Last(dev).Max() * 1000, e2 = Second(en).Max(), eL = Last(en).Max(), chkL = Last(cb).Max() * 1000, lv = Last(lvl).Average() - pd.Crest;
            double lvMin = Last(lvl).Min() - pd.Crest, lvMax = Last(lvl).Max() - pd.Crest;
            bool ok = amp <= 5.0 && eL <= e2 * 1.000001 + 1e-12 && m.PondCapHits == 0 && m.Imbalance() == 0 && m.Negatives == 0;
            log.Line($"POND {name} alpha={Log.F(alpha, "0.00")} n={Log.F(p.manning_n, "0.000")} rem=[{CanalWater.Rem}]: amp_last_h_mm={Log.F(amp, "0.000")} energy_last/second_h={Log.F(e2 > 0 ? eL / e2 : (eL > 0 ? double.PositiveInfinity : 0), "0.000")} checker_last_h_mm={Log.F(chkL, "0.0000")} pond_cap_hits_after_2R={m.PondCapHits} level_vs_crest_mm mean={Log.F(lv * 1000, "0.0")} min={Log.F(lvMin * 1000, "0.0")} max={Log.F(lvMax * 1000, "0.0")} courant_surf_after_2R={Log.F(m.MaxCourantSurface, "0.000")} substeps={m.Substeps} n_last={m.LastN} negatives={m.Negatives} imbalance={m.Imbalance()} ms_per_step={Log.F(ms, "0.00")} pass={ok} hash={m.Hash():x16}");
        }
        finally { p.alfa_cfl = a0; p.manning_n = n0; }
    }

    public static void RunIso(Cfg c, Log log, int th)
    {
        log.Line($"ISO pond 40 x 40 m flat, 3 m wall; DA inflow 0.1 m3/s + 20 m spillway at the crest; DQ closed + 1 cm bump; 240 steps; metrics over the last hour vs the second hour; planner margins {c.agua.margen_cfl_relativo}/{c.agua.margen_cfl_m} m");
        foreach (var name in new[] { "DQ", "DA" }) foreach (var a in new[] { 0.60f, 0.70f, 0.75f, 0.80f, 0.85f }) RunOne(c, log, name, a, th);
        foreach (var name in new[] { "D1D", "DA-n", "DR", "DA-2m", "DA-0.3m" }) RunOne(c, log, name, c.agua.alfa_cfl, th);
    }

    public static void RunSet(Cfg c, Log log, int th)
    {
        foreach (var name in new[] { "DQ", "DA", "DA-2m", "DA-0.3m" }) RunOne(c, log, name, c.agua.alfa_cfl, th);
    }

    /// <summary>Diagnostic replica of the surface core on a closed nx × ny pond (double, no walls, no cap): integer moves on/off, theta.
    /// Logs max |eta − mean| every 10 min. Isolates the scheme from the rest of Solver.cs.</summary>
    public static void Replica(Cfg c, Log log, int nx, int ny, float alpha, bool integer, double theta, int minutes)
    {
        double g = c.agua.g, dx = 2, n2 = c.agua.manning_n * c.agua.manning_n, h0 = 0.7, unit = c.agua.UnitM3, area = dx * dx;
        double hp = h0 * (1 + c.agua.margen_cfl_relativo) + c.agua.margen_cfl_m;
        int sub = (int)Math.Ceiling(c.agua.paso_mundo_s / (alpha * dx / Math.Sqrt(g * hp))); double dt = c.agua.paso_mundo_s / sub;
        int N = nx * ny; var V = new double[N]; for (int i = 0; i < N; i++) V[i] = Math.Round(h0 * area / unit);
        V[ny / 2 * nx + nx / 2] += Math.Round(0.01 * area / unit);
        var q = new double[2][] { new double[N], new double[N] }; var qOld = new double[2][] { new double[N], new double[N] };
        var r = new double[2][] { new double[N], new double[N] }; var eta = new double[N]; var dV = new double[N];
        var sb = new System.Text.StringBuilder($"REPLICA {nx}x{ny} alpha={alpha} integer={integer} theta={theta} sub={sub}:");
        for (int k = 0; k < sub * minutes; k++)
        {
            for (int i = 0; i < N; i++) eta[i] = V[i] * unit / area;
            Array.Copy(q[0], qOld[0], N); Array.Copy(q[1], qOld[1], N); Array.Clear(dV);
            for (int i = 0; i < N; i++)
                for (int d = 0; d < 2; d++)
                {
                    int x = i % nx, y = i / nx; if (d == 0 ? x + 1 >= nx : y + 1 >= ny) continue;
                    int j = d == 0 ? i + 1 : i + nx, st = d == 0 ? 1 : nx;
                    bool hasP = d == 0 ? x > 0 : y > 0, hasN = d == 0 ? x + 2 < nx : y + 2 < ny;
                    double avg = 0.5 * ((hasP ? qOld[d][i - st] : 0) + (hasN ? qOld[d][j] : 0));
                    double h = Math.Max(eta[i], eta[j]), qo = qOld[d][i];
                    double num = theta * qo + (1 - theta) * avg - g * h * dt * (eta[j] - eta[i]) / dx;
                    double qn = num / (1 + g * dt * n2 * Math.Abs(qo) / (h * h * Math.Cbrt(h)));
                    q[d][i] = qn; double mv = qn * dx * dt / unit;
                    if (integer) { double tot = r[d][i] + mv; mv = Math.Truncate(tot); r[d][i] = tot - mv; }
                    dV[i] -= mv; dV[j] += mv;
                }
            for (int i = 0; i < N; i++) V[i] += dV[i];
            if ((k + 1) % (sub * 10) == 0)
            {
                double mean = 0; for (int i = 0; i < N; i++) mean += V[i]; mean = mean / N * unit / area;
                double dm = 0; for (int i = 0; i < N; i++) dm = Math.Max(dm, Math.Abs(V[i] * unit / area - mean));
                sb.Append($" {(k + 1) / sub}m={Log.F(dm * 1000, "0.000")}");
            }
        }
        log.Line(sb.ToString());
    }

    public static void RunDet(Cfg c, Log log)
    {
        foreach (var name in new[] { "DA", "DQ", "S1-GR", "S2-GR" })
        {
            var hs = new List<string>(); long imb = 0;
            foreach (int t in new[] { 16, 16, 1 })
            {
                var cs = name.StartsWith('S') ? Gates.Named(c, name) : Named(c, name).Cs;
                var m = Escenarios.RunTwin(c, cs, t, out _); hs.Add($"{m.Hash():x16}"); imb = Math.Max(imb, Math.Abs(m.Imbalance()));
            }
            log.Line($"DET twin {name} rem=[{CanalWater.Rem}]: threads 16/16/1 hashes {string.Join(' ', hs)} identical={hs.Distinct().Count() == 1} max_abs_imbalance={imb}");
        }
    }
}
