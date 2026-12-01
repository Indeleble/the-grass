// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Generator: skeleton (axis, start curve, pieces and features placed by keyed random) → per-chunk relief (pure function of the
// cell) → global remate (priority-flood+ε drainage, rock marking) → base column, static water map, vegetation.
using System.Diagnostics;

namespace Gen;

public enum F : byte { None = 0, Cauce = 1, Conexion = 2, Charca = 3, Meandro = 4, Rambla = 5, Aflor = 6, Lecho = 7, Llanura = 8, Terraza = 9, Escarpe = 10, Ladera = 11, Meseta = 12 }

[Flags]
public enum Fl : byte { None = 0, Roca = 1, Arena = 2, Pieza = 4, Rellano = 8, Corregida = 16, CurvaEscarpe = 32, Orilla = 64 }

public static class Sub { public const byte Roca = 1, Grava = 2, Arena = 3, Limo = 4, Arcilla = 5; public static readonly string[] Name = { "-", "roca", "grava", "arena", "limo", "arcilla" }; }

/// <summary>Arc feature: abandoned meander or the charca (a depression of given bottom along an arc, walls to the surface).</summary>
public sealed class Arc
{
    public double Cx, Cy, R, HalfBottom, WallW, TanWall;
    public double E0x, E0y, E1x, E1y; // ends of the gap (the arc is the complement of the gap, gap < 180°)
    public double Bottom;             // absolute (m)
    public double MinX, MinY, MaxX, MaxY;
    public bool SmallIsGap;           // gap < 180° (meanders) or arc < 180° (charca)
    public double Tc;                 // axis abscissa of its anchor
    public int Side;
    /// <summary>Distance from p to the arc centre line.</summary>
    public double Dist(double px, double py)
    {
        double vx = px - Cx, vy = py - Cy;
        // Ends E0, E1 are shared by the arc and the gap: the gap sweeps E1 → E0 ccw, the arc sweeps E0 → E1 ccw.
        bool inArc = SmallIsGap
            ? !((E1x * vy - E1y * vx) >= 0 && (vx * E0y - vy * E0x) >= 0)
            : (E0x * vy - E0y * vx) >= 0 && (vx * E1y - vy * E1x) >= 0;
        if (inArc) { double r = Math.Sqrt(vx * vx + vy * vy); return Math.Abs(r - R); }
        double ax = Cx + E0x * R - px, ay = Cy + E0y * R - py, bx = Cx + E1x * R - px, by = Cy + E1y * R - py;
        return Math.Sqrt(Math.Min(ax * ax + ay * ay, bx * bx + by * by));
    }
}

public sealed class Seg
{
    public double Ax, Ay, Bx, By, HalfW, HalfBottom, TanWall, Len;
    public double MinX, MinY, MaxX, MaxY;
    public double[] Zr = [];  // bed (m) every metre from A (mouth) to B (head)
    public double Tmouth;
    public int Side;
    public bool Project(double px, double py, out double q, out double r)
    {
        double dx = Bx - Ax, dy = By - Ay;
        q = ((px - Ax) * dx + (py - Ay) * dy) / Len;
        double cx = (px - Ax) * dy - (py - Ay) * dx; r = Math.Abs(cx) / Len;
        return q >= 0 && q <= Len;
    }
    public double BedAt(double q) { int i = (int)Math.Floor(q); if (i >= Zr.Length - 1) return Zr[^1]; double f = q - i; return Zr[i] + (Zr[i + 1] - Zr[i]) * f; }
}

public sealed class Outcrop
{
    public int Id; public double Cx, Cy, R, H0; public bool Start;
    public long VolumeCm3; public List<int> Cells = new(); public List<int> BaseU = new();
}

public readonly record struct Plant(int Cell, byte Species, ushort Age); // species: 1 chopo, 2 nopal, 3 ribera, 4 xerófila

public sealed class Ctx
{
    public CancellationToken Token;
    long _last = Stopwatch.GetTimestamp();
    public double MaxGapMs;
    readonly object _l = new();
    public void Check()
    {
        Token.ThrowIfCancellationRequested();
        long now = Stopwatch.GetTimestamp();
        lock (_l) { double g = Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds; if (g > MaxGapMs) MaxGapMs = g; _last = now; }
    }
}

