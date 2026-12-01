// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b (N1 tablas, N2/N2b P8 con el cubo exponencial entero, I1 invariante bajo lámina). Fecha: 2026-12-01
namespace Base;

public static class ExperimentosB
{
    // ---------------------------------------------------------------- N1
    public static void TablasError(Args a, Registro log)
    {
        int n = a.Int("puntos", 1_000_000);
        double xMax = a.Dbl("xmax", 64);
        double ePhi = 0, ePsi = 0, eExp = 0; double xPhi = 0, xPsi = 0, xExp = 0;
        for (int k = 0; k <= n; k++)
        {
            double x = xMax * k / n;
            uint xq = (uint)Math.Min(uint.MaxValue, Math.Round(x * 65536));
            double xr = xq / 65536.0; // the argument the kernel actually has
            double phi = Tablas.Mirar(Tablas.Phi, xq, false) / 65536.0, psi = Tablas.Mirar(Tablas.Psi, xq, true) / 65536.0;
            double dPhi = Math.Abs(phi - DetExp.Phi(xr)), dPsi = Math.Abs(psi - DetExp.Psi(xr));
            double dExp = Math.Abs((1 - xr * phi) - DetExp.Exp(-xr)); // implied e^-x
            if (dPhi > ePhi) { ePhi = dPhi; xPhi = xr; }
            if (dPsi > ePsi) { ePsi = dPsi; xPsi = xr; }
            if (xr <= 4 && dExp > eExp) { eExp = dExp; xExp = xr; } // implied e^-x only where x*phi is meaningful (error scales with x)
        }
        double crit = Math.Pow(2, -15);
        log.Line($"# N1 tables: step 2^-{Tablas.Paso}, {Tablas.Entradas} entries each, domain [0,16) then closed forms; DetExp = OwnMath.Exp of SP-4");
        log.Line($"phi max_abs_err={ePhi:E3} at x={xPhi:0.0000} {(ePhi <= crit ? "OK" : "FAIL")} (criterion 2^-15 = {crit:E3})");
        log.Line($"psi max_abs_err={ePsi:E3} at x={xPsi:0.0000} {(ePsi <= crit ? "OK" : "FAIL")}");
        log.Line($"implied e^-x = 1 - x*phi, x<=4: max_abs_err={eExp:E3} at x={xExp:0.0000} {(eExp <= crit ? "OK" : "FAIL")}");
        log.Line($"table bytes (phi+psi) = {Tablas.ParaGpu().Length * 4}");
        log.Line($"golden: phi[0]={Tablas.Phi[0]} phi[256]={Tablas.Phi[256]} psi[0]={Tablas.Psi[0]} psi[256]={Tablas.Psi[256]} hash={Hash.Of(Tablas.ParaGpu())}");
    }

    // ---------------------------------------------------------------- N2 / N2b / I1
    private static Globales G(int est, bool d4) { var g = Sustratos.Globales(est); g.Exp = true; g.InfTasa = d4; return g; }

    /// <summary>Integer kernel with E-exp, one season. d4: storm pass on the buckets (excess = runoff), lamina infiltration as a rate.</summary>
    private static double[] TemporadaInt(Celdas c, int est, int dias, int n, bool tira, bool d4)
    {
        c.Acumular();
        var (kn, kd) = Experimentos.K(dias);
        double k = (double)kn / kd;
        int N = (int)Math.Ceiling(n * k - 1e-12);
        var g = G(est, d4);
        long lam0 = c.Lam[0];
        int ns = Sustratos.TormentasCa28[est];
        uint lluviaU = (uint)Math.Round(Sustratos.Lluvia[est] / ns * Sustratos.Mm);
        for (int d = 0; d < dias; d++)
        {
            if (!tira) for (int j = 0; j < ns; j++) if (d == j * dias / ns)
                    {
                        if (d4) for (int i = 0; i < 8; i++) { Nucleo.Tormenta(c, g, lluviaU, i); c.Pend[i] = 0; c.Pend0[i] = 0; } // excess runs off
                        else for (int i = 0; i < 8; i++) c.Lam[i] += (int)lluviaU;
                    }
            Nucleo.Dia(c, g, kn, kd, N, 1, quitarHasta: tira ? 0 : 8);
        }
        return Experimentos.Resumen(c.N, i => c.AccE![i] / 65536.0, i => c.AccT![i] / 65536.0, i => c.AccP![i] / 65536.0, i => c.AccLib![i], tira ? lam0 - c.Lam[0] - c.AccLib![0] : 0);
    }

