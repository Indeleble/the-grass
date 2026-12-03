// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7c (ADR-0020) acequias con trazado libre: escalera de caras con el largo real del trazo / Fecha: 2026-12-03
// Free-form acequia traces (ADR-0016 D2/D3/D5): a stroke of lines and arcs (start, end, signed sagitta) in integer mm is sampled to a
// polyline (arcs by successive halving down to a 10 mm sagitta), walked across the 2 m grid to a 4-connected chain of cells (E2, corner
// rule of D5) with the along-trace position s (mm) of every face crossing, and the trace length T is split among the faces:
//   S  : 2 m per face (no correction)         U  : T/n per face (S-7 SC as it was)
//   EM : face = difference of the cell anchors (midpoint of the cell's piece of trace; first anchor 0, last T)
//   EMf: EM with a minimum face length (forward carry, then backward) — the "merge" of short faces
// Every split is integer and sums exactly to T.
using System.Diagnostics;

namespace Canales;

public readonly record struct Mm2(long X, long Y);
/// <summary>A primitive of a stroke: a line (Sag = 0) or an arc from A to B whose midpoint is Sag mm to the left of the chord.</summary>
public readonly record struct Prim(Mm2 A, Mm2 B, long Sag);

public sealed class Resolved
{
    public List<(int x, int y)> Cells = new();
    public List<long> FaceS = new();     // along-trace position of each face crossing (mm), one per consecutive pair of cells
    public long T;                        // trace length (mm) = sum of the polyline segments
    public List<Mm2> Poly = new();
    public List<long> PolyS = new();      // along-trace position of each polyline vertex
    public List<int> PrimEnd = new();     // polyline index of the last vertex of each primitive (option UP)
    public bool RepeatedCell, RepeatedFace;
    public int Corners;                   // crossings exactly through a grid corner
    public int Excursions;                // A→B→A through the same face, dropped (change 2)
}

public static class Libre
{
    public const long CellMm = 2000; // ADR-0008: 2 m cell
    public const long SagTolMm = 10; // ADR-0016 D3: technical sampling tolerance
    public static long GeoRound(double v) => (long)Math.Round(v, MidpointRounding.AwayFromZero); // the single rounding function (D2)

    // ------------------------------------------------------------------ sampling (D3)
    public static List<Mm2> Polyline(IReadOnlyList<Prim> stroke) => Polyline(stroke, new List<int>());
    public static List<Mm2> Polyline(IReadOnlyList<Prim> stroke, List<int> ends)
    {
        var pts = new List<Mm2> { stroke[0].A };
        foreach (var p in stroke)
        {
            if (p.Sag == 0) Add(pts, p.B);
            else
            {
                double c = Dist(p.A, p.B), f = p.Sag;
                int n = 0; double cc = c, ff = Math.Abs(f), r = (c * c / 4 + f * f) / (2 * Math.Abs(f));
                while (ff > SagTolMm) { cc = Math.Sqrt(cc * cc / 4 + ff * ff); ff = r - Math.Sqrt(r * r - cc * cc / 4); n++; }
                var tmp = new List<(double x, double y)>();
                Halve(p.A.X, p.A.Y, p.B.X, p.B.Y, f, r, n, tmp);
                foreach (var q in tmp) Add(pts, new Mm2(GeoRound(q.x), GeoRound(q.y)));
                Add(pts, p.B);
            }
            ends.Add(pts.Count - 1);
        }
        return pts;
    }

    private static void Add(List<Mm2> pts, Mm2 q) { if (pts[^1] != q) pts.Add(q); }
    private static double Dist(Mm2 a, Mm2 b) { double dx = b.X - a.X, dy = b.Y - a.Y; return Math.Sqrt(dx * dx + dy * dy); }

    /// <summary>Interior points of an arc split into 2^n equal sub-arcs (midpoint from the chord and the sagitta; only + − × ÷ √).</summary>
    private static void Halve(double ax, double ay, double bx, double by, double f, double r, int n, List<(double, double)> outp)
    {
        if (n == 0) return;
        double dx = bx - ax, dy = by - ay, c = Math.Sqrt(dx * dx + dy * dy);
        double mx = (ax + bx) / 2 - dy / c * f, my = (ay + by) / 2 + dx / c * f; // left normal (−dy, dx)/c
        double c2 = Math.Sqrt(c * c / 4 + f * f), f2 = Math.Sign(f) * (r - Math.Sqrt(r * r - c2 * c2 / 4));
        Halve(ax, ay, mx, my, f2, r, n - 1, outp); outp.Add((mx, my)); Halve(mx, my, bx, by, f2, r, n - 1, outp);
    }

    // ------------------------------------------------------------------ grid walk (E2 of D5)
    private static long FloorDiv(long a, long b) => a >= 0 ? a / b : -((-a + b - 1) / b);

