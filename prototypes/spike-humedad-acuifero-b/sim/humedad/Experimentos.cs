// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7 humedad y acuífero (M1, M1b, M2, M6, M7, M8). Fecha: 2026-12-01
namespace Base;

public static class Experimentos
{
    internal static readonly string[] Estacion = { "primavera", "verano", "otono", "invierno" };
    internal const double Tol = 0.02;          // tolerancia_balance_frac (hypothesis of partida/tiempo)
    internal const double PisoMm = 5;          // [PREGUNTA: aplicada la recomendada] floor of the invariant

    internal static (long kn, long kd) K(int dias) => (1461, 16L * dias);

    // ---------------------------------------------------------------- M1 / M1b
    // Cells of the case grid: 8 isolated buckets (4 substrates x cover 0/1), 1 pond, and lateral strips (grava, arena, limo).
    internal const int Largo = 40;

    internal static Celdas CasosCubo(int estacion, bool anual)
    {
        var c = new Celdas(9, 1);
        for (int s = 0; s < 4; s++)
            for (int v = 0; v < 2; v++)
            {
                int i = s * 2 + v;
                Sustratos.Poner(c, i, s);
                c.Klat[i] = 0;
                c.Cob[i] = (uint)(v * Nucleo.Q); c.Tpl[i] = Sustratos.F(v * 3);
                c.Ws[i] = (uint)(c.Wmax[i] * (anual ? 0.10 : 0.75)) << 16;
            }
        Sustratos.Poner(c, 8, 2); c.Klat[8] = 0; c.CobOr[8] = Nucleo.Q / 2;
        c.Lam[8] = estacion == 1 ? 80 * Sustratos.Mm : 30 * Sustratos.Mm; // a pond that may dry out in the season
        c.Ws[8] = c.Wmax[8] << 16;
        return c;
    }

    internal static Celdas CasoTira(int sustrato)
    {
        var c = new Celdas(Largo, 1);
        for (int i = 0; i < Largo; i++) { Sustratos.Poner(c, i, sustrato); c.Ws[i] = (c.Wmax[i] / 10) << 16; }
        c.Lam[0] = 2_000_000_000; c.Ws[0] = c.Wmax[0] << 16;
        c.Kperc[0] = 0; c.Kinf[0] = 0; // isolate F7: under permanent water F2 (event) refills what P (rate) drains, which depends on dias_por_estacion // permanent water
        return c;
    }

    private sealed record Totales(double[] Por);

    // Integer kernel: one season, totals per process. Storms: CA-28 days, rain added to the lamina before the day step.
    internal static double[] TemporadaInt(Celdas c, int est, int dias, int n, bool tira)
    {
        c.Acumular();
        var (kn, kd) = K(dias);
        double k = (double)kn / kd;
        int N = n == 0 ? 1 : (int)Math.Ceiling(n * k - 1e-12);
        var g = Sustratos.Globales(est);
        long lam0 = c.Lam[0];
        int ns = Sustratos.TormentasCa28[est];
        for (int d = 0; d < dias; d++)
        {
            if (!tira) for (int j = 0; j < ns; j++) if (d == j * dias / ns) Lluvia(c, Sustratos.Lluvia[est] / ns);
            Nucleo.Dia(c, g, kn, kd, N, 1, quitarHasta: tira ? 0 : 8);
        }
        return Resumen(c.N, i => c.AccE![i] / 65536.0, i => c.AccT![i] / 65536.0, i => c.AccP![i] / 65536.0, i => c.AccLib![i], tira ? lam0 - c.Lam[0] - c.AccLib![0] : 0);
    }

    internal static void Lluvia(Celdas c, double mm)
    {
        for (int i = 0; i < 8; i++) c.Lam[i] += (int)Math.Round(mm * Sustratos.Mm);
    }

    internal static double[] TemporadaRef(Celdas ci, int est, int dias, int M, bool tira, bool exp = false)
    {
        var c = new RefCeldas(ci);
        var (kn, kd) = K(dias);
        double k = (double)kn / kd;
        var g = Sustratos.Globales(est);
        double lam0 = c.Lam[0];
        int ns = Sustratos.TormentasCa28[est];
        for (int d = 0; d < dias; d++)
        {
            if (!tira) for (int j = 0; j < ns; j++) if (d == j * dias / ns) for (int i = 0; i < 8; i++) c.Lam[i] += Math.Round(Sustratos.Lluvia[est] / ns * Sustratos.Mm);
            Referencia.Dia(c, g, k, M, tira ? 0 : 8, exp);
        }
        return Resumen(c.N, i => c.AccE[i], i => c.AccT[i], i => c.AccP[i], i => c.AccLib[i], tira ? lam0 - c.Lam[0] - c.AccLib[0] : 0);
    }