    private static double[] TemporadaRef(Celdas ci, int est, int dias, int M, bool tira, bool d4)
    {
        var c = new RefCeldas(ci);
        var (kn, kd) = Experimentos.K(dias);
        double k = (double)kn / kd;
        var g = Sustratos.Globales(est);
        double lam0 = c.Lam[0];
        int ns = Sustratos.TormentasCa28[est];
        double lluviaU = Math.Round(Sustratos.Lluvia[est] / ns * Sustratos.Mm);
        double mej = g.MejoraQ / 65536.0;
        for (int d = 0; d < dias; d++)
        {
            if (!tira) for (int j = 0; j < ns; j++) if (d == j * dias / ns)
                        for (int i = 0; i < 8; i++)
                        {
                            if (d4) { double cap = c.Kinf[i] * c.Fcam[i]; cap += cap * mej * c.Cob[i]; double inf = Math.Min(lluviaU, Math.Min(cap, c.Wmax[i] - c.Ws[i])); c.Ws[i] += inf; c.AccI[i] += inf; }
                            else c.Lam[i] += lluviaU;
                        }
            Referencia.Dia(c, g, k, M, tira ? 0 : 8, false, d4);
        }
        return Experimentos.Resumen(c.N, i => c.AccE[i], i => c.AccT[i], i => c.AccP[i], i => c.AccLib[i], tira ? lam0 - c.Lam[0] - c.AccLib[0] : 0);
    }

    /// <summary>I1: a permanent source that infiltrates and percolates (not isolated), the SP-7 hallazgo 4 case.</summary>
    private static Celdas CasoFuente(int sustrato)
    {
        var c = Experimentos.CasoTira(sustrato);
        Sustratos.Poner(c, 0, sustrato); // restores Kinf and Kperc of the source
        c.Ws[0] = c.Wmax[0] << 16;
        return c;
    }

    public static void P8b(Args a, Registro log)
    {
        int[] diasList = { 10, 15, 90 };
        int[] nList = a.Str("n", "1,2,4").Split(',').Select(int.Parse).ToArray();
        log.Line("# N2: E-exp in integers (tables), |total - ref| / max(|ref|, 5 mm) per season and process; criterion <= 0.02 with n = 4");
        log.Line("# ref = Referencia (double, explicit, converged); semantics sp7 = F2 daily event (SP-7); d4 = ADR-0013 D4 (storm pass + lamina infiltration x dt)");
        foreach (bool d4 in new[] { false, true })
        {
            string sem = d4 ? "d4" : "sp7";
            var peor = new Dictionary<(int dias, int n), (double err, string donde)>();
            for (int est = 0; est < 4; est++)
                foreach (int dias in diasList)
                    foreach (var (tira, s) in new List<(bool, int)> { (false, -1), (true, 0), (true, 1), (true, 2) })
                    {
                        Func<Celdas> mk = tira ? () => Experimentos.CasoTira(s) : () => Experimentos.CasosCubo(est, false);
                        var refv = Experimentos.Convergida(M => TemporadaRef(mk(), est, dias, M, tira, d4), out int mRef);
                        foreach (int n in nList)
                        {
                            var v = TemporadaInt(mk(), est, dias, n, tira, d4);
                            for (int i = 0; i < v.Length; i++)
                            {
                                if (tira != (i == v.Length - 1)) continue;
                                double err = Math.Abs(v[i] - refv[i]) / Math.Max(Math.Abs(refv[i]), Experimentos.PisoMm * Sustratos.Mm);
                                var key = (dias, n);
                                string where = $"{Experimentos.Estacion[est]}:{Experimentos.Etiqueta(i, tira, s)} ref={Registro.F(refv[i] / Sustratos.Mm, "0.00")}mm got={Registro.F(v[i] / Sustratos.Mm, "0.00")}mm";
                                if (!peor.TryGetValue(key, out var pw) || err > pw.err) peor[key] = (err, where);
                                if (err > Experimentos.Tol) log.Line($"FAIL {sem} dias={dias} n={n} {where} err={Registro.F(err, "0.0000")}");
                            }
                        }
                        log.Line($"# ref {sem} {Experimentos.Estacion[est]} dias={dias} {(tira ? "tira_" + Sustratos.Nombre[s] : "cubos")} M={mRef}");
                    }
            log.Line($"## N2 {sem}: worst error per (dias, n), E-exp integer");
            foreach (var kv in peor.OrderBy(k => k.Key.n).ThenBy(k => k.Key.dias))
                log.Line($"{sem} dias={kv.Key.dias} exp_int_n={kv.Key.n} N={(int)Math.Ceiling(kv.Key.n * 91.3125 / kv.Key.dias - 1e-12)} worst_err={Registro.F(kv.Value.err, "0.0000")} {(kv.Value.err <= Experimentos.Tol ? "OK" : "FAIL")} at {kv.Value.donde}");
            Ca10c(log, diasList, nList, d4);
        }
        Fuente(log, diasList, a.Int("n-fuente", 4));
    }