    public static Resolved Resolve(IReadOnlyList<Prim> stroke)
    {
        var r = new Resolved(); r.Poly = Polyline(stroke, r.PrimEnd);
        int cx = (int)FloorDiv(r.Poly[0].X, CellMm), cy = (int)FloorDiv(r.Poly[0].Y, CellMm);
        r.Cells.Add((cx, cy)); long s0 = 0; r.PolyS.Add(0);
        var seen = new HashSet<(int, int)> { (cx, cy) }; var faces = new HashSet<(int, int, int, int)>();
        for (int k = 0; k + 1 < r.Poly.Count; k++)
        {
            Mm2 P = r.Poly[k], Q = r.Poly[k + 1]; long dx = Q.X - P.X, dy = Q.Y - P.Y; double len = Math.Sqrt((double)dx * dx + (double)dy * dy);
            // crossings: u = num/den along the segment; half-open cells [2000k, 2000k+2000)
            var ev = new List<(long num, long den, int axis, int step)>();
            if (dx > 0) for (long X = (FloorDiv(P.X, CellMm) + 1) * CellMm; X <= Q.X; X += CellMm) ev.Add((X - P.X, dx, 0, 1));
            if (dx < 0) for (long X = FloorDiv(P.X, CellMm) * CellMm; X > Q.X; X -= CellMm) ev.Add((P.X - X, -dx, 0, -1));
            if (dy > 0) for (long Y = (FloorDiv(P.Y, CellMm) + 1) * CellMm; Y <= Q.Y; Y += CellMm) ev.Add((Y - P.Y, dy, 1, 1));
            if (dy < 0) for (long Y = FloorDiv(P.Y, CellMm) * CellMm; Y > Q.Y; Y -= CellMm) ev.Add((P.Y - Y, -dy, 1, -1));
            ev.Sort((a, b) => (a.num * b.den).CompareTo(b.num * a.den)); // exact (≤ 6.4e13)
            for (int e = 0; e < ev.Count; e++)
            {
                var a = ev[e];
                bool tie = e + 1 < ev.Count && a.num * ev[e + 1].den == ev[e + 1].num * a.den;
                long s = s0 + GeoRound(len * a.num / a.den);
                if (tie)
                {
                    var b = ev[e + 1]; r.Corners++;
                    // D5: through a corner, enter the cell whose centre is nearer to the segment; tie: lower index (y, then x)
                    var ca = Next(cx, cy, a); var cb = Next(cx, cy, b);
                    long da = Math.Abs(Cross(P, Q, ca)), db = Math.Abs(Cross(P, Q, cb));
                    bool firstA = da < db || (da == db && (ca.y < cb.y || (ca.y == cb.y && ca.x < cb.x)));
                    var (f1, f2) = firstA ? (a, b) : (b, a);
                    Step(r, ref cx, ref cy, f1, s, seen, faces); Step(r, ref cx, ref cy, f2, s, seen, faces);
                    e++;
                }
                else Step(r, ref cx, ref cy, a, s, seen, faces);
            }
            s0 += GeoRound(len); r.PolyS.Add(s0);
        }
        r.T = s0;
        return r;
    }

    private static (int x, int y) Next(int cx, int cy, (long, long, int axis, int step) e) => e.axis == 0 ? (cx + e.step, cy) : (cx, cy + e.step);
    private static long Cross(Mm2 P, Mm2 Q, (int x, int y) c)
    {
        long mx = c.x * CellMm + CellMm / 2, my = c.y * CellMm + CellMm / 2;
        return (Q.X - P.X) * (my - P.Y) - (Q.Y - P.Y) * (mx - P.X);
    }
    private static void Step(Resolved r, ref int cx, ref int cy, (long, long, int axis, int step) e, long s, HashSet<(int, int)> seen, HashSet<(int, int, int, int)> faces)
    {
        var (nx, ny) = Next(cx, cy, e);
        var f = (Math.Min(cx, nx), Math.Min(cy, ny), e.axis, 0);
        // S-7c change 2: back through the face just crossed (a curve nearly tangent to a grid line dips into the next cell and
        // comes back): the excursion is dropped (its cell and both crossings); its length stays in T
        if (r.Cells.Count >= 2 && r.Cells[^2] == (nx, ny))
        {
            faces.Remove(f); seen.Remove((cx, cy)); r.Cells.RemoveAt(r.Cells.Count - 1); r.FaceS.RemoveAt(r.FaceS.Count - 1);
            cx = nx; cy = ny; r.Excursions++; return;
        }
        if (!faces.Add(f)) r.RepeatedFace = true;
        if (!seen.Add((nx, ny))) r.RepeatedCell = true;
        cx = nx; cy = ny; r.Cells.Add((cx, cy)); r.FaceS.Add(s);
    }

