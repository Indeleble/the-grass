// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7, ¿humedad del suelo y acuífero en la GPU junto al agua o en CPU? (docs/30-investigacion/spike-humedad-acuifero.md)
// Fecha: 2026-12-01
// Integer daily kernel of hydrology F2/F3/F4/F7 (the CPU twin of godot/humedad.glsl).
// Units: the lamina is the water solver's 0.1 L per 2 m cell ("u", 1 mm = 40 u). Soil water W and every soil rate are in
// fine units "f" = u / 65536 (first try with W in u truncated small per-substep fluxes to 0: resultados/2026-12-01-p8-u.txt).
// Fractions are Q16. Products are (a < 2^32) x (Q16 <= 65536) >> 16 and must fit 32 bits: the GPU uses umulExtended.
// Divisions are uint32 / uint32: W_f / Wmax_u gives H in Q16 because Wmax_f = Wmax_u << 16 exactly.
namespace Base;

public sealed class Globales
{
    public int Et0;          // u per natural day
    public int SombraQ;      // sombra_veg = sombra_orilla, Q16
    public int FtrQ;         // f_transpiracion_max, Q16
    public int MejoraQ;      // mejora_veg, Q16
}

public sealed class Celdas
{
    public readonly int W, H, N;
    // static per cell: whole u (Wmax, Wc, Wsec) and rates in f per natural day (Kinf: f per event day)
    public readonly uint[] Wmax, Wc, Wsec, Kinf, Kperc, Klat;
    // daily inputs from vegetation / roads: Q16, Tpl in f per natural day
    public readonly uint[] Cob, CobOr, Tpl, Fcam;
    // state: soil water (f), lamina (u, the water solver's), evaporation remainder of the lamina (f < 65536)
    public readonly uint[] Ws, RestoLib;
    public readonly int[] Lam;
    // scratch (fixed at the end of the vertical pass) and per-day percolation in units of PQuantum f
    public readonly uint[] W1, Hs1, Av, Hu, Pday;
    public readonly int[] L1;
    // optional accumulators (P8), in f (AccLib in u)
    public long[]? AccE, AccT, AccP, AccLib, AccI;

    public Celdas(int w, int h)
    {
        W = w; H = h; N = w * h;
        Wmax = new uint[N]; Wc = new uint[N]; Wsec = new uint[N]; Kinf = new uint[N]; Kperc = new uint[N]; Klat = new uint[N];
        Cob = new uint[N]; CobOr = new uint[N]; Tpl = new uint[N]; Fcam = new uint[N];
        Ws = new uint[N]; RestoLib = new uint[N]; Lam = new int[N];
        W1 = new uint[N]; Hs1 = new uint[N]; Av = new uint[N]; Hu = new uint[N]; Pday = new uint[N]; L1 = new int[N];
    }

    public void Acumular()
    {
        AccE = new long[N]; AccT = new long[N]; AccP = new long[N]; AccLib = new long[N]; AccI = new long[N];
    }

    /// <summary>Soil + lamina water in f.</summary>
    public long Total()
    {
        long t = 0;
        for (int i = 0; i < N; i++) t += (long)Ws[i] + ((long)Lam[i] << 16);
        return t;
    }
}

public static class Nucleo
{
    public const int Q = 65536;
    public const uint PQuantum = 4096;   // percolation moves in multiples of 1/16 u so a chunk sum fits 32 bits on the GPU
    public const int BandaFilas = 16;    // fixed partitions = one chunk row (ADR-0008 chunk 16x16), never per thread
    public const uint LamTope = 32767;   // lamina counted for lateral yield (u); deeper water yields the same

    public static uint MulQ(uint a, uint q) => (uint)(((ulong)a * q) >> 16);

    /// <summary>Q16 length of one substep in natural days: floor(k * 65536 / N), k = kn/kd.</summary>
    public static long DtQ(long kn, long kd, int substeps) => kn * Q / (substeps * kd);

