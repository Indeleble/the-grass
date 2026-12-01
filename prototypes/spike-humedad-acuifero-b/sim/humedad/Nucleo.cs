// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b (docs/30-investigacion/spike-humedad-acuifero-b.md), sobre el núcleo de SP-7. Fecha: 2026-12-01
// Integer kernel of hydrology F2/F3/F4/F7 (the CPU twin of godot/humedad.glsl).
// Units: the lamina is the water solver's 0.1 L per 2 m cell ("u", 1 mm = 40 u). Soil water W and every soil rate are in
// fine units "f" = u / 65536. Fractions are Q16. Products are (a < 2^32) x (Q16) >> 16 and must fit 32 bits (GPU: umulExtended).
// SP-7b adds, behind flags in Globales:
//  - Exp: the exponential bucket (E-exp) in integers: E, T, P are the explicit formulas evaluated at the mean moisture of the
//    substep Wbar = W phi(x) + mu dt psi(x) (Tablas), with the frozen coefficients of Referencia.Exponencial.
//  - InfTasa: ADR-0013 D4. No daily F2 event on the lamina; a cell with lamina infiltrates min(lamina, capacity x dt, room) in
//    every substep (whole u, remainder per cell). Rain is infiltrated by the storm pass (Tormenta) and only the excess is left
//    as pending rain, poured into the lamina by the hyetograph (Verter).
namespace Base;

public sealed class Globales
{
    public int Et0;          // u per natural day
    public int SombraQ;      // sombra_veg = sombra_orilla, Q16
    public int FtrQ;         // f_transpiracion_max, Q16
    public int MejoraQ;      // mejora_veg, Q16
    public bool Exp;         // SP-7b: exponential bucket with the integer tables
    public bool InfTasa;     // SP-7b: ADR-0013 D4 (lamina infiltration as a slow rate; storm by Tormenta)
    public uint Flags => (Exp ? 1u : 0u) | (InfTasa ? 2u : 0u);
}

public sealed class Celdas
{
    public readonly int W, H, N;
    public readonly uint[] Wmax, Wc, Wsec, Kinf, Kperc, Klat;
    public readonly uint[] Cob, CobOr, Tpl, Fcam;
    public readonly uint[] Ws, RestoLib, RestoInf, Pend, Pend0;
    public readonly int[] Lam;
    public readonly uint[] W1, Hs1, Av, Hu, Pday;
    public readonly int[] L1;
    public long[]? AccE, AccT, AccP, AccLib, AccI;

    public Celdas(int w, int h)
    {
        W = w; H = h; N = w * h;
        Wmax = new uint[N]; Wc = new uint[N]; Wsec = new uint[N]; Kinf = new uint[N]; Kperc = new uint[N]; Klat = new uint[N];
        Cob = new uint[N]; CobOr = new uint[N]; Tpl = new uint[N]; Fcam = new uint[N];
        Ws = new uint[N]; RestoLib = new uint[N]; RestoInf = new uint[N]; Pend = new uint[N]; Pend0 = new uint[N]; Lam = new int[N];
        W1 = new uint[N]; Hs1 = new uint[N]; Av = new uint[N]; Hu = new uint[N]; Pday = new uint[N]; L1 = new int[N];
    }

    public void Acumular()
    {
        AccE = new long[N]; AccT = new long[N]; AccP = new long[N]; AccLib = new long[N]; AccI = new long[N];
    }

    /// <summary>Soil + lamina + pending rain in f.</summary>
    public long Total()
    {
        long t = 0;
        for (int i = 0; i < N; i++) t += (long)Ws[i] + ((long)Lam[i] << 16) + ((long)Pend[i] << 16);
        return t;
    }
}

public static class Nucleo
{
    public const int Q = 65536;
    public const uint PQuantum = 4096;
    public const int BandaFilas = 16;
    public const uint LamTope = 32767;

    public static uint MulQ(uint a, uint q) => (uint)(((ulong)a * q) >> 16);

    public static long DtQ(long kn, long kd, int substeps) => kn * Q / (substeps * kd);

    /// <summary>One game day as a block: N substeps (A2 / SP-7). Pday gets the day's percolation.</summary>
    public static void Dia(Celdas c, Globales g, long kn, long kd, int substeps, int hilos, int quitarHasta = 0)
    {
        long dt = DtQ(kn, kd, substeps);
        if (dt > 10L * Q) throw new ArgumentException("substep longer than 10 natural days");
        if (g.InfTasa && dt > Q) throw new ArgumentException("InfTasa needs substeps of at most one natural day");
        Array.Clear(c.Pday);
        for (int s = 0; s < substeps; s++) Subpaso(c, g, (uint)dt, s == 0, hilos, quitarHasta);
    }

