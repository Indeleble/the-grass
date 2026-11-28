// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN
using System.Text.Json;
using Godot;

namespace SpikeGodot;

public sealed class Params
{
    public float Ppm = 8, SepMin = 2, RadioMin = 4, ImanPx = 14, SelTramoPx = 24, CapturaGrados = 4, PasoGrados = 15, PasoDist = 1,
        MuestraLibre = 1.5f, Ancho = 4, TolDist = 0.05f, TolGrados = 0.5f, ObjetivoS = 20, DistReto = 6, AnguloReto = 45, LongMinReto = 8, Jitter = 3;
    public bool AutoPerp = true, Guias = true;

    public static Params Load(string path)
    {
        var p = new Params();
        using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(path));
        foreach (var kv in doc.RootElement.EnumerateObject())
        {
            switch (kv.Name)
            {
                case "pixeles_por_metro": p.Ppm = kv.Value.GetSingle(); break;
                case "separacion_nodos_min_m": p.SepMin = kv.Value.GetSingle(); break;
                case "radio_min_curva_m": p.RadioMin = kv.Value.GetSingle(); break;
                case "distancia_iman_px": p.ImanPx = kv.Value.GetSingle(); break;
                case "distancia_seleccion_tramo_px": p.SelTramoPx = kv.Value.GetSingle(); break;
                case "captura_angulo_grados": p.CapturaGrados = kv.Value.GetSingle(); break;
                case "paso_angulo_grados": p.PasoGrados = kv.Value.GetSingle(); break;
                case "paso_distancia_m": p.PasoDist = kv.Value.GetSingle(); break;
                case "separacion_muestra_libre_m": p.MuestraLibre = kv.Value.GetSingle(); break;
                case "ancho_camino_m": p.Ancho = kv.Value.GetSingle(); break;
                case "tolerancia_distancia_m": p.TolDist = kv.Value.GetSingle(); break;
                case "tolerancia_angulo_grados": p.TolGrados = kv.Value.GetSingle(); break;
                case "objetivo_tiempo_s": p.ObjetivoS = kv.Value.GetSingle(); break;
                case "distancia_reto_paralelo_m": p.DistReto = kv.Value.GetSingle(); break;
                case "angulo_reto_diagonal_grados": p.AnguloReto = kv.Value.GetSingle(); break;
                case "longitud_min_reto_m": p.LongMinReto = kv.Value.GetSingle(); break;
                case "imprecision_raton_px": p.Jitter = kv.Value.GetSingle(); break;
                case "activacion_automatica_perpendicular": p.AutoPerp = kv.Value.GetBoolean(); break;
                case "guias_activas": p.Guias = kv.Value.GetBoolean(); break;
            }
        }
        return p;
    }
}

public enum GuideKind { None, Parallel, Perp, Angle }
public enum SnapKind { None, Node, Segment, GuideCross }
public enum Origin { None, Locked, HeldKey, ToggledKey, Auto }

public sealed class World
{
    public readonly List<Vector2> Nodes = new();
    public readonly List<(int a, int b)> Segs = new();

    public int AddNode(Vector2 p) { Nodes.Add(p); return Nodes.Count - 1; }

    public void AddRoad(params Vector2[] pts)
    {
        int prev = -1;
        foreach (var p in pts) { int n = AddNode(p); if (prev >= 0) Segs.Add((prev, n)); prev = n; }
    }

    public (Vector2 a, Vector2 b) Seg(int i) => (Nodes[Segs[i].a], Nodes[Segs[i].b]);

    public int NearestSeg(Vector2 p, float maxM, out Vector2 foot)
    {
        int best = -1; float bd = maxM; foot = p;
        for (int i = 0; i < Segs.Count; i++)
        {
            var (a, b) = Seg(i);
            var f = Geo.Closest(a, b, p);
            float d = f.DistanceTo(p);
            if (d <= bd) { bd = d; best = i; foot = f; }
        }
        return best;
    }

