// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b T1/T2: ¿infiltrar la lluvia al empezar la tormenta (ADR-0013 D4) cambia la escorrentía de ladera frente a F2
// diario, con balance exacto? Fecha: 2026-12-01
// A 1D hillslope of 2 m cells. The surface routing is a toy explicit kinematic wave in whole units of 0.1 L (Manning, CFL
// substeps), not the water solver of ADR-0001: it only gives the lamina a realistic travel time down the slope.
// Options: (a) D4 storm pass + pending rain poured by the hyetograph; (b) per-cell quota spent by the rain of each step;
// (c) F2 once a day on the lamina left (SP-7, A2 block at midnight). (a) and (b) run the soil substeps of A1 (InfTasa).
namespace Base;

public static class Ladera
{
    private const double Unit = 1e-4, Dx = 2, Manning = 0.035;

    public static void Run(Args a, Registro log)
    {
        int L = a.Int("celdas", 200);
        double S = a.Dbl("pendiente", 0.05);
        int dias = a.Int("dias", 15);
        var (kn, kd) = Experimentos.K(dias);
        int N = (int)Math.Ceiling(4 * (double)kn / kd - 1e-12);
        log.Line($"# T1/T2 hillslope: {L} cells x {Dx} m, slope {S}, Manning {Manning}; storm 70 mm (block hyetograph); dias={dias} N={N} soil substeps/day (A1)");

        // T1: the F2 example (limo 50 mm/day, mejora 0.5, cover 0.5, W = 100 of 180, 70 mm)
        {
            var c = new Celdas(1, 1); Sustratos.Poner(c, 0, 2); c.Cob[0] = Nucleo.Q / 2; c.Ws[0] = (uint)(100 * Sustratos.Mm) << 16;
            var g = Sustratos.Globales(0); g.Exp = true; g.InfTasa = true;
            Nucleo.Tormenta(c, g, 70 * Sustratos.Mm, 0);
            double inf = ((c.Ws[0] >> 16) - 100 * Sustratos.Mm) / (double)Sustratos.Mm;
            log.Line($"T1 F2 example: infiltrated={inf} mm pending (excess)={c.Pend[0] / (double)Sustratos.Mm} mm -> {(inf == 62.5 && c.Pend[0] == 300 ? "EXACT" : "DIFFERENT")} (expected 62.5 / 7.5)");
        }

        foreach (int s in new[] { 2, 1 })
            foreach (double cob in new[] { 0.0, 0.5, 1.0 })
                foreach (double horas in new[] { 1.0, 3.0 })
                {
                    var linea = new List<string>();
                    foreach (char op in "abc") linea.Add(Una(op, L, S, s, cob, horas, kn, kd, N));
                    log.Line($"T2 {Sustratos.Nombre[s]} cob={cob:0.0} storm={horas}h | " + string.Join(" | ", linea));
                }
    }