    // ------------------------------------------------------------------ splitting T among the faces
    public static long[] Split(Resolved r, string opt, long lMinMm)
    {
        int n = r.FaceS.Count; var L = new long[n]; long T = r.T;
        if (n == 0) return L;
        switch (opt)
        {
            case "S": Array.Fill(L, CellMm); break;
            case "U": for (int k = 0; k < n; k++) L[k] = T * (k + 1) / n - T * k / n; break;
            case "UP":
                {
                    // S-7c change 1: uniform per primitive (line or arc): the faces whose crossing lies in a primitive share its length;
                    // a primitive without faces passes its length on to the next one; the last face takes the tail
                    int k0 = 0; long carry = 0;
                    for (int j = 0; j < r.PrimEnd.Count; j++)
                    {
                        long b0 = j == 0 ? 0 : r.PolyS[r.PrimEnd[j - 1]], b1 = j == r.PrimEnd.Count - 1 ? T : r.PolyS[r.PrimEnd[j]];
                        int k1 = k0; while (k1 < n && (r.FaceS[k1] < b1 || j == r.PrimEnd.Count - 1)) k1++;
                        long tj = b1 - b0 + carry; int nj = k1 - k0;
                        if (nj == 0) { carry = tj; continue; }
                        for (int k = 0; k < nj; k++) L[k0 + k] = tj * (k + 1) / nj - tj * k / nj;
                        carry = 0; k0 = k1;
                    }
                    if (carry > 0 && n > 0) L[n - 1] += carry;
                    break;
                }
            default:
                {
                    // anchors: first cell 0, last cell T, others the midpoint of their piece [FaceS[c-1], FaceS[c]]
                    var a = new long[n + 1]; a[0] = 0; a[n] = T;
                    for (int c = 1; c < n; c++) a[c] = (r.FaceS[c - 1] + r.FaceS[c]) / 2;
                    for (int k = 0; k < n; k++) L[k] = a[k + 1] - a[k];
                    if (opt == "EMf") Floor(L, lMinMm, T);
                    break;
                }
        }
        return L;
    }

    /// <summary>Raises every face below lMin to lMin taking the difference from the next one (then backwards for the tail); keeps the sum.</summary>
    public static void Floor(long[] L, long lMin, long T)
    {
        int n = L.Length;
        if ((long)n * lMin > T) { for (int k = 0; k < n; k++) L[k] = T * (k + 1) / n - T * k / n; return; } // cannot: uniform
        for (int k = 0; k + 1 < n; k++) if (L[k] < lMin) { long d = lMin - L[k]; L[k] = lMin; L[k + 1] -= d; }
        for (int k = n - 1; k > 0; k--) if (L[k] < lMin) { long d = lMin - L[k]; L[k] = lMin; L[k - 1] -= d; }
    }

    // ------------------------------------------------------------------ strokes of the closed list
    /// <summary>Straight trace of length lenMm at angle deg from p0 (end rounded to mm; cos/sin of a data angle are derived values, D2).</summary>
    public static List<Prim> Line(Mm2 p0, double deg, long lenMm)
    {
        double a = deg * Math.PI / 180;
        return [new Prim(p0, new Mm2(p0.X + GeoRound(lenMm * Math.Cos(a)), p0.Y + GeoRound(lenMm * Math.Sin(a))), 0)];
    }

    /// <summary>Meander of quarter arcs of radius R (left, left, right, right, …: heading 0 → 180 → 0, overall +y) and a final straight to totalMm.</summary>
    public static List<Prim> Meander(Mm2 p0, long rMm, long totalMm)
    {
        var st = new List<Prim>(); var p = p0; int heading = 0; // in quarter turns
        long sag = GeoRound(rMm * (1 - Math.Sqrt(0.5))), chord = GeoRound(rMm * Math.Sqrt(2));
        int[] turns = [1, 1, -1, -1];
        double quarter = Math.PI * rMm / 2;
        for (int k = 0; (k + 1) * quarter <= totalMm - 1; k++)
        {
            int t = turns[k % 4];
            // chord direction = heading + 45° · t
            double ang = (heading * 90 + 45 * t) * Math.PI / 180;
            var q = new Mm2(p.X + GeoRound(chord * Math.Cos(ang)), p.Y + GeoRound(chord * Math.Sin(ang)));
            st.Add(new Prim(p, q, -t * sag)); p = q; heading += t; // a left (CCW) turn bulges to the right of its chord: negative sagitta
        }
        long done = Resolve(st).T;
        double h = heading * Math.PI / 2;
        long rest = totalMm - done;
        if (rest > 0) st.Add(new Prim(p, new Mm2(p.X + GeoRound(rest * Math.Cos(h)), p.Y + GeoRound(rest * Math.Sin(h))), 0));
        return st;
    }

    /// <summary>Two straights with a sharp 90° turn (rectas mode with a corner), total totalMm.</summary>
    public static List<Prim> Turn(Mm2 p0, double deg, long totalMm)
    {
        var a = Line(p0, deg, totalMm / 2); var b = Line(a[0].B, deg + 90, totalMm - totalMm / 2);
        return [a[0], b[0]];
    }

    // ------------------------------------------------------------------ scenario: the S-7 acequia on a free trace
    public sealed class Libcase
    {
        public Caso C = null!; public Resolved R = null!; public long[] L = []; public string Opt = "";
        public (double x, double y, double tx, double ty)[] Controls = [];
        public long MinL, MaxL, ShortFaces, SumL;
    }

