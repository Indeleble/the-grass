// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7 humedad y acuífero; SP-7b añade la infiltración D4 de ADR-0013. Fecha: 2026-12-01
// Double-precision mirror of Nucleo (no rounding), used as the converged reference of rule 17 (fine substeps).
namespace Base;

public sealed class RefCeldas
{
    public readonly int W, H, N;
    public readonly double[] Wmax, Wc, Wsec, Kinf, Kperc, Klat, Cob, CobOr, Tpl, Fcam;
    public readonly double[] Ws, Lam, W1, L1;
    public readonly double[] AccE, AccT, AccP, AccLib, AccI;

    public RefCeldas(Celdas c)
    {
        W = c.W; H = c.H; N = c.N;
        double[] D(uint[] a, double s) => a.Select(v => v * s).ToArray();
        const double f = 1.0 / Nucleo.Q;
        const double q = 1.0 / Nucleo.Q;
        Wmax = D(c.Wmax, 1); Wc = D(c.Wc, 1); Wsec = D(c.Wsec, 1); Kinf = D(c.Kinf, f); Kperc = D(c.Kperc, f); Klat = D(c.Klat, f);
        Cob = D(c.Cob, q); CobOr = D(c.CobOr, q); Tpl = D(c.Tpl, f); Fcam = D(c.Fcam, q);
        Ws = D(c.Ws, f); Lam = c.Lam.Select(v => (double)v).ToArray();
        W1 = new double[N]; L1 = new double[N];
        AccE = new double[N]; AccT = new double[N]; AccP = new double[N]; AccLib = new double[N]; AccI = new double[N];
    }
}

public static class Referencia
{
    public static void Dia(RefCeldas c, Globales g, double k, int substeps, int quitarHasta, bool exponencial = false, bool infTasa = false)
    {
        double dt = k / substeps;
        double et0 = g.Et0, so = g.SombraQ / 65536.0, ftr = g.FtrQ / 65536.0, mej = g.MejoraQ / 65536.0;
        for (int s = 0; s < substeps; s++)
        {
            for (int i = 0; i < c.N; i++)
            {
                double w = c.Ws[i], lam = c.Lam[i], wmax = c.Wmax[i];
                if (s == 0 && !infTasa)
                {
                    double cap = c.Kinf[i] * c.Fcam[i];
                    cap += cap * mej * c.Cob[i];
                    double inf = Math.Min(lam, Math.Min(cap, wmax - w));
                    lam -= inf; w += inf; c.AccI[i] += inf;
                    if (i < quitarHasta) lam = 0;
                }
                if (infTasa && lam > 0)
                {
                    // SP-7b, ADR-0013 D4: lamina infiltration as a slow rate (x dt)
                    double cap = c.Kinf[i] * c.Fcam[i]; cap += cap * mej * c.Cob[i];
                    double inf = Math.Min(lam, Math.Min(cap * dt, wmax - w));
                    lam -= inf; w += inf; c.AccI[i] += inf;
                }
                if (exponencial) { Exponencial(c, i, w, lam, et0, so, ftr, dt); continue; }
                double cob = lam > 0 ? 0 : c.Cob[i];
                double hq = w / wmax, e = 0;
                if (lam > 0) { double lib = Math.Min(lam, et0 * (1 - so * c.CobOr[i]) * dt); lam -= lib; c.AccLib[i] += lib; }
                else e = Math.Min(et0 * (1 - so * cob) * hq * dt, w);
                double ahorro = et0 * so * cob * hq * dt;
                double t = Math.Min(c.Tpl[i] * dt, Math.Min(ftr * ahorro, w - e));
                double wc = c.Wc[i], p = 0;
                if (w > wc && w - e - t > wc) p = Math.Min(w - e - t - wc, c.Kperc[i] * (w - wc) / (wmax - wc) * dt);
                c.W1[i] = w - e - t - p; c.L1[i] = lam;
                c.AccE[i] += e; c.AccT[i] += t; c.AccP[i] += p;
            }
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    int i = y * c.W + x;
                    double net = 0;
                    if (x > 0) net += Q2(c, i - 1, i, dt) - Q2(c, i, i - 1, dt);
                    if (x < c.W - 1) net += Q2(c, i + 1, i, dt) - Q2(c, i, i + 1, dt);
                    if (y > 0) net += Q2(c, i - c.W, i, dt) - Q2(c, i, i - c.W, dt);
                    if (y < c.H - 1) net += Q2(c, i + c.W, i, dt) - Q2(c, i, i + c.W, dt);
                    if (c.L1[i] > 0) { c.Lam[i] = c.L1[i] + net; c.Ws[i] = c.W1[i]; }
                    else { c.Ws[i] = c.W1[i] + net; c.Lam[i] = 0; }
                }
        }
    }

    // Candidate method: per substep, the bucket (E, T, P) as a linear ODE with coefficients frozen at the substep start,
    // solved exactly: dW/dt = -lambda W + mu. Fluxes are the integrals of their rates; clipped so W stays >= Wc under P.
    private static void Exponencial(RefCeldas c, int i, double w, double lam, double et0, double so, double ftr, double dt)
    {
        double wmax = c.Wmax[i], wc = c.Wc[i];
        double cob = lam > 0 ? 0 : c.Cob[i];
        if (lam > 0) { double lib = Math.Min(lam, et0 * (1 - so * c.CobOr[i]) * dt); lam -= lib; c.AccLib[i] += lib; }
        double alfa = lam > 0 ? 0 : et0 * (1 - so * cob) / wmax;
        double g0 = et0 * so * cob / wmax;
        double gamma = 0, tau = 0;
        if (c.Tpl[i] <= ftr * g0 * w) tau = c.Tpl[i]; else gamma = ftr * g0;
        double beta = w > wc ? c.Kperc[i] / (wmax - wc) : 0;
        double lambda = alfa + gamma + beta, mu = beta * wc - tau;
        double integ;
        if (lambda * dt < 1e-12) integ = w * dt + mu * dt * dt / 2;
        else { double winf = mu / lambda; integ = winf * dt + (w - winf) * (1 - Math.Exp(-lambda * dt)) / lambda; }
        integ = Math.Max(0, integ);
        double e = alfa * integ, t = gamma * integ + tau * dt, p = beta * (integ - wc * dt);
        e = Math.Min(e, w); t = Math.Min(t, w - e); p = Math.Max(0, Math.Min(p, w - e - t - wc));
        c.W1[i] = w - e - t - p; c.L1[i] = lam;
        c.AccE[i] += e; c.AccT[i] += t; c.AccP[i] += p;
    }

    private static double Hs(RefCeldas c, int i) => c.L1[i] > 0 ? 1.0 : c.W1[i] / c.Wmax[i];

    private static double Q2(RefCeldas c, int a, int b, double dt)
    {
        if (c.L1[b] > 0) return 0;
        double ha = Hs(c, a), hb = Hs(c, b);
        if (ha <= hb) return 0;
        double avail = c.L1[a] > 0 ? c.L1[a] : Math.Max(0, c.W1[a] - c.Wsec[a]);
        return Math.Min(c.Klat[b] * (ha - hb) * dt, Math.Min(avail / 4, (c.Wmax[b] - c.W1[b]) / 4));
    }
}