    // Vector: per bucket case E,T,P (8 x 3), pond lib, lateral (strip) -> flat
    internal static double[] Resumen(int n, Func<int, double> e, Func<int, double> t, Func<int, double> p, Func<int, double> lib, double lat)
    {
        var r = new List<double>();
        for (int i = 0; i < Math.Min(n, 8); i++) { r.Add(e(i)); r.Add(t(i)); r.Add(p(i)); }
        r.Add(n > 8 ? lib(8) : 0);
        r.Add(lat);
        return r.ToArray();
    }

    internal static double[] Convergida(Func<int, double[]> run, out int mFinal)
    {
        int m = 32;
        var prev = run(m);
        while (true)
        {
            var next = run(m * 2);
            bool ok = true;
            for (int i = 0; i < prev.Length; i++)
                if (Math.Abs(next[i] - prev[i]) > Tol / 10 * Math.Max(Math.Abs(next[i]), PisoMm * Sustratos.Mm)) ok = false;
            m *= 2;
            if (ok || m >= 8192) { mFinal = m; return next; }
            prev = next;
        }
    }

    internal static string Etiqueta(int idx, bool tira, int sustratoTira)
    {
        if (tira) return $"lateral_{Sustratos.Nombre[sustratoTira]}";
        if (idx < 24) return $"{Sustratos.Nombre[idx / 6]}_cob{(idx / 3) % 2}_{"ETP"[idx % 3]}";
        return idx == 24 ? "charca_Elib" : "lateral";
    }

    public static void P8(Args a, Registro log)
    {
        int[] diasList = { 10, 15, 90 };
        int[] nList = { 0, 1, 2, 4, 8 }; // 0 = one explicit step per game day
        log.Line("# M1: |total - ref| / max(|ref|, 5 mm) per season; criterion <= 0.02. n = substeps per natural day (N = ceil(n*k) per game day); n=0: 1 step per game day");
        var peor = new Dictionary<(int dias, int n), (double err, string donde)>();
        for (int est = 0; est < 4; est++)
            foreach (int dias in diasList)
            {
                var casos = new List<(bool tira, int s)> { (false, -1), (true, 0), (true, 1), (true, 2) };
                foreach (var (tira, s) in casos)
                {
                    Func<Celdas> mk = tira ? () => CasoTira(s) : () => CasosCubo(est, false);
                    var refv = Convergida(M => TemporadaRef(mk(), est, dias, M, tira), out int mRef);
                    foreach (int nn in nList.Concat(new[] { -1, -2, -4 }))
                    {
                        // n < 0: exponential bucket in double with |n| substeps per natural day (lateral explicit)
                        int n = nn;
                        double[] v;
                        if (nn < 0) { int N = (int)Math.Ceiling(-nn * (91.3125 / dias) - 1e-12); v = TemporadaRef(mk(), est, dias, N, tira, true); }
                        else v = TemporadaInt(mk(), est, dias, n, tira);
                        for (int i = 0; i < v.Length; i++)
                        {
                            if (tira && i != v.Length - 1) continue;
                            if (!tira && i == v.Length - 1) continue;
                            double err = Math.Abs(v[i] - refv[i]) / Math.Max(Math.Abs(refv[i]), PisoMm * Sustratos.Mm);
                            var key = (dias, n);
                            if (!peor.TryGetValue(key, out var pw) || err > pw.err) peor[key] = (err, $"{Estacion[est]}:{Etiqueta(i, tira, s)} ref={Registro.F(refv[i] / Sustratos.Mm, "0.00")}mm got={Registro.F(v[i] / Sustratos.Mm, "0.00")}mm");
                            if (err > Tol) log.Line($"FAIL dias={dias} n={n} {Estacion[est]} {Etiqueta(i, tira, s)} ref={Registro.F(refv[i] / Sustratos.Mm, "0.000")} got={Registro.F(v[i] / Sustratos.Mm, "0.000")} err={Registro.F(err, "0.0000")}");
                        }
                    }
                    log.Line($"# ref {Estacion[est]} dias={dias} {(tira ? "tira_" + Sustratos.Nombre[s] : "cubos")} converged at M={mRef} substeps/game day");
                }
            }
        log.Line("## worst error per (dias, n)");
        foreach (var kv in peor.OrderBy(k => k.Key.n).ThenBy(k => k.Key.dias))
            log.Line($"dias={kv.Key.dias} {(kv.Key.n < 0 ? "exp_n=" + (-kv.Key.n) : "n=" + kv.Key.n)} N={(kv.Key.n == 0 ? 1 : (int)Math.Ceiling(Math.Abs(kv.Key.n) * 91.3125 / kv.Key.dias - 1e-12))} worst_err={Registro.F(kv.Value.err, "0.0000")} {(kv.Value.err <= Tol ? "OK" : "FAIL")} at {kv.Value.donde}");

        Acuifero(log);
        Ca10c(log, diasList, nList);
    }