    public static Libcase Build(Cfg c, string name, List<Prim> strokeAtOrigin, string opt, float w, double q)
    {
        var a = c.linea; float cell = a.celda_m; double margin = a.margen_m;
        long lMin = GeoRound(CellMm / Math.Sqrt(2)); // EMf minimum = the 45° face (Δx/√2), [PREGUNTA aplicada]
        // translate so that the bounding box starts at the margin (whole cells; the in-cell offset of the stroke is kept)
        var poly0 = Polyline(strokeAtOrigin);
        long minX = poly0.Min(p => p.X), minY = poly0.Min(p => p.Y), maxX = poly0.Max(p => p.X), maxY = poly0.Max(p => p.Y);
        long m = (long)(margin * 1000); long ox = FloorDiv(m - minX, CellMm) * CellMm, oy = FloorDiv(m - minY, CellMm) * CellMm;
        var stroke = strokeAtOrigin.Select(p => new Prim(new Mm2(p.A.X + ox, p.A.Y + oy), new Mm2(p.B.X + ox, p.B.Y + oy), p.Sag)).ToList();
        var r = Resolve(stroke);
        int nx = (int)((maxX + ox) / CellMm + 1 + margin / cell), ny = (int)((maxY + oy) / CellMm + 1 + margin / cell);
        var L = Split(r, opt, lMin);
        // ground: −p_a · s(nearest point) − p_c · signed distance (left of the travel direction is the field side, as S-7)
        var z = new float[nx * ny];
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
        {
            var (s, d) = Nearest(r, (x + 0.5) * cell * 1000, (y + 0.5) * cell * 1000);
            z[y * nx + x] = (float)(-a.pendiente_acequia * s / 1000 - a.pendiente_campo * d / 1000);
        }
        var g = new Geo(nx, ny, cell, z);
        var cs = new Caso { Name = name, Q = q, Steps = (int)Math.Round(a.horas * 3600 / c.agua.paso_mundo_s), PlannerChannelAware = true };
        // F1: bed_0 = ground at the first crossing − depth; bed_k = bed_{k−1} − slope · L_k (the depth cap never binds: the trace falls with the slope)
        double bed = -a.pendiente_acequia * r.FaceS[0] / 1000.0 - a.profundidad_zanja_m;
        for (int k = 0; k < L.Length; k++)
        {
            if (k > 0) bed -= a.pendiente_acequia * L[k] / 1000.0;
            var (owner, d) = Trazado.LinkOf(r.Cells[k], r.Cells[k + 1], nx);
            g.SetChannel(owner, d, w, (float)bed, L[k] / 1000f);
        }
        foreach (var p in r.Cells) cs.Canal.Add(p.y * nx + p.x);
        g.Inlet[r.Cells[0].y * nx + r.Cells[0].x] = true; g.Sink[r.Cells[^1].y * nx + r.Cells[^1].x] = true;
        g.Derive(); cs.G = g; cs.V0 = new int[g.N];
        var lc = new Libcase { C = cs, R = r, L = L, Opt = opt, MinL = L.Min(), MaxL = L.Max(), ShortFaces = Split(r, "EM", lMin).Count(v => v < lMin), SumL = L.Sum() };
        lc.Controls = a.controles_m.Select(sm => PointAt(r, (long)(sm * 1000))).Select(p => (p.x / 1000, p.y / 1000, p.tx, p.ty)).ToArray();
        return lc;
    }

    /// <summary>Along-trace position and signed distance (left positive) of the nearest polyline point (mm).</summary>
    public static (double s, double d) Nearest(Resolved r, double px, double py)
    {
        double best = double.MaxValue, bs = 0, bd = 0;
        for (int k = 0; k + 1 < r.Poly.Count; k++)
        {
            double ax = r.Poly[k].X, ay = r.Poly[k].Y, dx = r.Poly[k + 1].X - ax, dy = r.Poly[k + 1].Y - ay, l2 = dx * dx + dy * dy;
            double u = Math.Clamp(((px - ax) * dx + (py - ay) * dy) / l2, 0, 1), qx = ax + u * dx - px, qy = ay + u * dy - py, d2 = qx * qx + qy * qy;
            if (d2 < best) { best = d2; double l = Math.Sqrt(l2); bs = r.PolyS[k] + u * (r.PolyS[k + 1] - r.PolyS[k]); bd = (dx * (py - ay) - dy * (px - ax)) / l; }
        }
        return (bs, Math.Abs(bd) < Math.Sqrt(best) - 1e-6 ? Math.Sign(bd) * Math.Sqrt(best) : bd);
    }