    /// <summary>Commits a stroke: points snapped to nodes reuse them, points snapped to a tramo split it.</summary>
    public void Commit(List<Vector2> pts, List<(SnapKind kind, int idx)> snaps)
    {
        int prev = -1;
        for (int i = 0; i < pts.Count; i++)
        {
            int n;
            if (snaps[i].kind == SnapKind.Node) n = snaps[i].idx;
            else
            {
                n = AddNode(pts[i]);
                if ((snaps[i].kind == SnapKind.Segment || snaps[i].kind == SnapKind.GuideCross) && snaps[i].idx >= 0 && snaps[i].idx < Segs.Count)
                {
                    var s = Segs[snaps[i].idx]; Segs[snaps[i].idx] = (s.a, n); Segs.Add((n, s.b));
                }
            }
            if (prev >= 0 && prev != n) Segs.Add((prev, n));
            prev = n;
        }
    }
}

public static class Geo
{
    public static Vector2 Closest(Vector2 a, Vector2 b, Vector2 p)
    {
        var ab = b - a; float l2 = ab.LengthSquared();
        if (l2 < 1e-9f) return a;
        float t = Mathf.Clamp((p - a).Dot(ab) / l2, 0, 1);
        return a + ab * t;
    }

    public static float AngleDeg(Vector2 v) => Mathf.RadToDeg(Mathf.Atan2(v.Y, v.X));
    public static float Wrap180(float d) { d %= 360; if (d > 180) d -= 360; if (d <= -180) d += 360; return d; }
    public static Vector2 Dir(float deg) => new(Mathf.Cos(Mathf.DegToRad(deg)), Mathf.Sin(Mathf.DegToRad(deg)));

    /// <summary>Intersection of the infinite line (o,d) with the segment a-b.</summary>
    public static bool LineSeg(Vector2 o, Vector2 d, Vector2 a, Vector2 b, out Vector2 ip)
    {
        ip = default; var e = b - a; float den = d.X * e.Y - d.Y * e.X;
        if (Mathf.Abs(den) < 1e-6f) return false;
        var ao = a - o; float t = (ao.X * e.Y - ao.Y * e.X) / den; float u = (ao.X * d.Y - ao.Y * d.X) / den;
        if (u < 0 || u > 1) return false;
        ip = o + d * t; return true;
    }

    /// <summary>Angle between two directions as lines (0..90).</summary>
    public static float LineAngleDiff(Vector2 u, Vector2 v)
    {
        float d = Mathf.Abs(Wrap180(AngleDeg(u) - AngleDeg(v))); if (d > 90) d = 180 - d; return d;
    }
}

public sealed class GuideState
{
    public GuideKind Forced = GuideKind.None;      // toggled by Z / Y, or Angle after K or J
    public bool HasRef; public Vector2 RefA, RefB; // referencia (tramo)
    public float? Locked;                          // valor bloqueado o escrito: m (paralela) o grados relativos (ángulo)
    public int Side = 1;                           // lado de la paralela
    public void Clear() { Forced = GuideKind.None; HasRef = false; Locked = null; Side = 1; }
}

public struct Input2
{
    public Vector2 Cursor; public bool HasP0; public Vector2 P0; public Vector2 PrevP; public bool HasPrev;
    public bool StartRefValid; public Vector2 StartRefA, StartRefB;
    public bool Shift, MagnetOn, SuspendMagnet;
}

public struct Resolved
{
    public Vector2 Point; public SnapKind Snap; public int NodeIdx, SegIdx;
    public GuideKind Guide; public Origin Origin; public GuideKind Suppressed;
    public Vector2 GuideO, GuideD; public float Value; public bool Locked, Bent;
    public bool Valid; public string Why;
    public Vector2 RefA, RefB; public bool HasRef; public float RefAngleDeg;
}