    // F5 isolated: exact vs explicit substeps vs fine reference. 50 ha tramo, Vmax 500 m3/ha, V0 0.3, inflow 0.2 mm/natural day.
    private static void Acuifero(Registro log)
    {
        log.Line("## M1 aquifer (F5): season D vs reference; floor 5 mm over the tramo");
        long celdas = 125_000;
        long v0 = (long)(0.3 * 500 * 50 * 10_000); // m3 -> 0.1 L: x10000
        long pDia = (long)(0.2 * Sustratos.Mm * celdas);
        foreach (double kd in new[] { 0.01, 0.05 })
            foreach (int dias in new[] { 10, 15, 90 })
            {
                double k = 91.3125 / dias;
                // reference: analytic continuous solution of dV/dt = p - kd V over the season (equals the converged one)
                double T = 91.3125, pr = pDia;
                double vEnd = v0 * Math.Exp(-kd * T) + pr / kd * (1 - Math.Exp(-kd * T));
                double dRef = v0 + pr * T - vEnd;
                double piso = PisoMm * Sustratos.Mm * celdas;
                var linea = new List<string>();
                long v = v0, dEx = 0;
                for (int d = 0; d < dias; d++) dEx += Nucleo.AcuiferoExacto(ref v, (long)Math.Round(pDia * k), kd, k);
                linea.Add($"exacta err={Registro.F(Math.Abs(dEx - dRef) / Math.Max(dRef, piso), "0.000000")}");
                foreach (int n in new[] { 0, 1, 2, 4 })
                {
                    int N = n == 0 ? 1 : (int)Math.Ceiling(n * k - 1e-12);
                    long vs = v0, ds = 0;
                    for (int d = 0; d < dias; d++) ds += Nucleo.AcuiferoSubpasos(ref vs, (long)Math.Round(pDia * k), kd, k, N);
                    double err = Math.Abs(ds - dRef) / Math.Max(dRef, piso);
                    linea.Add($"n={n}(N={N}) err={Registro.F(err, "0.0000")}{(err > Tol ? "!" : "")}");
                }
                log.Line($"k={kd} dias={dias} D_ref={Registro.F(dRef / Sustratos.Mm / celdas, "0.00")}mm " + string.Join(" ", linea));
            }
    }

    // M1b: CA-10c, a year with carry-over; percolation with cover 1 >= cover 0 per substrate and method.
    private static void Ca10c(Registro log, int[] diasList, int[] nList)
    {
        log.Line("## M1b CA-10c: annual P (mm) cover0 / cover1 per substrate");
        foreach (int dias in diasList)
            foreach (int n in nList)
            {
                var c = CasosCubo(0, true);
                long[] P = new long[8];
                for (int est = 0; est < 4; est++)
                {
                    TemporadaIntSinReset(c, est, dias, n);
                    for (int i = 0; i < 8; i++) P[i] += c.AccP![i];
                }
                var partes = new List<string>(); bool ok = true;
                for (int s = 0; s < 4; s++)
                {
                    partes.Add($"{Sustratos.Nombre[s]} {Registro.F(P[s * 2] / 40.0 / 65536, "0.0")}/{Registro.F(P[s * 2 + 1] / 40.0 / 65536, "0.0")}");
                    if (P[s * 2 + 1] < P[s * 2]) ok = false;
                }
                log.Line($"dias={dias} n={n} {(ok ? "OK" : "FAIL")} " + string.Join("; ", partes));
            }
    }

    private static void TemporadaIntSinReset(Celdas c, int est, int dias, int n) => TemporadaInt(c, est, dias, n, false);

