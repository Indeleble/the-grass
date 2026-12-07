// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1b ¿un cauce con meandros dentro del lecho seco, separado del eje del valle, cumple las garantías? / Fecha: 2026-12-01
// Option (b): the valley axis (smooth, radius ≥ 1200 m) keeps the bands and the terrace reference; the channel is a
// sine-generated curve (Langbein & Leopold: θ(s) = ω·sin(2πs/M)) built in the valley frame (t along the axis, v lateral),
// inside the lecho with a margin, straight at the map edges and around the start-curve apex. Its bed is the valley bed at
// its abscissa, z_c = z_v(t_v); the valley slope is raised so the longer channel still descends ≥ pendiente_cauce_min (F2).
namespace Gen;

public sealed partial class World
{
    public Axis? Ch;                 // null in modes (a) and (c): the channel is the valley axis
    public int[][] ChCand = [];
    public double ChVMax, ChRatioMin;
    static readonly ulong PurCh = KeyedRandom.Purpose("generacion.cauce");

    /// <summary>Unit-length period of the sine-generated curve: valley advance and max lateral offset, both per unit length.</summary>
    static (double adv, double amp) Shape(double om, int n)
    {
        double t = 0, v = 0, amp = 0, ds = 1.0 / n;
        for (int i = 0; i < n; i++)
        {
            double th = om * DetMath.Sin(2 * DetMath.Pi * (i + 0.5) * ds);
            t += ds * DetMath.Cos(th); v += ds * DetMath.Sin(th); amp = Math.Max(amp, Math.Abs(v));
        }
        return (t, amp);
    }

    void BuildChannel()
    {
        var p = Pm; if (p.tec_cauce_modo == 0) return;
        double L = Ax.Length, L0 = p.tramo_recto_borde_rio_m;
        ChVMax = wb - wc - p.separacion_nodos_min_m - p.tec_cauce_margen_m;
        var tv = new List<double> { 0 }; var vv = new List<double> { 0 };
        double t = 0;
        void Straight(double t1) { while (t < t1 - 1e-9) { t = Math.Min(t + 1, t1); tv.Add(t); vv.Add(0); } }
        Straight(L0 + 10);
        int periods = 0, straightP = 0;
        for (ulong k = 0; ; k++)
        {
            double lam = Rnd.Range(PurCh, p.tec_cauce_lambda_min_m, p.tec_cauce_lambda_max_m, k, 1);
            if (t + lam > L - L0 - 10) break;
            if (t + lam > TApex - p.tec_cauce_recto_apice_m && t < TApex + p.tec_cauce_recto_apice_m) { Straight(t + lam); straightP++; continue; }
            double om = Rnd.Range(PurCh, p.tec_cauce_omega_min, p.tec_cauce_omega_max, k, 2);
            double sg = Rnd.Unit(PurCh, k, 3) < 0.5 ? -1 : 1;
            double adv, amp, M;
            for (int it = 0; ; it++)
            {
                (adv, amp) = Shape(om, 256); M = lam / adv;
                if (M * amp <= ChVMax || it >= 60) break;
                om *= 0.95;
            }
            int n = (int)Math.Ceiling(M); double ds = M / n, t0 = t, v = 0;
            for (int i = 0; i < n; i++)
            {
                double th = sg * om * DetMath.Sin(2 * DetMath.Pi * (i + 0.5) / n);
                t += ds * DetMath.Cos(th); v += ds * DetMath.Sin(th);
                tv.Add(t); vv.Add(i == n - 1 ? 0 : v); // the midpoint rule closes v to rounding; snap the junction
            }
            periods++;
        }
        Straight(L);

        int N = tv.Count; var ch = new Axis { N = N, Interp = true, Orientation = Ax.Orientation };
        ch.X = new double[N]; ch.Y = new double[N]; ch.T = new double[N]; ch.Z = new double[N]; ch.ZU = new int[N]; ch.TV = tv.ToArray();
        for (int i = 0; i < N; i++)
        {
            var (x, y, nx, ny) = AxisFrame(tv[i]);
            ch.X[i] = x + nx * vv[i]; ch.Y[i] = y + ny * vv[i];
            if (i > 0) { double dx = ch.X[i] - ch.X[i - 1], dy = ch.Y[i] - ch.Y[i - 1]; ch.T[i] = ch.T[i - 1] + Math.Sqrt(dx * dx + dy * dy); }
        }
        ch.Length = ch.T[N - 1]; ch.Measure(); ch.Periods = periods; ch.StraightPeriods = straightP;
        // F2 on the channel: raise the valley slope so that every channel step descends ≥ the imposed channel slope
        double rmin = double.MaxValue;
        for (int i = 0; i + 1 < N; i++) rmin = Math.Min(rmin, (tv[i + 1] - tv[i]) / (ch.T[i + 1] - ch.T[i]));
        ChRatioMin = rmin;
        double pc = p.pendiente_cauce_min * p.tec_pendiente_cauce_factor;
        Ax.SetSlope(pc / rmin);
        ch.PImposed = pc;
        for (int i = 0; i < N; i++) { ch.Z[i] = Ax.ZAt(tv[i]); ch.ZU[i] = Units.Q(ch.Z[i]); }
        Ch = ch;
    }

    /// <summary>Axis point and left unit normal at valley abscissa t, the normal interpolated between vertices.</summary>
    (double x, double y, double nx, double ny) AxisFrame(double t)
    {
        int k = Array.BinarySearch(Ax.T, t); if (k < 0) k = ~k - 1; k = Math.Clamp(k, 0, Ax.N - 2);
        double f = (t - Ax.T[k]) / (Ax.T[k + 1] - Ax.T[k]);
        double x = Ax.X[k] + (Ax.X[k + 1] - Ax.X[k]) * f, y = Ax.Y[k] + (Ax.Y[k + 1] - Ax.Y[k]) * f;
        var (ax, ay) = Ax.NormalAt(k); var (bx, by) = Ax.NormalAt(k + 1);
        double nx = ax + (bx - ax) * f, ny = ay + (by - ay) * f, l = Math.Sqrt(nx * nx + ny * ny);
        return (x, y, nx / l, ny / l);
    }

    void ChunkChannelCandidates(int c, double hd, double dminValley)
    {
        if (Ch == null) return;
        if (dminValley - hd > wb + 30) { ChCand[c] = Array.Empty<int>(); return; }
        int ci = c % CW, cj = c / CW;
        ChCand[c] = Ch.Candidates((ci + 0.5) * Chunk * Cell, (cj + 0.5) * Chunk * Cell, hd, out _);
    }
}