public sealed partial class World
{
    public const double Cell = 2.0;        // ADR-0008 D1 (technical constant)
    public const int Chunk = 16;           // ADR-0008 D5
    public readonly P Pm; public readonly KeyedRandom Rnd; public readonly Noise Noise;
    public readonly int W, N, CW, NC;      // cells per side, cells, chunks per side, chunks
    public Axis Ax = null!;
    public int[] H, Base; public byte[] Form, Level, Flags, Water, Capa, Fondo; public int[] TechoFondo, SDm, DCm;
    public int[][] Cand; public bool[] Far;
    public List<Seg> Ramblas = new(); public List<Arc> Meanders = new(); public Arc Charca = null!; public Seg Conexion = null!;
    public List<Outcrop> Outcrops = new();
    public List<Plant> Plants = new();
    public int StartCell; public double StartX, StartY, StartS; public int CharcaNearestCell = -1;
    public double TApex, Wlad, HmAbs, SFar, ZMid;
    public int[] RegCells = [], RegDelta = [], RegClip = []; public byte[] RegType = []; // registro de correcciones: 1 clip, 2 drain
    public int PieceRaiseViolations, DrainRaised;
    public Dictionary<string, double> PhaseMs = new();
    public string ChunkOrder = "filas"; public int Threads = Environment.ProcessorCount; public ulong OrderSalt = 1;
    public Ctx Ctx = new();
    public int[] WaterDepth = [];
    public double SettleDepthM;
    // terrace geometry
    readonly double wc, wb, bt, L, E, P0, tanEsc, drain, W_t, tanLad;

    public World(P p, string seed)
    {
        Pm = p; Rnd = new KeyedRandom(seed);
        W = (int)Math.Round(p.tamano_mapa_m / Cell); N = W * W; CW = W / Chunk; NC = CW * CW;
        if (W % Chunk != 0) throw new InvalidDataException("map side must be a multiple of 16 cells (ADR-0008 D1)");
        Noise = new Noise(Rnd, p.tamano_mapa_m, p.tec_ruido_escala_m, p.tec_ruido_octavas, p.ruido_variante);
        H = new int[N]; Base = new int[N]; Form = new byte[N]; Level = new byte[N]; Flags = new byte[N]; Water = new byte[N];
        Capa = new byte[N]; Fondo = new byte[N]; TechoFondo = new int[N]; SDm = new int[N]; DCm = new int[N];
        Cand = new int[NC][]; Far = new bool[NC]; ChCand = new int[NC][];
        wc = Math.Max(p.ancho_cauce_m / 2, 0.75 * Cell); wb = p.ancho_lecho_seco_m / 2; bt = p.tec_transicion_lecho_llanura_m;
        L = p.altura_llanura_sobre_cauce_m; E = p.altura_escalon_terraza_m; P0 = p.profundidad_cauce_m;
        tanEsc = DetMath.TanDeg(p.tec_pendiente_escarpe_grados);
        drain = DetMath.TanDeg(p.pendiente_drenaje_min_grados) * p.tec_factor_caida_terraza;
        W_t = p.ancho_terraza_m; tanLad = DetMath.TanDeg(p.tec_pendiente_ladera_grados);
    }

    // ---------------- Bands (lateral geometry at abscissa t on a side) ----------------
    public struct Bands { public double Wl, Foot; public double[] S0, STop, SInner; public double SL, Hb; }

    public Bands BandsAt(double t, int side)
    {
        var b = new Bands { S0 = new double[Pm.niveles_terraza], STop = new double[Pm.niveles_terraza], SInner = new double[Pm.niveles_terraza] };
        double wl = Pm.ancho_llanura_aluvial_m;
        if (side == Ax.OuterSign)
        {
            double f = Math.Abs(t - TApex);
            wl = Pm.ancho_llanura_aluvial_m * DetMath.SmootherStep((f - Pm.tec_curva_inicio_semilongitud_m) / Pm.tec_curva_inicio_transicion_m);
        }
        b.Wl = wl;
        double baseLvl = wl >= bt ? L : P0 + (L - P0) * DetMath.SmootherStep(wl / bt);
        b.Foot = baseLvl;
        double s0 = wb + wl;
        for (int k = 0; k < Pm.niveles_terraza; k++)
        {
            double top = L + (k + 1) * E;
            b.S0[k] = s0; b.STop[k] = s0 + (top - baseLvl) / tanEsc; b.SInner[k] = b.STop[k] + W_t;
            baseLvl = top + W_t * drain; s0 = b.SInner[k];
        }
        b.SL = s0; b.Hb = baseLvl;
        return b;
    }

