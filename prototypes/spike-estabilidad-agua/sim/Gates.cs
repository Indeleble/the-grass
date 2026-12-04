// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7e (ADR-0020 D6) pérdida local de la compuerta según la apertura / Fecha: 2026-12-03
// Options for the gate face (all with the fields of the ADR-0020 extended record):
//  F2 — width × opening (approved baseline);
//  GK — full width, local loss K(opening) from a data table;
//  GR — bottom gate: roof = opening × trench depth, constant K and free outfall, acting only while the leaf touches the water.
// Scenarios: S1 intake from a near-constant-level pond (the opening shares the flow; the rest spills), S2 fixed inflow (P3 of S-7),
// S1-K (GR at mid opening with K over its range). Analytic reference: sluice gate (free / submerged orifice) on the solver's own
// wide-channel Manning law.
namespace Canales;

public sealed class GateS1 { public float largo_m { get; set; } public float ancho_m { get; set; } public int deposito_celdas { get; set; } public float fondo_deposito_m { get; set; } public float nivel_inicial_m { get; set; } public double aporte_m3s { get; set; } public float ancho_canal_m { get; set; } public float x_control_m { get; set; } }
public sealed class GateP
{
    public string[] opciones { get; set; } = []; public float[] aperturas { get; set; } = []; public int pasos_por_fase { get; set; }
    public double cc { get; set; } public double[] cd_banda { get; set; } = []; public float[] k_aperturas { get; set; } = []; public float[] k_valores { get; set; } = [];
    public float perdida_compuerta { get; set; } public float[] perdidas_rango { get; set; } = []; public float profundidad_acequia_m { get; set; }
    public int ultimos { get; set; } public int ventana_oscilacion { get; set; }
    public GateS1 s1 { get; set; } = new();
}

public static class Gates
{
    public static int BoostR = 8; // S-7f: set from agua.retardo_r at start
    /// <summary>The ChannelEdit of a gate face for an option and an opening (one per step boundary, phase 1).</summary>
    public static void Apply(Geo g, int face, float w, float bed, string opt, float ap, GateP gp, float k = -1f)
    {
        float width = ap <= 0f ? 0f : opt == "F2" ? w * ap : w;
        float roof = float.PositiveInfinity, loss = 0f;
        if (opt == "GK") loss = TableK(gp, ap);
        if (opt == "GR" && ap < 1f) { roof = ap * gp.profundidad_acequia_m; loss = k >= 0f ? k : gp.perdida_compuerta; }
        g.SetChannel(face, 0, width, bed, 0f, roof, loss);
        g.Free[0][face] = opt == "GR"; g.Gate[0][face] = opt == "GR"; g.GateFace[0][face] = true;
        // S-7f CE: an edit that raises the opening arms the planner boost for R steps (R = the lag; 8 in the params)
        if (g.Opening.TryGetValue(face, out float before) && ap > before) g.BoostSteps = BoostR;
        g.Opening[face] = ap;
        g.Derive();
    }

    public static float TableK(GateP gp, float ap)
    {
        for (int k = 0; k < gp.k_aperturas.Length; k++) if (MathF.Abs(gp.k_aperturas[k] - ap) < 1e-4f) return gp.k_valores[k];
        throw new ArgumentException($"no K for opening {ap}");
    }

    // ------------------------------------------------------------------ S1: intake from a large pond (quasi-constant head, measured per phase)
    public sealed record S1Layout(int Gate, int YA, float BedG, int Ctl, int[] Pond);