    public static (double x, double y, double tx, double ty) PointAt(Resolved r, long s)
    {
        for (int k = 0; k + 1 < r.Poly.Count; k++)
            if (r.PolyS[k + 1] >= s)
            {
                double dx = r.Poly[k + 1].X - r.Poly[k].X, dy = r.Poly[k + 1].Y - r.Poly[k].Y, l = Math.Sqrt(dx * dx + dy * dy);
                double u = (double)(s - r.PolyS[k]) / Math.Max(1, r.PolyS[k + 1] - r.PolyS[k]);
                return (r.Poly[k].X + u * dx, r.Poly[k].Y + u * dy, dx / l, dy / l);
            }
        throw new ArgumentException("s beyond the trace");
    }

    /// <summary>Faces of the control section: E/S faces whose two cell centres lie within band of P and on opposite sides of the cut.</summary>
    public static List<(int i, int d, int sign)> Section(Geo g, (double x, double y, double tx, double ty) p, double band)
    {
        var res = new List<(int, int, int)>();
        double Side(int i) => ((i % g.Nx + 0.5) * g.Dx - p.x) * p.tx + ((i / g.Nx + 0.5) * g.Dx - p.y) * p.ty;
        bool In(int i) { double ex = (i % g.Nx + 0.5) * g.Dx - p.x, ey = (i / g.Nx + 0.5) * g.Dx - p.y; return ex * ex + ey * ey <= band * band; }
        for (int i = 0; i < g.N; i++)
        {
            if (!In(i)) continue;
            for (int d = 0; d < 2; d++)
            {
                if (!g.HasNb(i, d)) continue; int j = g.Nb(i, d); if (!In(j)) continue;
                bool si = Side(i) >= 0, sj = Side(j) >= 0;
                if (si != sj) res.Add((i, d, sj ? 1 : -1));
            }
        }
        return res;
    }

    // ------------------------------------------------------------------ runs
    public sealed class Out
    {
        public double[][] Qc = []; public double Field, Stored; public long Imb, Neg, CapHits, Substeps; public float CMaxC, CMaxS, WarmC; public long WarmCap;
        public ulong Hash, HashV;
    }

    public static Out Run(Cfg c, Caso cs, (double x, double y, double tx, double ty)[] controls, int threads, bool reference, float floorH, Func<CanalWater, int, double>? fieldOf = null)
    {
        var a = c.linea; var g = cs.G; var p = c.agua;
        if (reference) { p = System.Text.Json.JsonSerializer.Deserialize<AguaP>(System.Text.Json.JsonSerializer.Serialize(c.agua))!; p.retardo_r = 1; }
        var m = new CanalWater(g, p, cs.V0) { Threads = threads, PlannerChannelAware = cs.PlannerChannelAware, PlannerFloorH = floorH };
        var secs = controls.Select(k => Section(g, k, a.banda_control_m)).ToArray();
        var o = new Out { Qc = controls.Select(_ => new double[cs.Steps]).ToArray() };
        long[] acc = new long[controls.Length];
        m.AfterSubstep = _ => { for (int k = 0; k < secs.Length; k++) foreach (var (i, d, sg) in secs[k]) acc[k] += sg * m.MoveOf(d, i); };
        double carry = 0;
        for (int s = 0; s < cs.Steps; s++)
        {
            Array.Clear(acc);
            if (s == 2 * p.retardo_r) { o.WarmC = m.MaxCourantChannel; o.WarmCap = m.CapHits; m.MaxCourantChannel = 0; m.MaxCourantSurface = 0; m.CapHits = 0; }
            int n = m.PlanSubsteps(); var u = CanalWater.InflowUnits(ref carry, cs.Q, n, p.paso_mundo_s, p.UnitM3);
            m.Advance(n, u);
            for (int k = 0; k < acc.Length; k++) o.Qc[k][s] = acc[k] * p.UnitM3 / p.paso_mundo_s;
        }
        double field = 0;
        if (reference) { float depth = a.profundidad_zanja_m; for (int i = 0; i < g.N; i++) { float ground = g.Z[i] + (cs.Canal.Contains(i) ? depth : 0f); field += Math.Max(0, m.Eta(i, m.V[i]) - ground) * g.Dx * g.Dx; } }
        else for (int i = 0; i < g.N; i++) field += m.AboveGround(i);
        o.Field = field; o.Stored = m.Stored() * p.UnitM3; o.Imb = m.Imbalance(); o.Neg = m.Negatives; o.CapHits = m.CapHits; o.Substeps = m.Substeps;
        o.CMaxC = m.MaxCourantChannel; o.CMaxS = m.MaxCourantSurface; o.Hash = m.Hash(); o.HashV = m.HashV();
        return o;
    }

    /// <summary>The verdad: the same canal aligned with the grid at 0.5 m (S-7 reference, R = 1), controls along it.</summary>
    public static Out Reference(Cfg c, float w, double q, int threads)
    {
        var cs = Escenarios.Linea(c, new Escenarios.LineSpec(1, 0, w, q, "ref"));
        var a = c.linea; double oy = (int)(a.margen_m / a.celda_m) * a.celda_m + a.celda_m / 2.0;
        var ctr = a.controles_m.Select(sm => (a.celda_m / 2.0 + sm, oy, 1.0, 0.0)).ToArray();
        return Run(c, cs, ctr, threads, true, 0f);
    }