    /// <summary>Lateral profile: absolute height (m) before noise, form, terrace level, sand flag.</summary>
    public double Profile(double sa, double t, in Bands b, out F form, out byte level, out bool sand)
    {
        double z = Ax.ZAt(t); level = 0; sand = false;
        if (sa <= wc) { form = F.Cauce; return z; }
        if (sa <= wb) { form = F.Lecho; return z + P0; }
        if (sa <= wb + b.Wl)
        {
            form = F.Llanura; sand = sa <= wb + Pm.ancho_franja_arena_m;
            double x = sa - wb; return z + (x < bt ? P0 + (L - P0) * DetMath.SmootherStep(x / bt) : L);
        }
        double lvl = b.Foot;
        for (int k = 0; k < Pm.niveles_terraza; k++)
        {
            double top = L + (k + 1) * E;
            if (sa <= b.STop[k]) { form = F.Escarpe; level = (byte)(k + 1); return z + lvl + (sa - b.S0[k]) * tanEsc; }
            if (sa <= b.SInner[k]) { form = F.Terraza; level = (byte)(k + 1); return z + top + (sa - b.STop[k]) * drain; }
            lvl = top + W_t * drain;
        }
        double hbAbs = z + b.Hb;
        if (sa <= b.SL + Wlad) { form = F.Ladera; return hbAbs + (HmAbs - hbAbs) * DetMath.SmootherStep((sa - b.SL) / Wlad); }
        form = F.Meseta; return HmAbs;
    }

    double Ramp(double x) => DetMath.SmootherStep(x / Pm.tec_ruido_rampa_m);

    /// <summary>Noise amplitudes: 0 on pieces, terraces and scarps (G5); llanura small; slopes and plateaus large.</summary>
    public void NoiseAmp(double sa, in Bands b, out double coarse, out double fine)
    {
        coarse = 0; fine = 0;
        if (sa > wb + bt && sa < b.S0[0])
        {
            double m = Ramp(sa - wb - bt) * Ramp(b.S0[0] - sa);
            coarse = Pm.tec_ruido_llanura_m * m; fine = 0; return;
        }
        if (sa > b.SL)
        {
            double m = Ramp(sa - b.SL);
            double a = Pm.tec_ruido_ladera_m + (Pm.tec_ruido_meseta_m - Pm.tec_ruido_ladera_m) * DetMath.SmootherStep((sa - b.SL) / Wlad);
            coarse = a * m; fine = Pm.tec_ruido_fino_m * m;
        }
    }

    // ---------------- Skeleton ----------------
    static readonly ulong PurSk = KeyedRandom.Purpose("generacion.esqueleto");