    public static (Caso cs, S1Layout lay) S1(Cfg c, string opt, float[] openings, float k = -1f)
    {
        var a = c.gate.s1; var gp = c.gate; float cell = 2f, s = c.linea.pendiente_acequia, dz = gp.profundidad_acequia_m;
        int res = a.deposito_celdas, nx = res + (int)(a.largo_m / cell), ny = (int)(a.ancho_m / cell), yA = ny / 2;
        float Ground(int x) => -s * (x - res + 0.5f) * cell; // canal banks and field, falling along the canal
        float bedG = Ground(res) - dz;
        var z = new float[nx * ny];
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
            z[y * nx + x] = x < res ? bedG - a.fondo_deposito_m : Ground(x);
        var g = new Geo(nx, ny, cell, z);
        for (int x = res; x + 1 < nx; x++) { int i = yA * nx + x; g.SetChannel(i, 0, a.ancho_canal_m, MathF.Min(z[i], z[i + 1]) - dz); }
        int gate = yA * nx + res - 1;
        g.Sink[yA * nx + nx - 1] = true;
        var pond = new List<int>();
        for (int y = 0; y < ny; y++) for (int x = 0; x < res; x++) pond.Add(y * nx + x);
        Apply(g, gate, a.ancho_canal_m, bedG, opt, openings[0], gp, k);
        var v0 = new int[g.N]; int per = (int)Math.Round((a.nivel_inicial_m + a.fondo_deposito_m) * cell * cell / c.agua.UnitM3);
        foreach (int i in pond) v0[i] = per;
        int ctl = res + (int)(a.x_control_m / cell);
        var cs = new Caso { Name = $"S1-{opt}", G = g, V0 = v0, Q = a.aporte_m3s, Steps = gp.pasos_por_fase * openings.Length, PlannerChannelAware = true };
        cs.BeforeStep = (kc, st) => { if (st % gp.pasos_por_fase == 0 && st > 0) Apply(kc.G, gate, a.ancho_canal_m, bedG, opt, openings[st / gp.pasos_por_fase], gp, k); };
        // the pond holds its level: after every substep each pond cell is reset to its volume and the difference is booked as inflow
        var pa = pond.ToArray();
        cs.AfterSub = m => { long add = 0; foreach (int i in pa) { add += per - m.V[i]; m.V[i] = per; } m.UnitsIn += add; };
        return (cs, new S1Layout(gate, yA, bedG, ctl, pa));
    }

    // ------------------------------------------------------------------ S2: fixed inflow (S-7 P3 geometry)
    public static (Caso cs, int gate, int ctl) S2(Cfg c, string opt, float[] openings)
    {
        var cs = Escenarios.Compuerta(c); var a = c.compuerta; var gp = c.gate; var g = cs.G;
        int yA = (int)(a.y_acequia_m / 2f), gate = yA * g.Nx + (int)(a.x_compuerta_m / 2f) - 1, ctl = (int)(a.x_control_m / 2f);
        float bed = g.B[0][gate];
        Apply(g, gate, a.ancho_canal_m, bed, opt, openings[0], gp);
        cs.Name = $"S2-{opt}"; cs.Steps = gp.pasos_por_fase * openings.Length; cs.PlannerChannelAware = true;
        cs.BeforeStep = (kc, st) => { if (st % gp.pasos_por_fase == 0 && st > 0) Apply(kc.G, gate, a.ancho_canal_m, bed, opt, openings[st / gp.pasos_por_fase], gp); };
        return (cs, gate, ctl);
    }

    /// <summary>Named cases for the determinism runs and the GPU bench ("S1-GK", "S2-GR"...).</summary>
    public static Caso Named(Cfg c, string name)
    {
        string opt = name[3..];
        return name.StartsWith("S1") ? S1(c, opt, c.gate.aperturas).cs : S2(c, opt, c.gate.aperturas).cs;
    }

    // ------------------------------------------------------------------ runs
    private sealed class Phase { public float Ap; public double Q, Level, GateQ, Field; public int Flips; public long Imb; public float Courant; public int CourantAt; }