    /// <summary>One substep of length dtQ (Q16 natural days): vertical then lateral. `primero` = F2 event (only without InfTasa).</summary>
    public static void Subpaso(Celdas c, Globales g, uint dtQ, bool primero, int hilos, int quitarHasta = 0)
    {
        int bandas = (c.H + BandaFilas - 1) / BandaFilas;
        var po = new ParallelOptions { MaxDegreeOfParallelism = hilos };
        if (hilos == 1) for (int b = 0; b < bandas; b++) Vertical(c, g, dtQ, primero, quitarHasta, b);
        else Parallel.For(0, bandas, po, b => Vertical(c, g, dtQ, primero, quitarHasta, b));
        if (hilos == 1) for (int b = 0; b < bandas; b++) Lateral(c, dtQ, b);
        else Parallel.For(0, bandas, po, b => Lateral(c, dtQ, b));
    }

    private static void Vertical(Celdas c, Globales g, uint dtQ, bool primero, int quitar, int banda)
    {
        int y0 = banda * BandaFilas, y1 = Math.Min(c.H, y0 + BandaFilas);
        for (int i = y0 * c.W; i < y1 * c.W; i++) VerticalCelda(c, g, dtQ, primero, quitar, i);
    }

    private static uint Capacidad(Celdas c, Globales g, int i)
    {
        uint cap = MulQ(c.Kinf[i], c.Fcam[i]);
        return cap + MulQ(MulQ(cap, (uint)g.MejoraQ), c.Cob[i]);
    }

    // Kept branch-for-branch identical to vertical() in godot/humedad.glsl.
    private static void VerticalCelda(Celdas c, Globales g, uint dtQ, bool primero, int quitar, int i)
    {
        uint w = c.Ws[i], wmaxU = c.Wmax[i], wmax = wmaxU << 16;
        uint lam = (uint)c.Lam[i];
        if (primero && !g.InfTasa)
        {
            uint inf = Math.Min(lam, Math.Min(Capacidad(c, g, i), wmax - w) >> 16);
            lam -= inf; w += inf << 16;
            if (c.AccI != null) c.AccI[i] += (long)inf << 16;
            if (i < quitar) lam = 0;
        }
        if (g.InfTasa && lam > 0)
        {
            uint dem = MulQ(Capacidad(c, g, i), dtQ) + c.RestoInf[i];
            uint inf = Math.Min(lam, Math.Min(dem >> 16, (wmax - w) >> 16));
            c.RestoInf[i] = inf == dem >> 16 ? dem & 0xFFFF : 0;
            lam -= inf; w += inf << 16;
            if (c.AccI != null) c.AccI[i] += (long)inf << 16;
        }
        uint cob = lam > 0 ? 0 : c.Cob[i];
        uint et0 = (uint)g.Et0 << 16;
        uint wc = c.Wc[i] << 16;
        uint hq, wref = w; // wref: moisture that drives P (start of the substep, or the mean with Exp)
        bool tauRama = false;
        if (g.Exp)
        {
            // frozen coefficients (per natural day, Q16): alfa (E), gamma (T linear) or tau (T constant), beta (P)
            uint alfa = lam > 0 ? 0u : MulQ(et0, (uint)Q - MulQ((uint)g.SombraQ, cob)) / wmaxU;
            uint gamma = MulQ((uint)g.FtrQ, MulQ(et0, MulQ((uint)g.SombraQ, cob)) / wmaxU);
            uint tau = 0;
            if (c.Tpl[i] <= MulQ(w, gamma)) { tau = c.Tpl[i]; gamma = 0; tauRama = true; }
            uint beta = w > wc ? c.Kperc[i] / (wmaxU - c.Wc[i]) : 0u;
            uint x = MulQ(alfa + gamma + beta, dtQ);
            uint phi = Tablas.Mirar(Tablas.Phi, x, false), psi = Tablas.Mirar(Tablas.Psi, x, true);
            uint bw = MulQ(wc, beta);
            uint wbar = MulQ(w, phi);
            if (bw >= tau) wbar += MulQ(MulQ(bw - tau, dtQ), psi);
            else { uint d = MulQ(MulQ(tau - bw, dtQ), psi); wbar = wbar > d ? wbar - d : 0u; }
            if (wbar > wmax) wbar = wmax;
            hq = wbar / wmaxU; wref = wbar;
        }
        else hq = w / wmaxU;
        uint e = 0;
        if (lam > 0)
        {
            uint dem = MulQ(MulQ(et0, (uint)Q - MulQ((uint)g.SombraQ, c.CobOr[i])), dtQ) + c.RestoLib[i];
            uint lib = Math.Min(lam, dem >> 16);
            c.RestoLib[i] = lib == dem >> 16 ? dem & 0xFFFF : 0;
            lam -= lib;
            if (c.AccLib != null) c.AccLib[i] += lib;
        }
        else
        {
            uint es = MulQ(MulQ(MulQ(et0, (uint)Q - MulQ((uint)g.SombraQ, cob)), hq), dtQ);
            e = Math.Min(es, w);
        }
        uint ahorro = MulQ(MulQ(MulQ(et0, MulQ((uint)g.SombraQ, cob)), hq), dtQ);
        uint t = g.Exp
            ? Math.Min(tauRama ? MulQ(c.Tpl[i], dtQ) : MulQ((uint)g.FtrQ, ahorro), w - e)
            : Math.Min(MulQ(c.Tpl[i], dtQ), Math.Min(MulQ((uint)g.FtrQ, ahorro), w - e));
        uint p = 0;
        if (w > wc && w - e - t > wc)
        {
            if (wref > wc)
            {
                uint frac = (wref - wc) / (wmaxU - c.Wc[i]);
                uint tasa = MulQ(MulQ(c.Kperc[i], frac), dtQ);
                p = Math.Min(w - e - t - wc, tasa) & ~(PQuantum - 1);
            }
        }
        uint w1 = w - e - t - p;
        c.W1[i] = w1;
        c.L1[i] = (int)lam;
        c.Pday[i] += p / PQuantum;
        uint wsec = c.Wsec[i] << 16;
        c.Hs1[i] = lam > 0 ? (uint)Q : w1 / wmaxU;
        c.Av[i] = (lam > 0 ? Math.Min(lam, LamTope) << 16 : (w1 > wsec ? w1 - wsec : 0u)) / 4;
        c.Hu[i] = lam > 0 ? 0u : (wmax - w1) / 4;
        if (c.AccE != null) { c.AccE[i] += e; c.AccT![i] += t; c.AccP![i] += p; }
    }