    public void Skeleton()
    {
        var p = Pm;
        Ax = Axis.Build(p, Rnd);
        TApex = Ax.T[Ax.Apex];
        BuildChannel();
        ZMid = Ax.ZAt(Ax.Length / 2);
        var bNom = BandsAt(-1e9, -Ax.OuterSign); // full-width bands (nominal)
        double hm = Rnd.Range(PurSk, p.tec_meseta_min_m, p.tec_meseta_max_m, 1);
        HmAbs = ZMid + bNom.Hb + hm;
        Wlad = Math.Max(p.ancho_ladera_min_m, 1.875 * hm / tanLad);
        SFar = bNom.SL + Wlad + 4 * Cell;

        // Start point (rule 3): outer bank of the start curve, on the apex normal, closest to the map centre.
        var (nx, ny) = Ax.NormalAt(Ax.Apex);
        double ax = Ax.X[Ax.Apex], ay = Ax.Y[Ax.Apex], C = p.tamano_mapa_m / 2;
        var bA = BandsAt(TApex, Ax.OuterSign);
        // SP-1b edge fix: one cell of margin (the start snaps to a cell centre; its disc left terrace 1 in ~40 seeds)
        double sMin = bA.STop[0] + p.radio_inicio_llano_m + p.ancho_fundido_remate_m + Cell;
        double sMax = bA.STop[0] + W_t - p.radio_inicio_llano_m - p.ancho_fundido_remate_m - Cell;
        double cOff = Ax.OuterSign * ((C - ax) * nx + (C - ay) * ny);
        StartS = cOff > sMin ? Math.Min(cOff, sMax) : sMin;
        double sx = ax + Ax.OuterSign * nx * StartS, sy = ay + Ax.OuterSign * ny * StartS;
        int ci = (int)Math.Floor(sx / Cell), cj = (int)Math.Floor(sy / Cell);
        StartCell = cj * W + ci; StartX = (ci + 0.5) * Cell; StartY = (cj + 0.5) * Cell;

        PlaceCharca(nx, ny);
        PlaceRamblas();
        PlaceMeanders();
    }

    (double x, double y, double nx, double ny, double z) AxisAt(double t)
    {
        int k = Array.BinarySearch(Ax.T, t); if (k < 0) k = ~k - 1; k = Math.Clamp(k, 0, Ax.N - 2);
        double f = (t - Ax.T[k]) / (Ax.T[k + 1] - Ax.T[k]);
        double x = Ax.X[k] + (Ax.X[k + 1] - Ax.X[k]) * f, y = Ax.Y[k] + (Ax.Y[k + 1] - Ax.Y[k]) * f;
        var (nx, ny) = Ax.NormalAt(k);
        return (x, y, nx, ny, Ax.ZAt(t));
    }

    Arc MakeArc(double cx, double cy, double towardX, double towardY, double gapDeg, double halfBottom, double depth, double bottom)
    {
        double tw = DetMath.TanDeg(Pm.tec_pared_grados);
        double g = DetMath.DegToRad(gapDeg / 2), c = DetMath.Cos(g), s = DetMath.Sin(g);
        // E0 = toward rotated by +g, E1 = toward rotated by −g  → gap spans from E1 ccw to E0
        var a = new Arc { Cx = cx, Cy = cy, R = Pm.radio_meandro_m, HalfBottom = halfBottom, TanWall = tw, WallW = depth / tw, Bottom = bottom, SmallIsGap = gapDeg < 180 };
        a.E0x = towardX * c - towardY * s; a.E0y = towardX * s + towardY * c;
        a.E1x = towardX * c + towardY * s; a.E1y = -towardX * s + towardY * c;
        double ext = a.R + halfBottom + a.WallW + Cell;
        a.MinX = cx - ext; a.MaxX = cx + ext; a.MinY = cy - ext; a.MaxY = cy + ext;
        return a;
    }

    void PlaceCharca(double nxA, double nyA)
    {
        var p = Pm;
        double sg = Rnd.Unit(PurSk, 10) < 0.5 ? -1 : 1;
        double tch = TApex + sg * p.tec_charca_desfase_m;
        var (x, y, nx, ny, z) = AxisAt(tch);
        int o = Ax.OuterSign;
        double cx = x + o * nx * p.tec_charca_centro_m, cy = y + o * ny * p.tec_charca_centro_m;
        double depthBelowLecho = P0 + p.profundidad_charca_m;
        // gap faces the channel; one gap end gets the connection
        var arc = MakeArc(cx, cy, -o * nx, -o * ny, 360 - p.tec_apertura_charca_grados, p.ancho_meandro_m / 2, depthBelowLecho, 0);
        arc.Tc = tch; arc.Side = o;
        bool useE0 = Rnd.Unit(PurSk, 11) < 0.5;
        double ex = cx + (useE0 ? arc.E0x : arc.E1x) * arc.R, ey = cy + (useE0 ? arc.E0y : arc.E1y) * arc.R;
        var cp = Ch ?? Ax; // SP-1b: the connection joins the channel, not the valley axis
        var pr = cp.ProjectBrute(ex, ey);
        double fx = cp.X[pr.Seg] + (cp.X[pr.Seg + 1] - cp.X[pr.Seg]) * ((pr.T - cp.T[pr.Seg]) / (cp.T[pr.Seg + 1] - cp.T[pr.Seg]));
        double fy = cp.Y[pr.Seg] + (cp.Y[pr.Seg + 1] - cp.Y[pr.Seg]) * ((pr.T - cp.T[pr.Seg]) / (cp.T[pr.Seg + 1] - cp.T[pr.Seg]));
        double zf = cp.ZAt(pr.T);
        arc.Bottom = zf - p.profundidad_charca_m;
        Charca = arc;
        var s = new Seg { Ax = fx, Ay = fy, Bx = ex, By = ey, HalfW = wc, HalfBottom = wc, TanWall = 1e9, Tmouth = pr.T };
        s.Len = Math.Sqrt((ex - fx) * (ex - fx) + (ey - fy) * (ey - fy));
        s.Zr = new[] { zf, zf }; // flat bottom = channel bed at the junction
        SegBox(s);
        Conexion = s;
    }