    /// <summary>Runs a case phase by phase; level(m) gives the level the phase reports (pond head or upstream depth).</summary>
    private static (List<Phase> ph, CanalWater m, double ms) RunPhases(Cfg c, Caso cs, int gate, int ctl, float[] openings, Func<CanalWater, double> level, Func<CanalWater, double> field, int threads)
    {
        var gp = c.gate; var p = c.agua; var g = cs.G;
        var m = new CanalWater(g, p, cs.V0) { Threads = threads, PlannerChannelAware = cs.PlannerChannelAware };
        long acc = 0, gm = 0; int st = 0, flips = 0; float last = 0f, maxC = 0f; int maxAt = -1;
        m.AfterSubstep = _ =>
        {
            cs.AfterSub?.Invoke(m);
            for (int y = 0; y < g.Ny; y++) acc += m.MoveOf(0, y * g.Nx + ctl - 1);
            gm += m.MoveOf(0, gate);
            int inPhase = st % gp.pasos_por_fase;
            if (inPhase >= gp.pasos_por_fase - gp.ventana_oscilacion && openings[st / gp.pasos_por_fase] > 0f)
            {
                float q = m.Qc[0][gate];
                if (q != 0f) { if (last != 0f && q * last < 0f) flips++; last = q; }
            }
        };
        var ph = new List<Phase>(); double carry = 0; var qs = new List<double>(); var gs = new List<double>(); var lv = new List<double>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (st = 0; st < cs.Steps; st++)
        {
            cs.BeforeStep?.Invoke(cs, st);
            if (st == 2 * p.retardo_r) { m.MaxCourantSurface = 0; m.CapHits = 0; }
            if (st == 2 * p.retardo_r || (st > 2 * p.retardo_r && st % gp.pasos_por_fase == 0)) { if (st > 2 * p.retardo_r && m.MaxCourantChannel > maxC) { maxC = m.MaxCourantChannel; maxAt = m.MaxCourantChannelAt; } m.MaxCourantChannel = 0; m.MaxCourantChannelAt = -1; }
            if (st % gp.pasos_por_fase == 0) { flips = 0; last = 0f; }
            acc = 0; gm = 0;
            int n = m.PlanSubsteps(); var u = CanalWater.InflowUnits(ref carry, cs.Q, n, p.paso_mundo_s, p.UnitM3); m.Advance(n, u);
            qs.Add(acc * p.UnitM3 / p.paso_mundo_s); gs.Add(gm * p.UnitM3 / p.paso_mundo_s); lv.Add(level(m));
            if ((st + 1) % gp.pasos_por_fase == 0)
            {
                int k = gp.ultimos;
                ph.Add(new Phase { Ap = openings[st / gp.pasos_por_fase], Q = qs.Skip(qs.Count - k).Average(), GateQ = gs.Skip(gs.Count - k).Average(), Level = lv.Skip(lv.Count - k).Average(), Field = field(m), Flips = flips, Imb = m.Imbalance(), Courant = m.MaxCourantChannel, CourantAt = m.MaxCourantChannelAt });
            }
        }
        if (m.MaxCourantChannel > maxC) { maxC = m.MaxCourantChannel; maxAt = m.MaxCourantChannelAt; }
        m.MaxCourantChannel = maxC; m.MaxCourantChannelAt = maxAt; // whole run after 2R, for the tail line
        return (ph, m, sw.Elapsed.TotalMilliseconds / cs.Steps);
    }

    private static string Tail(CanalWater m) => $"courant_after_2R ch={Log.F(m.MaxCourantChannel, "0.00")} ch_at=({m.MaxCourantChannelAt / 8 % m.G.Nx},{m.MaxCourantChannelAt / 8 / m.G.Nx},d{m.MaxCourantChannelAt % 8}) surf={Log.F(m.MaxCourantSurface, "0.00")} cap_hits_after={m.CapHits} negatives={m.Negatives} imbalance_units={m.Imbalance()} substeps={m.Substeps} hash={m.Hash():x16}";