public static class Resolver
{
    public static Resolved Resolve(Params P, World w, GuideState gs, Input2 inp)
    {
        var r = new Resolved { Point = inp.Cursor, NodeIdx = -1, SegIdx = -1, Valid = true, Why = "" };
        Vector2 C = inp.Cursor;
        bool locked = gs.Locked.HasValue;

        // --- 1. Elegir la guía (una sola gana). Prioridad: bloqueada/escrita > tecla mantenida > tecla alternada > automática.
        GuideKind kind = GuideKind.None; Origin org = Origin.None; GuideKind supp = GuideKind.None;
        if (P.Guias)
        {
            if (gs.Locked.HasValue && gs.Forced != GuideKind.None && Possible(gs.Forced, gs, inp)) { kind = gs.Forced; org = Origin.Locked; }
            else if (inp.Shift && inp.HasP0) { kind = GuideKind.Angle; org = Origin.HeldKey; if (gs.Forced == GuideKind.Parallel || gs.Forced == GuideKind.Perp) supp = gs.Forced; }
            else if (gs.Forced != GuideKind.None && Possible(gs.Forced, gs, inp)) { kind = gs.Forced; org = Origin.ToggledKey; }
            else if (P.AutoPerp && inp.HasP0 && inp.StartRefValid)
            {
                var n = Perp(inp.StartRefB - inp.StartRefA);
                if (Geo.LineAngleDiff(C - inp.P0, n) <= P.CapturaGrados && (C - inp.P0).Length() > P.SepMin) { kind = GuideKind.Perp; org = Origin.Auto; }
            }
        }
        r.Guide = kind; r.Origin = org; r.Suppressed = supp; r.Locked = locked && org == Origin.Locked;
        Vector2 G = C;

        switch (kind)
        {
            case GuideKind.Parallel:
            {
                var u = (gs.RefB - gs.RefA).Normalized(); var n = Perp(u);
                float s = (C - gs.RefA).Dot(n);
                int side = locked ? gs.Side : (s >= 0 ? 1 : -1);
                float d = locked ? gs.Locked!.Value : Mathf.Max(P.PasoDist, Mathf.Round(Mathf.Abs(s) / P.PasoDist) * P.PasoDist);
                var o = gs.RefA + n * side * d;
                G = o + u * (C - o).Dot(u);
                r.GuideO = o; r.GuideD = u; r.Value = d; r.RefA = gs.RefA; r.RefB = gs.RefB; r.HasRef = true;
                break;
            }
            case GuideKind.Perp:
            {
                var (ra, rb) = inp.StartRefValid && !(gs.HasRef) ? (inp.StartRefA, inp.StartRefB) : (gs.RefA, gs.RefB);
                var n = Perp((rb - ra).Normalized());
                r.RefA = ra; r.RefB = rb; r.HasRef = true; r.Value = 90;
                if (inp.HasP0) { G = inp.P0 + n * (C - inp.P0).Dot(n); r.GuideO = inp.P0; r.GuideD = n; }
                else { G = Geo.Closest(ra, rb, C); r.GuideO = G; r.GuideD = n; }
                break;
            }
            case GuideKind.Angle:
            {
                float thr = 0;
                if (inp.StartRefValid) { r.HasRef = true; r.RefA = inp.StartRefA; r.RefB = inp.StartRefB; thr = Geo.AngleDeg(inp.StartRefB - inp.StartRefA); }
                r.RefAngleDeg = thr;
                float rel = Geo.Wrap180(Geo.AngleDeg(C - inp.P0) - thr);
                float snapped = locked ? gs.Locked!.Value : Mathf.Round(rel / P.PasoGrados) * P.PasoGrados;
                var dir = Geo.Dir(thr + snapped);
                G = inp.P0 + dir * (C - inp.P0).Dot(dir);
                r.GuideO = inp.P0; r.GuideD = dir; r.Value = Geo.Wrap180(snapped);
                break;
            }
        }
        r.Point = G;

        // --- 2. Imán (nodo > cruce de la guía con un tramo > pie en un tramo). Alt lo suspende; las guías no.
        if (inp.MagnetOn && !inp.SuspendMagnet)
        {
            float radM = P.ImanPx / P.Ppm;
            int bn = -1; float bd = float.MaxValue;
            for (int i = 0; i < w.Nodes.Count; i++)
            {
                if (inp.HasP0 && w.Nodes[i].DistanceTo(inp.P0) < 1e-3f) continue;
                float d = w.Nodes[i].DistanceTo(G);
                if ((d <= radM || d < P.SepMin) && d < bd) { bd = d; bn = i; }
            }
            if (bn >= 0) { r.Point = w.Nodes[bn]; r.Snap = SnapKind.Node; r.NodeIdx = bn; }
            else
            {
                int bs = -1; float bsd = float.MaxValue; Vector2 bp = G; bool cross = false;
                for (int i = 0; i < w.Segs.Count; i++)
                {
                    var (a, b) = w.Seg(i);
                    Vector2 p; bool c = false;
                    if (kind != GuideKind.None && !(kind == GuideKind.Perp && !inp.HasP0))
                    { if (!Geo.LineSeg(r.GuideO, r.GuideD, a, b, out p)) continue; c = true; }
                    else p = Geo.Closest(a, b, G);
                    float d = p.DistanceTo(G);
                    if (d <= radM && d < bsd) { bsd = d; bs = i; bp = p; cross = c; }
                }
                if (bs >= 0)
                {
                    var (a, b) = w.Seg(bs);
                    int nodeNear = bp.DistanceTo(a) < P.SepMin ? w.Segs[bs].a : bp.DistanceTo(b) < P.SepMin ? w.Segs[bs].b : -1;
                    if (nodeNear >= 0) { r.Point = w.Nodes[nodeNear]; r.Snap = SnapKind.Node; r.NodeIdx = nodeNear; }
                    else { r.Point = bp; r.Snap = cross ? SnapKind.GuideCross : SnapKind.Segment; r.SegIdx = bs; }
                }
            }
        }
        if (kind != GuideKind.None && kind != GuideKind.Perp || (kind == GuideKind.Perp && inp.HasP0))
            r.Bent = Mathf.Abs((r.Point - r.GuideO).Cross(r.GuideD)) > 1e-3f;

        Validate(P, w, inp, ref r);
        return r;
    }