    void SegBox(Seg s)
    {
        double e = s.HalfW + (s.TanWall < 1e8 ? 3 : 0) + Cell;
        s.MinX = Math.Min(s.Ax, s.Bx) - e; s.MaxX = Math.Max(s.Ax, s.Bx) + e; s.MinY = Math.Min(s.Ay, s.By) - e; s.MaxY = Math.Max(s.Ay, s.By) + e;
    }

    /// <summary>Surface (m) at any point before carving: profile + noise (pure; used to tally rambla beds).</summary>
    public double SurfaceAt(double x, double y)
    {
        var pr = Ax.ProjectBrute(x, y);
        int side = pr.S >= 0 ? 1 : -1; double sa = Math.Abs(pr.S);
        var b = BandsAt(pr.T, side);
        double h = Profile(sa, pr.T, b, out _, out _, out _);
        NoiseAmp(sa, b, out double ca, out double fa);
        if (ca > 0) h += ca * Pm.ruido_amplificador * Noise.Coarse(x, y);
        if (fa > 0) h += fa * Pm.ruido_amplificador * Noise.Fine(x, y);
        return h;
    }

    void PlaceRamblas()
    {
        var p = Pm; ulong pur = KeyedRandom.Purpose("generacion.rambla");
        double hw = p.ancho_rambla_max_m / 2, tw = DetMath.TanDeg(p.tec_pared_grados);
        double keep = p.radio_inicio_llano_m + p.ancho_fundido_remate_m + p.distancia_rambla_rellano_min_m + hw;
        var ts = new List<double>();
        for (int r = 0; r < p.ramblas_laterales; r++)
        {
            Seg? chosen = null;
            for (uint j = 0; j < (uint)p.tec_intentos && chosen == null; j++)
            {
                double t = Rnd.Range(pur, 300, Ax.Length - 300, (ulong)r, j * 2);
                int side = Rnd.Unit(pur, (ulong)r, 1, 0, j) < 0.5 ? -1 : 1;
                if (ts.Any(o => Math.Abs(o - t) < p.tec_rambla_separacion_m)) continue;
                var (x, y, nx, ny, z) = AxisAt(t);
                var b = BandsAt(t, side);
                double sHead = b.SL + 0.6 * Wlad;
                double mx = x + side * nx * wb, my = y + side * ny * wb;
                double hx = x + side * nx * sHead, hy = y + side * ny * sHead;
                // keep inside the map
                double S = p.tamano_mapa_m - 2 * Cell; double len = sHead - wb;
                for (int it = 0; it < 200 && (hx < 2 * Cell || hy < 2 * Cell || hx > S || hy > S); it++) { len -= 10; hx = mx + side * nx * len; hy = my + side * ny * len; }
                if (len < 100) continue;
                var s = new Seg { Ax = mx, Ay = my, Bx = hx, By = hy, HalfW = hw, TanWall = tw, Side = side, Tmouth = t };
                s.HalfBottom = Math.Max(0.5 * Cell, hw - p.profundidad_rambla_m / tw);
                s.Len = Math.Sqrt((hx - mx) * (hx - mx) + (hy - my) * (hy - my));
                if (SegPointDist(s, StartX, StartY) < keep) continue;
                if (SegPointDist(s, Charca.Cx, Charca.Cy) < Charca.R + Charca.WallW + p.distancia_rambla_rellano_min_m + hw) continue;
                SegBox(s);
                chosen = s;
            }
            if (chosen == null) continue; // reported by the checks (count of ramblas)
            ts.Add(chosen.Tmouth);
            Ramblas.Add(chosen);
        }
        // Beds (F2 from the mouth up): z(q) = max(surface − depth·taper, z(q−1) + p·1 m)
        Parallel.ForEach(Ramblas, s =>
        {
            int n = (int)Math.Floor(s.Len) + 1;
            s.Zr = new double[n + 1];
            double z0 = Ax.ZAt(s.Tmouth) + P0;
            s.Zr[0] = z0;
            double ux = (s.Bx - s.Ax) / s.Len, uy = (s.By - s.Ay) / s.Len;
            for (int q = 1; q <= n; q++)
            {
                double qq = Math.Min(q, s.Len);
                double surf = SurfaceAt(s.Ax + ux * qq, s.Ay + uy * qq);
                double d = p.profundidad_rambla_m * DetMath.SmootherStep((s.Len - qq) / 20);
                s.Zr[q] = Math.Max(surf - d, s.Zr[q - 1] + p.pendiente_rambla_min * 1.0);
            }
        });
    }