    public static void RunS1(Cfg c, Log log, int threads)
    {
        var gp = c.gate; var a = gp.s1; double w = a.ancho_canal_m, lo = gp.cd_banda[0], hi = gp.cd_banda[1];
        log.Line($"S1 pond {a.deposito_celdas * 2} x {a.ancho_m} m, floor bed-{a.fondo_deposito_m} m, initial level bed+{a.nivel_inicial_m} m, inflow {a.aporte_m3s} m3/s; canal {a.largo_m} m w={w} trench {gp.profundidad_acequia_m} m; openings {string.Join('/', gp.aperturas)} x {gp.pasos_por_fase} steps; averages of the last {gp.ultimos} steps; Cd band {lo}-{hi}, Cc {gp.cc}");
        foreach (var opt in gp.opciones)
        {
            var (cs, lay) = S1(c, opt, gp.aperturas); var g = cs.G;
            var (ph, m, ms) = RunPhases(c, cs, lay.Gate, lay.Ctl, gp.aperturas, mm => lay.Pond.Average(i => (double)mm.Eta(i, mm.V[i])) - lay.BedG,
                mm => { double f = 0; for (int y = 0; y < g.Ny; y++) if (y != lay.YA) for (int x = c.gate.s1.deposito_celdas; x < g.Nx; x++) f += mm.AboveGround(y * g.Nx + x); return f; }, threads);
            double q1 = ph[0].Q;
            foreach (var f in ph)
            {
                double ga = f.Ap * gp.profundidad_acequia_m;
                double rHi = f.Ap >= 1f ? QOpen(c, w, f.Level) : QGate(c, w, ga, f.Level, hi, gp.cc), rLo = f.Ap >= 1f ? rHi : QGate(c, w, ga, f.Level, lo, gp.cc), rMid = f.Ap >= 1f ? rHi : QGate(c, w, ga, f.Level, 0.61, gp.cc);
                bool inBand = f.Q >= rLo * 0.999 && f.Q <= rHi * 1.001;
                log.Line($"S1 {opt} opening={f.Ap}: Q_control={Log.F(f.Q, "0.0000")} m3/s ({Log.F(100 * f.Q / q1, "0.0")}% of Q(1)) Q_gate={Log.F(f.GateQ, "0.0000")} pond_head_m={Log.F(f.Level, "0.0000")} ref_Q[Cd {lo}..{hi}]={Log.F(rLo, "0.0000")}..{Log.F(rHi, "0.0000")} ref_Q(Cd 0.61)={Log.F(rMid, "0.0000")} ({Log.F(100 * rMid / QOpen(c, w, f.Level), "0.0")}% of open) in_band={inBand} field_m3={Log.F(f.Field, "0.00")} gate_sign_flips_last{gp.ventana_oscilacion}={f.Flips} courant_ch_phase={Log.F(f.Courant, "0.00")} at=({f.CourantAt / 8 % g.Nx},{f.CourantAt / 8 / g.Nx}) imbalance={f.Imb}");
            }
            bool mono = true; for (int k = 1; k < ph.Count && ph[k].Ap < ph[k - 1].Ap; k++) if (ph[k].Q >= ph[k - 1].Q) mono = false;
            log.Line($"S1 {opt} end: monotonic_closing={mono} ms_per_step={Log.F(ms, "0.00")} {Tail(m)}");
        }
    }