    static bool Possible(GuideKind k, GuideState gs, Input2 inp) => k switch
    {
        GuideKind.Parallel => gs.HasRef,
        GuideKind.Perp => gs.HasRef || inp.StartRefValid,
        GuideKind.Angle => inp.HasP0,
        _ => false
    };

    public static Vector2 Perp(Vector2 v) => new Vector2(v.Y, -v.X).Normalized();

    static void Validate(Params P, World w, Input2 inp, ref Resolved r)
    {
        if (inp.HasP0 && r.Point.DistanceTo(inp.P0) < P.SepMin) { r.Valid = false; r.Why = "separacion_nodos (ultimo nodo)"; return; }
        if (r.Snap != SnapKind.Node)
            foreach (var n in w.Nodes)
                if (r.Point.DistanceTo(n) < P.SepMin) { r.Valid = false; r.Why = "separacion_nodos"; return; }
        if (inp.HasP0 && inp.HasPrev)
        {
            var v1 = inp.P0 - inp.PrevP; var v2 = r.Point - inp.P0;
            float theta = Mathf.DegToRad(Mathf.Abs(Geo.Wrap180(Geo.AngleDeg(v2) - Geo.AngleDeg(v1))));
            if (theta > 1e-3f)
            {
                float rmax = Mathf.Min(v1.Length(), v2.Length()) / (2 * Mathf.Tan(theta / 2));
                if (rmax < P.RadioMin) { r.Valid = false; r.Why = "radio_minimo_curva"; return; }
            }
        }
        if (r.Snap == SnapKind.None)
        {
            foreach (var (a, b) in w.Segs.Select(s => (w.Nodes[s.a], w.Nodes[s.b])))
                if (Geo.Closest(a, b, r.Point).DistanceTo(r.Point) < P.Ancho) { r.Valid = false; r.Why = "solape"; return; }
        }
        if (inp.HasP0 && r.Snap == SnapKind.None)
        {
            var mid = (inp.P0 + r.Point) * 0.5f;
            for (int i = 0; i < w.Segs.Count; i++)
            {
                var (a, b) = w.Seg(i);
                if (Geo.Closest(a, b, mid).DistanceTo(mid) < P.Ancho && !(inp.StartRefValid && a == inp.StartRefA && b == inp.StartRefB))
                { r.Valid = false; r.Why = "solape"; return; }
            }
        }
    }
}