    static double SegPointDist(Seg s, double px, double py)
    {
        double dx = s.Bx - s.Ax, dy = s.By - s.Ay; double t = ((px - s.Ax) * dx + (py - s.Ay) * dy) / (s.Len * s.Len);
        t = Math.Clamp(t, 0, 1); double qx = s.Ax + dx * t - px, qy = s.Ay + dy * t - py; return Math.Sqrt(qx * qx + qy * qy);
    }

    void PlaceMeanders()
    {
        var p = Pm; ulong pur = KeyedRandom.Purpose("generacion.meandro");
        double tw = DetMath.TanDeg(p.tec_pared_grados), wallW = p.profundidad_meandro_m / tw, foot = p.radio_meandro_m + p.ancho_meandro_m / 2 + wallW;
        for (int m = 0; m < p.meandros_abandonados; m++)
        {
            Arc? chosen = null;
            for (uint j = 0; j < (uint)p.tec_intentos && chosen == null; j++)
            {
                double t = Rnd.Range(pur, 400, Ax.Length - 400, (ulong)m, j * 3);
                int side = Rnd.Unit(pur, (ulong)m, 1, 0, j) < 0.5 ? -1 : 1;
                if (side == Ax.OuterSign && Math.Abs(t - TApex) < p.tec_curva_inicio_semilongitud_m + p.tec_curva_inicio_transicion_m + foot + 50) continue;
                double lo = wb + bt + 5 + foot, hi = wb + p.ancho_llanura_aluvial_m - p.tec_ruido_rampa_m - foot;
                if (hi < lo) break;
                double sc = Rnd.Range(pur, lo, hi, (ulong)m, j * 3 + 1);
                var (x, y, nx, ny, z) = AxisAt(t);
                double cx = x + side * nx * sc, cy = y + side * ny * sc;
                if (cx < foot || cy < foot || cx > p.tamano_mapa_m - foot || cy > p.tamano_mapa_m - foot) continue;
                if (Ramblas.Any(r => SegPointDist(r, cx, cy) < foot + r.HalfW + 20)) continue;
                if (Meanders.Any(o => Math.Sqrt((o.Cx - cx) * (o.Cx - cx) + (o.Cy - cy) * (o.Cy - cy)) < 2 * foot + 30)) continue;
                var a = MakeArc(cx, cy, -side * nx, -side * ny, 360 - p.tec_apertura_meandro_grados, p.ancho_meandro_m / 2, p.profundidad_meandro_m, z + L - p.profundidad_meandro_m);
                a.Tc = t; a.Side = side;
                chosen = a;
            }
            if (chosen != null) Meanders.Add(chosen);
        }
    }
}