    private static string Una(char op, int L, double S, int sus, double cob, double horas, long kn, long kd, int N)
    {
        var c = new Celdas(L, 1);
        for (int i = 0; i < L; i++)
        {
            Sustratos.Poner(c, i, sus);
            c.Cob[i] = (uint)(cob * Nucleo.Q); c.Tpl[i] = Sustratos.F(cob * 3); c.CobOr[i] = Nucleo.Q / 2;
            c.Ws[i] = (uint)(c.Wmax[i] * 0.55) << 16;
        }
        c.Acumular();
        var g = Sustratos.Globales(0); g.Exp = true; g.InfTasa = op != 'c';
        long t0 = c.Total();
        int pasos = (int)Math.Round(horas * 60);
        uint lluvia = 70 * (uint)Sustratos.Mm;
        uint dtQ = (uint)Nucleo.DtQ(kn, kd, N);
        var cupo = new uint[L];
        long salida = 0, lluviaTotal = (long)lluvia * L;
        var carry = new double[L];
        for (int k = 0; k < 1440; k++)
        {
            if (k < pasos)
                for (int i = 0; i < L; i++)
                {
                    uint r = (uint)((long)lluvia * (k + 1) / pasos - (long)lluvia * k / pasos);
                    if (op == 'a') { if (k == 0) Nucleo.Tormenta(c, g, lluvia, i); Nucleo.Verter(c, i, (uint)k, (uint)pasos); }
                    else if (op == 'b')
                    {
                        if (k == 0) { uint cap = MulCap(c, g, i); cupo[i] = cap; }
                        uint hueco = ((c.Wmax[i] << 16) - c.Ws[i]) >> 16;
                        uint ir = Math.Min(r, Math.Min(cupo[i], hueco));
                        cupo[i] -= ir; c.Ws[i] += ir << 16; c.AccI![i] += (long)ir << 16; c.Lam[i] += (int)(r - ir);
                    }
                    else c.Lam[i] += (int)r;
                }
            salida += Rutear(c, S, 60, carry);
            // A1 calendar: substep j at step floor(j*1440/N)
            if (op != 'c' && IsSoilStep(k, N)) Nucleo.Subpaso(c, g, dtQ, false, 1);
        }
        long infTormenta = 0; for (int i = 0; i < L; i++) infTormenta += c.AccI![i];
        double latDia = c.Lam.Sum(v => (double)v);
        if (op == 'c') Nucleo.Dia(c, g, kn, kd, N, 1); // A2 block at midnight: F2 on the lamina left, then the substeps
        long inf = 0, et = 0; for (int i = 0; i < L; i++) { inf += c.AccI![i]; et += c.AccE![i] + c.AccT![i] + c.AccP![i] + (c.AccLib![i] << 16); }
        long bal = t0 + (lluviaTotal << 16) - (salida << 16) - et - c.Total();
        double mm(double u) => u / Sustratos.Mm / L;
        return $"{op}: runoff={mm(salida):0.0} infiltrated={mm(inf / 65536.0):0.0} (by 24h {mm(infTormenta / 65536.0):0.0}) lamina_24h={mm(latDia):0.0} balance_f={bal}";
    }

    private static uint MulCap(Celdas c, Globales g, int i)
    {
        uint cap = Nucleo.MulQ(c.Kinf[i], c.Fcam[i]);
        cap += Nucleo.MulQ(Nucleo.MulQ(cap, (uint)g.MejoraQ), c.Cob[i]);
        return cap >> 16;
    }

    public static bool IsSoilStep(long paso, int N)
    {
        long d = paso % 1440;
        // substep j runs at step floor(j * 1440 / N): is d one of them?
        long j = (d * N + 1439) / 1440; // smallest j with j*1440/N >= d
        return j < N && j * 1440 / N == d;
    }

    /// <summary>Kinematic wave downslope, whole units; the last cell drains out of the slope. Returns units out.</summary>
    private static long Rutear(Celdas c, double S, double dt, double[] carry)
    {
        int L = c.N; long fuera = 0;
        double area = Dx * Dx, sq = Math.Sqrt(S);
        double hmax = 0; for (int i = 0; i < L; i++) hmax = Math.Max(hmax, c.Lam[i] * Unit / area);
        double vmax = Math.Pow(Math.Max(hmax, 1e-6), 2.0 / 3) * sq / Manning;
        int n = Math.Max(1, (int)Math.Ceiling(dt / (0.7 * Dx / (5.0 / 3 * vmax))));
        double dts = dt / n;
        var mv = new int[L];
        for (int s = 0; s < n; s++)
        {
            for (int i = 0; i < L; i++)
            {
                double h = c.Lam[i] * Unit / area;
                double q = Math.Pow(h, 5.0 / 3) * sq / Manning * Dx * dts / Unit + carry[i]; // units across the downslope face
                int m = (int)Math.Min(c.Lam[i], Math.Floor(q));
                carry[i] = m == (int)Math.Floor(q) ? q - m : 0;
                mv[i] = m;
            }
            for (int i = 0; i < L; i++) { c.Lam[i] -= mv[i]; if (i + 1 < L) c.Lam[i + 1] += mv[i]; else fuera += mv[i]; }
        }
        return fuera;
    }
}