    /// <summary>One game day: F2 once, then N substeps of vertical (F3/F4) + lateral (F7). Pday gets the day's percolation.</summary>
    public static void Dia(Celdas c, Globales g, long kn, long kd, int substeps, int hilos, int quitarHasta = 0)
    {
        long dt = DtQ(kn, kd, substeps);
        if (dt > 10L * Q) throw new ArgumentException("substep longer than 10 natural days");
        // dt > Q (N < k) only for the CPU explicit row of P8: the GPU form needs N >= factor_calendario
        uint dtQ = (uint)dt;
        Array.Clear(c.Pday);
        int bandas = (c.H + BandaFilas - 1) / BandaFilas;
        var po = new ParallelOptions { MaxDegreeOfParallelism = hilos };
        for (int s = 0; s < substeps; s++)
        {
            bool primero = s == 0;
            if (hilos == 1) for (int b = 0; b < bandas; b++) Vertical(c, g, dtQ, primero, quitarHasta, b);
            else Parallel.For(0, bandas, po, b => Vertical(c, g, dtQ, primero, quitarHasta, b));
            if (hilos == 1) for (int b = 0; b < bandas; b++) Lateral(c, dtQ, b);
            else Parallel.For(0, bandas, po, b => Lateral(c, dtQ, b));
        }
    }

    private static void Vertical(Celdas c, Globales g, uint dtQ, bool primero, int quitar, int banda)
    {
        int y0 = banda * BandaFilas, y1 = Math.Min(c.H, y0 + BandaFilas);
        for (int i = y0 * c.W; i < y1 * c.W; i++) VerticalCelda(c, g, dtQ, primero, quitar, i);
    }

    // Kept branch-for-branch identical to vertical() in godot/humedad.glsl.
    private static void VerticalCelda(Celdas c, Globales g, uint dtQ, bool primero, int quitar, int i)
    {
        uint w = c.Ws[i], wmaxU = c.Wmax[i], wmax = wmaxU << 16;
        uint lam = (uint)c.Lam[i];
        if (primero)
        {
            // F2: event, not scaled by factor_calendario; moves whole u from the lamina
            uint cap = MulQ(c.Kinf[i], c.Fcam[i]);
            cap += MulQ(MulQ(cap, (uint)g.MejoraQ), c.Cob[i]);
            uint inf = Math.Min(lam, Math.Min(cap, wmax - w) >> 16);
            lam -= inf; w += inf << 16;
            if (c.AccI != null) c.AccI[i] += (long)inf << 16;
            if (i < quitar) lam = 0; // P8 isolated bucket: leftover is runoff (not in the GPU kernel)
        }
        uint cob = lam > 0 ? 0u : c.Cob[i]; // visible water: cover counts as 0 (F2-F4)
        uint et0 = (uint)g.Et0 << 16;
        uint hq = w / wmaxU;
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
        uint t = Math.Min(MulQ(c.Tpl[i], dtQ), Math.Min(MulQ((uint)g.FtrQ, ahorro), w - e));
        uint wc = c.Wc[i] << 16;
        uint p = 0;
        if (w > wc && w - e - t > wc)
        {
            uint frac = (w - wc) / (wmaxU - c.Wc[i]);
            uint tasa = MulQ(MulQ(c.Kperc[i], frac), dtQ);
            p = Math.Min(w - e - t - wc, tasa) & ~(PQuantum - 1);
        }
        uint w1 = w - e - t - p;
        c.W1[i] = w1;
        c.L1[i] = (int)lam;
        c.Pday[i] += p / PQuantum;
        // F7 inputs: a site with lamina counts as H = 100 % and yields lamina; otherwise it yields above humedad_seco_max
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
                if (c.L1[i] > 0) { c.Lam[i] = (int)(c.L1[i] + (net >> 16)); c.Ws[i] = c.W1[i]; } // only outflows, whole u
                else { c.Ws[i] = (uint)(c.W1[i] + net); c.Lam[i] = 0; }
            }
    }

    /// <summary>F7, gather form: signed flow into i across the face with nb (f), from the substep-start state, limited to
    /// 1/4 of the giver's yieldable water and 1/4 of the receiver's room. Both cells compute the same integer.
    /// A giver with lamina gives whole u.</summary>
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

    /// <summary>F5 exact for a linear reservoir with constant inflow over t natural days. Returns D, V updated; balance exact in integers.</summary>
    public static long AcuiferoExacto(ref long v, long sumP, double k, double t)
    {
        double e = Math.Exp(-k * t);
        double vNew = v * e + sumP / (k * t) * (1 - e);
        long vn = (long)Math.Round(vNew);
        long d = v + sumP - vn;
        v = vn;
        return d;
    }

    /// <summary>F5 with N explicit substeps (the alternative to the exact solution).</summary>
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