    public sealed record Verdict(bool M1, bool M2, bool M3, bool M4, bool M5, bool M6, bool M7, bool M8)
    {
        public bool All => M1 && M2 && M3 && M4 && M5 && M6 && M7 && M8;
        public bool AllButT50 => M1 && M3 && M4 && M5 && M6 && M7 && M8;
        public override string ToString() => All ? "PASS" : "FAIL[" + string.Join(',', new[] { ("M1", M1), ("M2", M2), ("M3", M3), ("M4", M4), ("M5", M5), ("M6", M6), ("M7", M7), ("M8", M8) }.Where(x => !x.Item2).Select(x => x.Item1)) + "]";
    }

    public static string Report(Cfg c, string name, Out r, Out rf, double q, Libcase? lc, out Verdict v)
    {
        var a = c.linea; var parts = new List<string>(); bool m1 = true, m2 = true, m5 = true;
        for (int k = 0; k < r.Qc.Length; k++)
        {
            var s = r.Qc[k]; double steady = s.Skip(s.Length - 10).Average(); int t50 = Array.FindIndex(s, x => x >= 0.5 * q);
            var sr = rf.Qc[k]; double steadyR = sr.Skip(sr.Length - 10).Average(); int t50R = Array.FindIndex(sr, x => x >= 0.5 * q);
            double err = 100 * (steady - steadyR) / steadyR; m1 &= Math.Abs(err) <= 5;
            double dt = t50 < 0 || t50R < 0 ? double.NaN : 100.0 * (t50 - t50R) / t50R;
            if (k == r.Qc.Length - 1) { m2 = !double.IsNaN(dt) && Math.Abs(dt) <= 10 + 1e-9; m5 = steady >= 0.95 * q; }
            parts.Add($"s={a.controles_m[k]}: steady={Log.F(100 * steady / q, "0.0")}% err={Log.F(err, "0.0")}% t50={(t50 < 0 ? "never" : t50.ToString())} ref={t50R} dt50={(double.IsNaN(dt) ? "n/a" : Log.F(dt, "0"))}%");
        }
        double stErr = 100 * (r.Stored - rf.Stored) / rf.Stored, vin = q * a.horas * 3600;
        v = new Verdict(m1, m2, Math.Abs(stErr) <= 10, r.Field <= rf.Field + 0.001 * vin, m5, r.CMaxC <= 1f, r.Neg == 0, r.Imb == 0);
        string geo = lc == null ? "" : $" T_mm={lc.R.T} sumL_mm={lc.SumL} sum_ok={lc.SumL == lc.R.T} faces={lc.L.Length} cells={lc.R.Cells.Count} Lmin_mm={lc.MinL} Lmax_mm={lc.MaxL} EM_faces_below_1414={lc.ShortFaces} corners={lc.R.Corners} repeated_cell={lc.R.RepeatedCell} repeated_face={lc.R.RepeatedFace}";
        return $"{name}: {v} | {string.Join(" | ", parts)} | stored={Log.F(r.Stored, "0.0")} m3 ({Log.F(stErr, "0.0")}%) field={Log.F(r.Field, "0.00")} m3 (ref {Log.F(rf.Field, "0.00")}) courant_regime ch={Log.F(r.CMaxC, "0.00")} surf={Log.F(r.CMaxS, "0.00")} startup ch={Log.F(r.WarmC, "0.00")} cap_hits startup={r.WarmCap} regime={r.CapHits} negatives={r.Neg} imbalance={r.Imb} substeps={r.Substeps}{geo} hash={r.Hash:x16}";
    }

    // ------------------------------------------------------------------ batches
    public static readonly double[] Angles = [0, 5, 10, 22.5, 30, 37, 45];
    public static readonly long[] Radii = [2000, 3000, 5000, 8000, 12000, 20000, 50000];
    public static readonly Mm2 Offset = new(1137, 1291); // start away from the cell centre (in-cell offset kept by Build)

