// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Skeleton of the river (rule 2): ordered polyline of the channel axis, imposed descent (F2) and the start curve (G1).
// The axis is built in a flow frame (u along the flow, v lateral) and mapped to the map by one of four orientations.
namespace Gen;

public readonly struct Proj
{
    public readonly double S;   // signed lateral distance (+ = left of the flow)
    public readonly double T;   // arc length from the entry
    public readonly int Seg;
    public Proj(double s, double t, int seg) { S = s; T = t; Seg = seg; }
}

public sealed class Axis
{
    public double[] X = [], Y = [], T = [], Z = [];
    public int[] ZU = [];
    public int N;                 // points
    public double Length;
    public int Apex;              // index of the start curve apex (closest point to the map centre by construction)
    public int OuterSign;         // +1 if the outer bank of the start curve is on the left of the flow
    public double ApexRadius, MinRadius, Sinuosity, StraightDistance, PImposed;
    public int Orientation, MeanderShrinks;

    static readonly ulong PurAxis = KeyedRandom.Purpose("generacion.eje");

    public static Axis Build(P p, KeyedRandom rnd)
    {
        double S = p.tamano_mapa_m, uC = S / 2, dc = p.distancia_cauce_centro_max_m, L0 = p.tramo_recto_borde_rio_m;
        double jC = rnd.Range(PurAxis, -0.8 * dc, 0.8 * dc, 1);
        double yC = S / 2 + jC;
        double L1 = uC - L0;
        double dyMax = L1 * L1 / (5.7735 * p.tec_radio_curva_min_m);
        double lo = p.distancia_esquina_rio_min_m + 2, hi = S - p.distancia_esquina_rio_min_m - 2;
        double yIn = Math.Clamp(yC + rnd.Range(PurAxis, -dyMax, dyMax, 2), lo, hi);
        double yOut = Math.Clamp(yC + rnd.Range(PurAxis, -dyMax, dyMax, 3), lo, hi);
        double lambda = rnd.Range(PurAxis, p.tec_lambda_min_m, p.tec_lambda_max_m, 4);
        double rApex = p.tec_radio_curva_min_m * rnd.Range(PurAxis, 1.0, 1.5, 5);
        double sA = rnd.Unit(PurAxis, 6) < 0.5 ? -1 : 1;
        int orient = (int)(rnd.Bits(PurAxis, 7) % 4);
        double amp = lambda * lambda / (4 * DetMath.Pi * DetMath.Pi * rApex);

        const double du = 2.0;
        int n = (int)Math.Round(S / du) + 1;
        Axis ax = new() { N = n, Orientation = orient };
        for (int attempt = 0; ; attempt++)
        {
            // keep the start curve: shrink the base offsets first (15 steps), only then the meander amplitude (power by product, ADR-0004 D6)
            double a = amp, sb = 1; for (int k = 0; k < attempt; k++) { if (k < 15) sb *= 0.85; else a *= 0.8; }
            ax.Fill(p, n, du, uC, yC, yC + (yIn - yC) * sb, yC + (yOut - yC) * sb, L0, lambda, sA * a);
            ax.Measure(p);
            bool ok = ax.MinRadius >= 0.9 * p.tec_radio_curva_min_m && ax.Sinuosity <= p.sinuosidad_max;
            if (ok || attempt >= p.tec_intentos) { ax.MeanderShrinks = attempt; break; }
        }
        ax.Apex = (n - 1) / 2;
        double kap = ax.CurvatureAt(ax.Apex);
        ax.ApexRadius = kap == 0 ? double.PositiveInfinity : 1 / Math.Abs(kap);
        ax.OuterSign = kap > 0 ? -1 : 1;
        // Imposed descent from the exit (F2): z(t) = z_out + p·(L − t).
        ax.PImposed = p.pendiente_cauce_min * p.tec_pendiente_cauce_factor;
        ax.Z = new double[n]; ax.ZU = new int[n];
        for (int i = 0; i < n; i++) { ax.Z[i] = p.tec_cota_salida_m + ax.PImposed * (ax.Length - ax.T[i]); ax.ZU[i] = Units.Q(ax.Z[i]); }
        return ax;
    }

    void Fill(P p, int n, double du, double uC, double yC, double yIn, double yOut, double L0, double lambda, double amp)
    {
        double S = p.tamano_mapa_m;
        X = new double[n]; Y = new double[n]; T = new double[n];
        for (int i = 0; i < n; i++)
        {
            double u = i == n - 1 ? S : i * du;
            double b = u <= uC
                ? yIn + (yC - yIn) * DetMath.SmootherStep((u - L0) / (uC - L0))
                : yC + (yOut - yC) * DetMath.SmootherStep((u - uC) / (S - L0 - uC));
            double w = DetMath.SmootherStep((u - L0) / (lambda / 2)) * DetMath.SmootherStep((S - L0 - u) / (lambda / 2));
            double m = amp * (DetMath.Cos(2 * DetMath.Pi * (u - uC) / lambda) - 1) * w;
            double v = b + m;
            switch (Orientation)
            {
                case 0: X[i] = u; Y[i] = v; break;
                case 1: X[i] = S - u; Y[i] = v; break;
                case 2: X[i] = v; Y[i] = u; break;
                default: X[i] = v; Y[i] = S - u; break;
            }
        }
        T[0] = 0;
        for (int i = 1; i < n; i++) { double dx = X[i] - X[i - 1], dy = Y[i] - Y[i - 1]; T[i] = T[i - 1] + Math.Sqrt(dx * dx + dy * dy); }
        Length = T[n - 1];
    }