    private static void Ca10c(Registro log, int[] diasList, int[] nList, bool d4)
    {
        log.Line($"## N2b CA-10c ({(d4 ? "d4" : "sp7")}): annual P (mm) cover0 / cover1 per substrate, E-exp integer");
        foreach (int dias in diasList)
            foreach (int n in nList)
            {
                var c = Experimentos.CasosCubo(0, true);
                long[] P = new long[8];
                for (int est = 0; est < 4; est++)
                {
                    TemporadaInt(c, est, dias, n, false, d4);
                    for (int i = 0; i < 8; i++) P[i] += c.AccP![i];
                }
                var partes = new List<string>(); bool ok = true;
                for (int s = 0; s < 4; s++)
                {
                    partes.Add($"{Sustratos.Nombre[s]} {Registro.F(P[s * 2] / 40.0 / 65536, "0.0")}/{Registro.F(P[s * 2 + 1] / 40.0 / 65536, "0.0")}");
                    if (P[s * 2 + 1] < P[s * 2]) ok = false;
                }
                log.Line($"{(d4 ? "d4" : "sp7")} dias={dias} n={n} {(ok ? "OK" : "FAIL")} " + string.Join("; ", partes));
            }
    }

    /// <summary>I1: what a permanent source cedes per season (lateral + infiltration), with sp7 and d4 semantics.</summary>
    private static void Fuente(Registro log, int[] diasList, int nFuente)
    {
        log.Line("## I1: permanent source (infiltrates and percolates): mm ceded per season = lam0 - lam_end - E_libre; criterion d4: max/min - 1 <= 0.02");
        for (int est = 0; est < 4; est += 1)
            foreach (int s in new[] { 0, 1, 2 })
                foreach (bool d4 in new[] { false, true })
                {
                    var vals = new List<string>(); var refs = new List<double>(); var ints = new List<double>();
                    foreach (int dias in diasList)
                    {
                        double r = Experimentos.Convergida(M => TemporadaRef(CasoFuente(s), est, dias, M, true, d4), out _)[^1] / Sustratos.Mm;
                        double v = TemporadaInt(CasoFuente(s), est, dias, nFuente, true, d4)[^1] / Sustratos.Mm;
                        refs.Add(r); ints.Add(v);
                        vals.Add($"{dias}d ref={Registro.F(r, "0.0")} int_n{nFuente}={Registro.F(v, "0.0")}");
                    }
                    double spreadR = refs.Max() / refs.Min() - 1, spreadI = ints.Max() / ints.Min() - 1;
                    log.Line($"I1 {(d4 ? "d4 " : "sp7")} {Experimentos.Estacion[est]} {Sustratos.Nombre[s]}: {string.Join(" | ", vals)} spread_ref={Registro.F(spreadR, "0.0000")} spread_int={Registro.F(spreadI, "0.0000")} {(Math.Max(spreadR, spreadI) <= Experimentos.Tol ? "OK" : "FAIL")}");
                }
    }
}