    public static List<(string name, List<Prim> st)> Rectas(Cfg c)
    {
        long T = (long)(c.linea.largo_m * 1000);
        var l = Angles.Select(an => ($"recta-{Log.F(an, "0.#")}", Line(Offset, an, T))).ToList();
        // CA-39: 45° through cell centres
        l.Add(("recta-45-centros", Line(new Mm2(1000, 1000), 45, T)));
        return l;
    }

    public static List<(string name, List<Prim> st)> Arcos(Cfg c)
    {
        long T = (long)(c.linea.largo_m * 1000);
        var l = Radii.Select(r => ($"meandro-R{r / 1000}", Meander(Offset, r, T))).ToList();
        l.Add(("giro-90", Turn(Offset, 22.5, T)));
        // S-7c change 1: a trace that mixes densities (0° then 45°) to separate U from UP
        var a0 = Line(Offset, 0, T / 2); l.Add(("mixto-0-45", [a0[0], Line(a0[0].B, 45, T - T / 2)[0]]));
        return l;
    }

    public static void RunBatch(Cfg c, Log log, int threads, string which, string[] opts)
    {
        var a = c.linea;
        var strokes = which == "rectas" ? Rectas(c) : Arcos(c);
        log.Line($"LIBRE {which}: 300 m trace, acequia slope {a.pendiente_acequia} along s, field slope {a.pendiente_campo}, trench {a.profundidad_zanja_m} m, {a.horas} h, controls s={string.Join('/', a.controles_m)} m (disc {a.banda_control_m} m), planner SCp, R={c.agua.retardo_r}, options {string.Join(',', opts)}");
        var refs = new Dictionary<float, Out>();
        for (int wi = 0; wi < a.anchos_m.Length; wi++)
        {
            float w = a.anchos_m[wi]; double q = a.caudales_m3s[wi];
            var rf = Reference(c, w, q, threads); refs[w] = rf;
            var t50 = rf.Qc.Select(s => Array.FindIndex(s, x => x >= 0.5 * q)).ToArray();
            log.Line($"REF w={w} q={q}: stored={Log.F(rf.Stored, "0.0")} m3 field={Log.F(rf.Field, "0.00")} t50={string.Join('/', t50)} min imbalance={rf.Imb} negatives={rf.Neg}");
        }
        foreach (var (name, st) in strokes)
            for (int wi = 0; wi < a.anchos_m.Length; wi++)
            {
                float w = a.anchos_m[wi]; double q = a.caudales_m3s[wi];
                foreach (var opt in opts)
                    foreach (var (load, floorH) in new[] { ("aislada", 0f), ("con-rio", a.h_rio_m) })
                    {
                        var lc = Build(c, $"{opt}-{name}-w{w}", st, opt, w, q);
                        var r = Run(c, lc.C, lc.Controls, threads, false, floorH);
                        log.Line("LIBRE " + Report(c, $"{name} w={w} {opt} [{load}]", r, refs[w], q, lc, out _));
                    }
            }
    }

    /// <summary>A3-2 (CA-39): 45° through cell centres with slope 0.003: interior face lengths and bed drop.</summary>
    public static void Ca39(Cfg c, Log log)
    {
        var st = Line(new Mm2(1000, 1000), 45, 300_000);
        foreach (var opt in new[] { "U", "EM", "EMf" })
        {
            var r = Resolve(st); var L = Split(r, opt, GeoRound(CellMm / Math.Sqrt(2)));
            var inner = L.Skip(1).Take(L.Length - 2).ToArray();
            log.Line($"CA39 {opt}: faces={L.Length} corners={r.Corners} interior L min/max = {inner.Min()}/{inner.Max()} mm (1414 ± 1: {inner.All(v => Math.Abs(v - 1414) <= 1)}) first={L[0]} last={L[^1]} bed drop interior = {Log.F(0.003 * inner.Min() / 1000, "0.00000")}..{Log.F(0.003 * inner.Max() / 1000, "0.00000")} m sum={L.Sum()} T={r.T}");
        }
    }

    // ------------------------------------------------------------------ A6-1: twin determinism
    public static Caso Named(Cfg c, string name) => name switch
    {
        "LIB-EM-22.5-w1" => Build(c, name, Line(Offset, 22.5, 300_000), "EM", 1f, 0.06).C,
        "LIB-EMf-R5-w1" => Build(c, name, Meander(Offset, 5000, 300_000), "EMf", 1f, 0.06).C,
        "LIB-U-10-w0.5" => Build(c, name, Line(Offset, 10, 300_000), "U", 0.5f, 0.03).C,
        _ => throw new ArgumentException(name)
    };
    public static readonly string[] DetCases = ["LIB-EM-22.5-w1", "LIB-EMf-R5-w1", "LIB-U-10-w0.5"];

    public static void RunDet(Cfg c, Log log)
    {
        foreach (var name in DetCases)
        {
            var hs = new List<string>(); long imb = 0;
            foreach (int th in new[] { 16, 16, 1 }) { var m = Escenarios.RunTwin(c, Named(c, name), th, out _); hs.Add($"{m.Hash():x16}"); imb = Math.Max(imb, Math.Abs(m.Imbalance())); }
            log.Line($"DET twin {name}: threads 16/16/1 hashes {string.Join(' ', hs)} identical={hs.Distinct().Count() == 1} max_abs_imbalance={imb}");
        }
    }

    // ------------------------------------------------------------------ A4: recompute cost
    public static List<List<Prim>> RandomStrokes(int count, ulong seed)
    {
        var rng = new Rng(seed); var res = new List<List<Prim>>(); long side = 4_000_000, len = 200_000;
        for (int k = 0; k < count; k++)
        {
            var p0 = new Mm2(300_000 + (long)(rng.Unit() * (side - 600_000)), 300_000 + (long)(rng.Unit() * (side - 600_000)));
            double ang = rng.Unit() * 360; int kind = rng.Int(3);
            if (kind == 0) { res.Add(Line(p0, ang, len)); continue; }
            long r = 5000 + (long)(rng.Unit() * 45000);
            // arc of up to 90° from p0 with heading ang, turning left or right
            double turn = (0.25 + rng.Unit() * 0.75) * Math.PI / 2 * (rng.Int(2) == 0 ? 1 : -1);
            long chord = GeoRound(2 * r * Math.Sin(Math.Abs(turn) / 2)), sag = -GeoRound(r * (1 - Math.Cos(turn / 2))) * Math.Sign(turn);
            double ca = ang * Math.PI / 180 + turn / 2;
            var p1 = new Mm2(p0.X + GeoRound(chord * Math.Cos(ca)), p0.Y + GeoRound(chord * Math.Sin(ca)));
            var arc = new Prim(p0, p1, sag);
            if (kind == 1) { res.Add([arc]); continue; }
            double h = ang * Math.PI / 180 + turn; long arcLen = Resolve([arc]).T;
            var tail = Line(p1, h * 180 / Math.PI, Math.Max(1000, len - arcLen));
            res.Add([arc, tail[0]]);
        }
        return res;
    }

    /// <summary>Where the chain first revisits a cell: the cells around it and the polyline vertices nearby (diagnostic).</summary>
    private static string Diag(Resolved r)
    {
        var first = new Dictionary<(int, int), int>();
        for (int k = 0; k < r.Cells.Count; k++)
        {
            if (first.TryGetValue(r.Cells[k], out int k0))
            {
                long s0 = k0 > 0 ? r.FaceS[k0 - 1] : 0, s1 = r.FaceS[k - 1];
                var verts = Enumerable.Range(0, r.Poly.Count).Where(i => r.PolyS[i] >= s0 - 50 && r.PolyS[i] <= s1 + 50).Select(i => $"({r.Poly[i].X},{r.Poly[i].Y})");
                return $"revisit cell {r.Cells[k]} at chain {k0} and {k}, s {s0}..{s1} mm; cells {string.Join(' ', r.Cells.Skip(Math.Max(0, k0 - 1)).Take(k - k0 + 3))}; vertices {string.Join(' ', verts)}";
            }
            first[r.Cells[k]] = k;
        }
        return "";
    }

    public static void RunRecalculo(Cfg c, Log log)
    {
        long lMin = GeoRound(CellMm / Math.Sqrt(2));
        foreach (int count in new[] { 200, 2000 })
        {
            var strokes = RandomStrokes(count, 20261203);
            ulong Resolve1(int threads)
            {
                var hs = new ulong[strokes.Count];
                Parallel.For(0, strokes.Count, new ParallelOptions { MaxDegreeOfParallelism = threads }, k =>
                {
                    var r = Resolve(strokes[k]); var L = Split(r, "U", lMin);
                    if (L.Sum() != r.T) throw new InvalidOperationException("sum");
                    ulong h = Fnv.Add(Fnv.Seed, L); foreach (var cc in r.Cells) h = Fnv.Add(h, new[] { cc.x, cc.y }); hs[k] = h;
                });
                return Fnv.Add(Fnv.Seed, hs);
            }
            Resolve1(16); // warm-up
            foreach (int th in new[] { 1, 16 })
            {
                var ms = new List<double>(); ulong h = 0;
                for (int pass = 0; pass < 3; pass++) { var t0 = Stopwatch.GetTimestamp(); h = Resolve1(th); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); }
                log.Line($"RECALC acequias={count} (200 m each) threads={th}: ms median={Log.F(Escenarios.Median(ms), "0.00")} max={Log.F(ms.Max(), "0.00")} hash={h:x16}");
            }
            long faces = 0, prims = 0, polyPts = 0, minL = long.MaxValue, maxL = 0; int bad = 0;
            int exc = 0; foreach (var st in strokes) { var r = Resolve(st); var L = Split(r, "U", lMin); faces += L.Length; exc += r.Excursions; prims += st.Count; polyPts += r.Poly.Count; minL = Math.Min(minL, L.Min()); maxL = Math.Max(maxL, L.Max()); if (r.RepeatedCell || r.RepeatedFace) { bad++; if (bad <= 5) log.Line($"RECALC invalid: prims={string.Join(" ; ", st.Select(p => $"({p.A.X},{p.A.Y})->({p.B.X},{p.B.Y}) sag={p.Sag}"))} repeated_cell={r.RepeatedCell} repeated_face={r.RepeatedFace} cells={r.Cells.Count} corners={r.Corners} {Diag(r)}"); } }
            log.Line($"RECALC acequias={count}: primitives={prims} (stroke bytes ≈ {prims * 24 + count * 16}: 2 Mm2 x 8 B + sag 8 B per primitive) faces={faces} (face list bytes ≈ {faces * 8}: cell 4 B + dir/flags 2 B + L 2 B) polyline_points={polyPts} L min/max={minL}/{maxL} mm (split U) excursions_dropped={exc} invalid_chains={bad}");
        }
    }
}