    // ---------------------------------------------------------------- M2 / M6 / M8
    public static void Cpu(Args a, Registro log)
    {
        int size = a.Int("size", 2000);
        uint seed = a.UInt("seed", 7);
        int dias = a.Int("dias", 15);
        var (kn, kd) = K(dias);
        var subs = a.Str("subpasos", "7,13").Split(',').Select(int.Parse).ToArray();
        var hilos = a.Str("hilos", "1,8,16").Split(',').Select(int.Parse).ToArray();
        int reps = a.Int("reps", 3);
        var g = Sustratos.Globales(1);
        // determinism + balance: one storm day of 10 mm on the whole map, for each thread count
        foreach (int N in subs)
            foreach (int h in hilos)
            {
                var c = Campo.Crear(size, size, seed, 10);
                c.Acumular();
                long t0 = c.Total();
                Nucleo.Dia(c, g, kn, kd, N, h);
                long sal = 0;
                for (int i = 0; i < c.N; i++) sal += c.AccE![i] + c.AccT![i] + c.AccP![i] + (c.AccLib![i] << 16);
                long bal = t0 - sal - c.Total();
                log.Line($"hash size={size} dias={dias} N={N} hilos={h} hash={Campo.HashEstado(c)} balance_u={bal}");
            }
        if (a.Flag("solo-hash")) return;
        foreach (int N in subs)
            foreach (int h in hilos)
            {
                var c = Campo.Crear(size, size, seed, 10);
                var m = Banco.Medir($"dia size={size} N={N} hilos={h}", () => Nucleo.Dia(c, g, kn, kd, N, h), 1, reps);
                log.Line(m + $" ms_per_substep={Registro.F(m.MedianaMs / N, "0.00")}");
            }
        var c2 = Campo.Crear(size, size, seed, 10);
        Nucleo.Dia(c2, g, kn, kd, subs[0], hilos[^1]);
        log.Line(Banco.Medir("sumas_por_trozo", () => Campo.SumasPorTrozo(c2), 1, reps).ToString());
        long vv = 75_000_000;
        log.Line(Banco.Medir("acuifero_exacto_x64_tramos", () => { for (int i = 0; i < 64; i++) Nucleo.AcuiferoExacto(ref vv, 1_000_000, 0.01, 6.0875); }, 1, reps).ToString());
    }

    // ---------------------------------------------------------------- M7
    public static void Anio(Args a, Registro log)
    {
        int size = a.Int("size", 500);
        int dias = a.Int("dias", 15);
        int n = a.Int("n", 2);
        var (kn, kd) = K(dias);
        int N = (int)Math.Ceiling(n * (double)kn / kd - 1e-12);
        var c = Campo.Crear(size, size, a.UInt("seed", 7), 0);
        int cw = (size + 15) / 16, ch = cw, trozos = cw * ch;
        var wPrev = new uint[c.N]; var lPrev = new int[c.N];
        var frac = new List<double>();
        var porEst = new List<double>[4];
        for (int est = 0; est < 4; est++)
        {
            porEst[est] = new List<double>();
            var g = Sustratos.Globales(est);
            int ns = Sustratos.TormentasCa28[est];
            for (int d = 0; d < dias; d++)
            {
                Array.Copy(c.Ws, wPrev, c.N); Array.Copy(c.Lam, lPrev, c.N);
                for (int j = 0; j < ns; j++) if (d == j * dias / ns) for (int i = 0; i < c.N; i++) c.Lam[i] += (int)Math.Round(Sustratos.Lluvia[est] / ns * Sustratos.Mm);
                Nucleo.Dia(c, g, kn, kd, N, 16, quitarHasta: c.N);
                var activo = new bool[trozos];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int i = y * size + x;
                        if (c.Ws[i] != wPrev[i] || c.Lam[i] != lPrev[i]) activo[(y / 16) * cw + x / 16] = true;
                    }
                double f = activo.Count(b => b) / (double)trozos;
                frac.Add(f); porEst[est].Add(f);
            }
            log.Line($"{Estacion[est]}: active chunks median={Registro.F(100 * Banco.Mediana(porEst[est]), "0.0")}% min={Registro.F(100 * porEst[est].Min(), "0.0")}% max={Registro.F(100 * porEst[est].Max(), "0.0")}%");
        }
        log.Line($"year: active chunks median={Registro.F(100 * Banco.Mediana(frac), "0.0")}% min={Registro.F(100 * frac.Min(), "0.0")}% (criterion for C: median < 25 %)");
        int cambianW = 0;
        for (int i = 0; i < c.N; i++) if (c.Ws[i] >= 1u << 16) cambianW++;
        log.Line($"cells with W>=1 u at year end: {Registro.F(100.0 * cambianW / c.N, "0.0")}%");
    }
}