    void Measure(P p)
    {
        double dx = X[N - 1] - X[0], dy = Y[N - 1] - Y[0];
        StraightDistance = Math.Sqrt(dx * dx + dy * dy);
        Sinuosity = Length / StraightDistance;
        double kmax = 0;
        for (int i = 25; i < N - 25; i += 1) kmax = Math.Max(kmax, Math.Abs(CurvatureAt(i)));
        MinRadius = kmax == 0 ? double.PositiveInfinity : 1 / kmax;
    }

    /// <summary>Menger curvature over ±50 m (signed: + = left turn).</summary>
    public double CurvatureAt(int i)
    {
        int k = 25; int a = Math.Max(0, i - k), c = Math.Min(N - 1, i + k);
        double ax = X[i] - X[a], ay = Y[i] - Y[a], bx = X[c] - X[i], by = Y[c] - Y[i];
        double cross = ax * by - ay * bx;
        double la = Math.Sqrt(ax * ax + ay * ay), lb = Math.Sqrt(bx * bx + by * by), cx = X[c] - X[a], cy = Y[c] - Y[a];
        double lc = Math.Sqrt(cx * cx + cy * cy);
        return 2 * cross / (la * lb * lc);
    }

    /// <summary>Left unit normal at point i.</summary>
    public (double nx, double ny) NormalAt(int i)
    {
        int a = Math.Max(0, i - 1), b = Math.Min(N - 1, i + 1);
        double tx = X[b] - X[a], ty = Y[b] - Y[a], l = Math.Sqrt(tx * tx + ty * ty);
        return (-ty / l, tx / l);
    }

    /// <summary>Bed height (m) at arc length t, linear in t (same as the samples).</summary>
    public double ZAt(double t)
    {
        if (!Interp) return PImposed * (Length - t) + Z[N - 1];
        int k = Array.BinarySearch(T, t); if (k >= 0) return Z[k];
        k = Math.Clamp(~k - 1, 0, N - 2); double f = (t - T[k]) / (T[k + 1] - T[k]);
        return Z[k] + (Z[k + 1] - Z[k]) * f;
    }

    /// <summary>SP-1b: a channel polyline whose bed is sampled per vertex (z of the valley at the vertex abscissa).</summary>
    public bool Interp;
    public double[] TV = [];      // valley abscissa of each channel vertex
    public int Periods, StraightPeriods;

    public void SetSlope(double pImposed)
    {
        PImposed = pImposed;
        for (int i = 0; i < N; i++) { Z[i] = Z[N - 1] + PImposed * (Length - T[i]); ZU[i] = Units.Q(Z[i]); }
    }

    public void Measure() { double dx = X[N - 1] - X[0], dy = Y[N - 1] - Y[0]; StraightDistance = Math.Sqrt(dx * dx + dy * dy); Sinuosity = Length / StraightDistance; }

    public double SegDist2(int k, double px, double py, out double tau)
    {
        double ax = X[k], ay = Y[k], bx = X[k + 1] - ax, by = Y[k + 1] - ay;
        double l2 = bx * bx + by * by;
        tau = ((px - ax) * bx + (py - ay) * by) / l2;
        if (tau < 0) tau = 0; else if (tau > 1) tau = 1;
        double qx = ax + tau * bx - px, qy = ay + tau * by - py;
        return qx * qx + qy * qy;
    }

    /// <summary>Exact projection on the polyline restricted to candidate segments (ascending order; ties → lower index).</summary>
    public Proj Project(double px, double py, ReadOnlySpan<int> cand)
    {
        double best = double.MaxValue, bestTau = 0; int bk = -1;
        foreach (int k in cand)
        {
            double d2 = SegDist2(k, px, py, out double tau);
            if (d2 < best) { best = d2; bk = k; bestTau = tau; }
        }
        return Finish(px, py, bk, bestTau, best);
    }

    public Proj ProjectBrute(double px, double py)
    {
        double best = double.MaxValue, bestTau = 0; int bk = -1;
        for (int k = 0; k < N - 1; k++)
        {
            double d2 = SegDist2(k, px, py, out double tau);
            if (d2 < best) { best = d2; bk = k; bestTau = tau; }
        }
        return Finish(px, py, bk, bestTau, best);
    }

    Proj Finish(double px, double py, int k, double tau, double d2)
    {
        double bx = X[k + 1] - X[k], by = Y[k + 1] - Y[k];
        double cross = bx * (py - Y[k]) - by * (px - X[k]);
        double s = Math.Sqrt(d2);
        double t = T[k] + tau * (T[k + 1] - T[k]);
        return new Proj(cross >= 0 ? s : -s, t, k);
    }

    /// <summary>Candidate segments for a square chunk (centre, half diagonal): all that can be nearest to any of its points.</summary>
    public int[] Candidates(double cx, double cy, double halfDiag, out double dmin)
    {
        var d = new double[N - 1]; double m = double.MaxValue;
        for (int k = 0; k < N - 1; k++) { d[k] = Math.Sqrt(SegDist2(k, cx, cy, out _)); if (d[k] < m) m = d[k]; }
        dmin = m;
        double lim = m + 2 * halfDiag + 1e-6;
        var list = new List<int>();
        for (int k = 0; k < N - 1; k++) if (d[k] <= lim) list.Add(k);
        return list.ToArray();
    }
}