    public static void RunS2(Cfg c, Log log, int threads)
    {
        var gp = c.gate; var a = c.compuerta; double w = a.ancho_canal_m, lo = gp.cd_banda[0], hi = gp.cd_banda[1];
        log.Line($"S2 fixed inflow {a.caudal_m3s} m3/s, canal {a.largo_m} m w={w}, gate at {a.x_compuerta_m} m, control {a.x_control_m} m; openings {string.Join('/', gp.aperturas)} x {gp.pasos_por_fase} steps");
        foreach (var opt in gp.opciones)
        {
            var (cs, gate, ctl) = S2(c, opt, gp.aperturas); var g = cs.G;
            var (ph, m, ms) = RunPhases(c, cs, gate, ctl, gp.aperturas, mm => mm.Eta(gate, mm.V[gate]) - g.Zc[gate], mm => { double f = 0; for (int i = 0; i < g.N; i++) f += mm.AboveGround(i); return f; }, threads);
            double l1 = ph[0].Level;
            foreach (var f in ph)
            {
                double ga = f.Ap * gp.profundidad_acequia_m, rise = f.Level - l1;
                double rLo = f.Ap >= 1f ? 0 : Rise(c, w, ga, a.caudal_m3s, hi, gp.cc), rHi = f.Ap >= 1f ? 0 : Rise(c, w, ga, a.caudal_m3s, lo, gp.cc), rMid = f.Ap >= 1f ? 0 : Rise(c, w, ga, a.caudal_m3s, 0.61, gp.cc);
                bool inBand = f.Ap > 0f && rise >= rLo - 0.002 && rise <= rHi + 0.002; // ±2 mm: the level is read in 0.1 L units
                bool refOverflow = l1 + rLo > gp.profundidad_acequia_m; // the reference itself does not fit in the trench
                log.Line($"S2 {opt} opening={f.Ap}: Q_control={Log.F(f.Q, "0.0000")} m3/s ({Log.F(100 * f.Q / a.caudal_m3s, "0.0")}% of inflow) Q_gate={Log.F(f.GateQ, "0.0000")} upstream_depth_m={Log.F(f.Level, "0.0000")} rise_m={Log.F(rise, "0.0000")} ref_rise[Cd {hi}..{lo}]={Log.F(rLo, "0.0000")}..{Log.F(rHi, "0.0000")} ref_rise(Cd 0.61)={Log.F(rMid, "0.0000")} in_band={inBand} ref_overflows_trench={refOverflow} field_m3={Log.F(f.Field, "0.00")} gate_sign_flips_last{gp.ventana_oscilacion}={f.Flips} courant_ch_phase={Log.F(f.Courant, "0.00")} at=({f.CourantAt / 8 % g.Nx},{f.CourantAt / 8 / g.Nx}) imbalance={f.Imb}");
            }
            log.Line($"S2 {opt} end: ms_per_step={Log.F(ms, "0.00")} {Tail(m)}");
        }
    }

    public static void RunSK(Cfg c, Log log, int threads)
    {
        var gp = c.gate; var a = gp.s1; double w = a.ancho_canal_m; float[] ops = [1f, 0.5f];
        log.Line($"S1-K GR at opening 0.5 with K = {string.Join('/', gp.perdidas_rango)} (Cd = 1/sqrt(K)); {gp.pasos_por_fase} steps per phase");
        foreach (var k in gp.perdidas_rango)
        {
            var (cs, lay) = S1(c, "GR", ops, k);
            var (ph, m, _) = RunPhases(c, cs, lay.Gate, lay.Ctl, ops, mm => lay.Pond.Average(i => (double)mm.Eta(i, mm.V[i])) - lay.BedG, _ => 0, threads);
            var f = ph[1]; double ga = 0.5 * gp.profundidad_acequia_m, cd = 1 / Math.Sqrt(k);
            double rLo = QGate(c, w, ga, f.Level, gp.cd_banda[0], gp.cc), rHi = QGate(c, w, ga, f.Level, gp.cd_banda[1], gp.cc), rCd = QGate(c, w, ga, f.Level, cd, gp.cc);
            log.Line($"S1-K K={k} (Cd={Log.F(cd, "0.00")}): Q_media={Log.F(f.Q, "0.0000")} ({Log.F(100 * f.Q / ph[0].Q, "0.0")}% of Q(1)) pond_head_m={Log.F(f.Level, "0.0000")} ref_Q(Cd {Log.F(cd, "0.00")})={Log.F(rCd, "0.0000")} err_vs_own_Cd={Log.F(100 * (f.Q - rCd) / rCd, "0.0")}% band={Log.F(rLo, "0.0000")}..{Log.F(rHi, "0.0000")} in_band={f.Q >= rLo * 0.999 && f.Q <= rHi * 1.001} flips={f.Flips} {Tail(m)}");
        }
    }