    private static void Lateral(Celdas c, uint dtQ, int banda)
    {
        int y0 = banda * BandaFilas, y1 = Math.Min(c.H, y0 + BandaFilas);
        for (int y = y0; y < y1; y++)
            for (int x = 0; x < c.W; x++)
            {
                int i = y * c.W + x;
                long net = 0;
                if (x > 0) net += Cara(c, i - 1, i, dtQ);
                if (x < c.W - 1) net += Cara(c, i + 1, i, dtQ);
                if (y > 0) net += Cara(c, i - c.W, i, dtQ);
                if (y < c.H - 1) net += Cara(c, i + c.W, i, dtQ);
                if (c.L1[i] > 0) { c.Lam[i] = (int)(c.L1[i] + (net >> 16)); c.Ws[i] = c.W1[i]; }
                else { c.Ws[i] = (uint)(c.W1[i] + net); c.Lam[i] = 0; }
            }
    }

    public static long Cara(Celdas c, int nb, int i, uint dtQ)
    {
        uint hn = c.Hs1[nb], hi = c.Hs1[i];
        if (hn > hi) return Flujo(c, nb, i, hn - hi, dtQ);
        if (hi > hn) return -(long)Flujo(c, i, nb, hi - hn, dtQ);
        return 0;
    }

    private static uint Flujo(Celdas c, int a, int b, uint dh, uint dtQ)
    {
        uint q = Math.Min(MulQ(MulQ(c.Klat[b], dh), dtQ), Math.Min(c.Av[a], c.Hu[b]));
        return c.L1[a] > 0 ? q & 0xFFFF0000u : q;
    }

    // ---------------------------------------------------------------- ADR-0013 D4: storm pass and pending rain
    /// <summary>Storm pass (first step of a storm): I = min(rain, capacity, room) into W; the excess becomes pending rain.
    /// Kept identical to KERNEL 3 of godot/humedad.glsl.</summary>
    public static void Tormenta(Celdas c, Globales g, uint lluviaU, int i)
    {
        uint w = c.Ws[i], wmax = c.Wmax[i] << 16;
        uint inf = Math.Min(lluviaU, Math.Min(Capacidad(c, g, i), wmax - w) >> 16);
        c.Ws[i] = w + (inf << 16);
        c.Pend[i] += lluviaU - inf; c.Pend0[i] = c.Pend[i];
        if (c.AccI != null) c.AccI[i] += (long)inf << 16;
    }

    public static void Tormenta(Celdas c, Globales g, uint lluviaU) { for (int i = 0; i < c.N; i++) Tormenta(c, g, lluviaU, i); }

    /// <summary>Pours step k of `pasos` of the hyetograph (block): floor(P0 (k+1)/n) - floor(P0 k/n), exact sum over the storm.
    /// Kept identical to KERNEL 4 of godot/humedad.glsl.</summary>
    public static uint Verter(Celdas c, int i, uint k, uint pasos)
    {
        uint p0 = c.Pend0[i];
        uint u = p0 * (k + 1) / pasos - p0 * k / pasos;
        c.Pend[i] -= u; c.Lam[i] += (int)u;
        return u;
    }

    // ---------------------------------------------------------------- F5 (aquifer, CPU)
    public static long AcuiferoExacto(ref long v, long sumP, double k, double t)
    {
        double e = DetExp.Exp(-k * t);
        double vNew = v * e + sumP / (k * t) * (1 - e);
        long vn = (long)Math.Round(vNew);
        long d = v + sumP - vn;
        v = vn;
        return d;
    }

    public static long AcuiferoSubpasos(ref long v, long sumP, double k, double t, int n)
    {
        long d = 0;
        long pPer = sumP / n, pRest = sumP - pPer * n;
        for (int s = 0; s < n; s++)
        {
            long p = pPer + (s < pRest ? 1 : 0);
            long ds = (long)(k * (t / n) * v);
            v += p - ds; d += ds;
        }
        return d;
    }
}