    /// <summary>Debug only (not a measurement): pond volume, sunk and inflow per step for the first steps of S1.</summary>
    public static void Debug(Cfg c, Log log)
    {
        var (cs, lay) = S1(c, "F2", [1f]); var g = cs.G; var p = c.agua;
        var m = new CanalWater(g, p, cs.V0) { PlannerChannelAware = true }; double carry = 0; m.AfterSubstep = _ => cs.AfterSub!(m);
        for (int st = 0; st < 30; st++)
        {
            long out0 = m.UnitsOut, in0 = m.UnitsIn; int n = m.PlanSubsteps(); var u = CanalWater.InflowUnits(ref carry, cs.Q, n, p.paso_mundo_s, p.UnitM3); m.Advance(n, u);
            long pond = lay.Pond.Sum(i => (long)m.V[i]); int maxI = 0; for (int i = 0; i < g.N; i++) if (m.V[i] > m.V[maxI]) maxI = i;
            log.Line($"st={st} n={n} pond_m3={Log.F(pond * p.UnitM3, "0.00")} head={Log.F(lay.Pond.Average(i => (double)m.Eta(i, m.V[i])) - lay.BedG, "0.000")} in_m3={Log.F((m.UnitsIn - in0) * p.UnitM3, "0.00")} sunk_m3={Log.F((m.UnitsOut - out0) * p.UnitM3, "0.00")} total_m3={Log.F(m.Stored() * p.UnitM3, "0.00")} maxcell=({maxI % g.Nx},{maxI / g.Nx}) v={m.V[maxI]} z={g.Z[maxI]}");
        }
    }

    public static void RunDet(Cfg c, Log log)
    {
        foreach (var name in new[] { "S1-GK", "S1-GR", "S2-GK", "S2-GR" })
        {
            var hs = new List<string>();
            foreach (int th in new[] { 16, 16, 1 }) hs.Add($"{Escenarios.RunTwin(c, Named(c, name), th, out _).Hash():x16}");
            log.Line($"DET twin {name}: threads 16/16/1 hashes {string.Join(' ', hs)} identical={hs.Distinct().Count() == 1}");
        }
    }

    // ------------------------------------------------------------------ analytic reference
    private const double G = 9.81; // gravity, universal constant
    private static double Yn(Cfg c, double q) => Math.Pow(q * c.agua.manning_n / Math.Sqrt(c.linea.pendiente_acequia), 0.6); // solver's wide-channel law

    /// <summary>Flow of the open canal (no gate) from a pond at head h0 over the bed: h0 = yn + v²/2g.</summary>
    public static double QOpen(Cfg c, double w, double h0)
    {
        double lo = 0, hi = 10;
        for (int it = 0; it < 200; it++) { double q = 0.5 * (lo + hi), y = Yn(c, q), e = y + q * q / (y * y) / (2 * G); if (e > h0) hi = q; else lo = q; }
        return 0.5 * (lo + hi) * w;
    }

    private static double Conjugate(double y1, double q) { double fr = q / (y1 * Math.Sqrt(G * y1)); return y1 / 2 * (Math.Sqrt(1 + 8 * fr * fr) - 1); }

    /// <summary>S1 reference: flow through a gate of height a from a pond at head h0 (free or submerged orifice), at most the open flow.</summary>
    public static double QGate(Cfg c, double w, double a, double h0, double cd, double cc)
    {
        double qOpen = QOpen(c, w, h0);
        if (a <= 0) return 0;
        if (a >= Yn(c, qOpen / w)) return qOpen; // the leaf does not touch the open-canal flow
        double qf = cd * w * a * Math.Sqrt(2 * G * h0);
        if (qf < qOpen && Yn(c, qf / w) <= Conjugate(cc * a, qf / w)) return qf; // free flow under the gate
        double lo = 0, hi = qOpen;
        for (int it = 0; it < 200; it++)
        {
            double q = 0.5 * (lo + hi), head = h0 - Yn(c, q / w);
            double qs = head <= 0 ? 0 : cd * w * a * Math.Sqrt(2 * G * head);
            if (qs > q) lo = q; else hi = q;
        }
        return Math.Min(0.5 * (lo + hi), qOpen);
    }

    /// <summary>S2 reference: rise of the upstream level over the normal depth for a fixed flow through a gate of height a.</summary>
    public static double Rise(Cfg c, double w, double a, double q, double cd, double cc)
    {
        double y2 = Yn(c, q / w), v = q / (cd * w * a), h1;
        if (y2 <= Conjugate(cc * a, q / w)) h1 = v * v / (2 * G);
        else h1 = y2 + v * v / (2 * G);
        return h1 <= a ? 0 : Math.Max(0, h1 - y2);
    }
}
