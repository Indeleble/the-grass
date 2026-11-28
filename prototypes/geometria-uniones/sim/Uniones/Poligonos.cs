// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Enfoque A: contorno por rama, esquinas redondeadas, triangulación.
namespace Uniones;

public sealed class Rama
{
    public int Tramo;
    public V2 D, N;          // dirección saliendo del nodo y su normal izquierda
    public double H;         // semiancho
    public double Ang;
    public double TL, TR;    // distancia de tangencia a lo largo del borde izquierdo (esquina con la siguiente) y derecho (con la anterior)
    public double Sc;        // distancia de la sección de corte del núcleo
    public double Disp;      // longitud disponible en el tramo para el núcleo
}

/// <summary>Núcleo de una unión: contorno CCW con esquinas redondeadas hasta una sección de corte por rama.</summary>
public sealed class Union
{
    public int Nodo;
    public List<Rama> Ramas = new();
    public List<V2> Contorno = new();
    public double RNucleo;
    public bool Conflicto;
    public string Motivo = "";
    public double AreaRelleno;   // área añadida por las esquinas redondeadas (suma teórica)

    public Rama De(int tramo) => Ramas.First(r => r.Tramo == tramo);
}

public static class Poligonos
{
    /// <summary>Un tramo cuyo otro extremo es un nodo libre puede usar todo su largo; si no, la mitad.</summary>
    private static double Disponible(Red red, int tramo, int nodo)
    {
        var t = red.Tramos[tramo];
        int otro = t.A == nodo ? t.B : t.A;
        return red.Grado(otro) == 1 ? t.Largo : t.Largo * 0.5;
    }

    public static Union Construir(Red red, int nodo, Params p)
    {
        var u = new Union { Nodo = nodo };
        var c = red.Nodos[nodo];
        foreach (int e in red.Incidentes(nodo))
        {
            var t = red.Tramos[e];
            var d = t.A == nodo ? t.Dir : -t.Dir;
            u.Ramas.Add(new Rama { Tramo = e, D = d, N = d.Perp, H = t.Mitad, Ang = G.NormAng(Math.Atan2(d.Y, d.X)), Disp = Disponible(red, e, nodo) });
        }
        u.Ramas = u.Ramas.OrderBy(r => r.Ang).ToList();
        int n = u.Ramas.Count;
        if (n == 0) return u;

        var arcos = new List<List<V2>>(new List<V2>[n]);
        for (int i = 0; i < n; i++)
        {
            var ri = u.Ramas[i]; var rj = u.Ramas[(i + 1) % n];
            double gap = n == 1 ? G.Tau : G.NormAng(rj.Ang - ri.Ang);
            if (n > 1 && gap < 1e-6) gap = G.Tau;
            arcos[i] = new List<V2>();
            if (gap < Math.PI - 1e-6) Esquina(u, ri, rj, gap, c, p, arcos[i]);
            else Giro(ri, rj, gap, c, p, arcos[i]);
        }
        foreach (var r in u.Ramas) r.Sc = Math.Max(0, Math.Max(r.TL, r.TR));

        var pts = new List<V2>();
        void Add(V2 q) { if (pts.Count == 0 || (pts[^1] - q).Len > 1e-9) pts.Add(q); }
        for (int i = 0; i < n; i++)
        {
            var r = u.Ramas[i];
            Add(c - r.N * r.H + r.D * r.TR);
            Add(c - r.N * r.H + r.D * r.Sc);
            Add(c + r.N * r.H + r.D * r.Sc);
            Add(c + r.N * r.H + r.D * r.TL);
            foreach (var q in arcos[i]) Add(q);
        }
        while (pts.Count > 1 && (pts[0] - pts[^1]).Len < 1e-9) pts.RemoveAt(pts.Count - 1);
        u.Contorno = pts;
        u.RNucleo = pts.Max(q => (q - c).Len);
        foreach (var r in u.Ramas)
            if (r.Sc > r.Disp + 1e-9) { u.Conflicto = true; u.Motivo = $"núcleo de {r.Sc:0.##} m no cabe en {r.Disp:0.##} m del tramo {r.Tramo}"; }
        return u;
    }

    /// <summary>Esquina cóncava entre el borde izquierdo de <paramref name="a"/> y el derecho de <paramref name="b"/>, redondeada con radio.</summary>
    private static void Esquina(Union u, Rama a, Rama b, double gap, V2 c, Params p, List<V2> arco)
    {
        if (!G.Solve(a.D, -b.D, -b.N * b.H - a.N * a.H, out double s, out double w)) { u.Conflicto = true; u.Motivo = "ramas paralelas"; return; }
        double tanMedio = Math.Tan(gap * 0.5);
        double disp = Math.Min(a.Disp - s, b.Disp - w);
        // el radio se reduce en las esquinas agudas: la tangencia (r / tan(φ/2)) crece sin límite y alargaría el núcleo
        double r = Math.Min(p.RadioEsquinaM, Math.Min(p.TangenteMaxM, Math.Max(0, disp * 0.9)) * tanMedio);
        double t = r / tanMedio;
        a.TL = s + t; b.TR = w + t;
        // una esquina por detrás del nodo (rama estrecha saliendo del lado obtuso de una ancha) es válida: el borde sigue hasta el borde de la otra
        var esq = c + a.N * a.H + a.D * s;
        u.AreaRelleno += r * r * (1 / tanMedio - (Math.PI - gap) * 0.5);
        if (r < 1e-9) return;
        var bis = (a.D + b.D).Norm();
        var centro = esq + bis * (r / Math.Sin(gap * 0.5));
        var ta = esq + a.D * t; var tb = esq + b.D * t;
        double a0 = Math.Atan2(ta.Y - centro.Y, ta.X - centro.X), a1 = Math.Atan2(tb.Y - centro.Y, tb.X - centro.X);
        double dl = a1 - a0; while (dl > Math.PI) dl -= G.Tau; while (dl < -Math.PI) dl += G.Tau;
        for (int k = 1; k < p.SegmentosArco; k++) arco.Add(centro + V2.Polar(a0 + dl * k / p.SegmentosArco, r));
        // los extremos del arco son los puntos de tangencia, que ya añade la rama
        arco.Insert(0, ta); arco.Add(tb);
    }

    /// <summary>Lado convexo (hueco de 180° o más): giro alrededor del nodo con radio que va del semiancho de una rama al de la otra.</summary>
    private static void Giro(Rama a, Rama b, double gap, V2 c, Params p, List<V2> arco)
    {
        double span = gap - Math.PI;
        if (span < 1e-9) return;
        double a0 = a.Ang + Math.PI * 0.5;
        int seg = Math.Max(2, (int)Math.Ceiling(p.SegmentosArco * span / (Math.PI * 0.5)));
        for (int k = 1; k < seg; k++)
        {
            double f = (double)k / seg;
            arco.Add(c + V2.Polar(a0 + span * f, a.H + (b.H - a.H) * f));
        }
    }

    public static List<int[]> OrejasCortadas(IReadOnlyList<V2> poly)
    {
        var tris = new List<int[]>();
        var idx = Enumerable.Range(0, poly.Count).ToList();
        int guard = 0;
        while (idx.Count > 3 && guard++ < 100000)
        {
            bool cortada = false;
            for (int k = 0; k < idx.Count; k++)
            {
                int ia = idx[(k + idx.Count - 1) % idx.Count], ib = idx[k], ic = idx[(k + 1) % idx.Count];
                var a = poly[ia]; var b = poly[ib]; var cc = poly[ic];
                double cr = V2.Cross(b - a, cc - b);
                if (Math.Abs(cr) < 1e-9) { idx.RemoveAt(k); cortada = true; break; }
                if (cr < 0) continue;
                bool libre = true;
                foreach (int j in idx)
                {
                    if (j == ia || j == ib || j == ic) continue;
                    if (DentroEstricto(poly[j], a, b, cc)) { libre = false; break; }
                }
                if (!libre) continue;
                tris.Add(new[] { ia, ib, ic }); idx.RemoveAt(k); cortada = true; break;
            }
            if (!cortada) break;
        }
        if (idx.Count == 3 && Math.Abs(V2.Cross(poly[idx[1]] - poly[idx[0]], poly[idx[2]] - poly[idx[1]])) > 1e-9)
            tris.Add(new[] { idx[0], idx[1], idx[2] });
        return tris;
    }

    private static bool DentroEstricto(V2 p, V2 a, V2 b, V2 c)
    {
        const double e = 1e-9;
        return V2.Cross(b - a, p - a) > e && V2.Cross(c - b, p - b) > e && V2.Cross(a - c, p - c) > e;
    }
}

/// <summary>Altura de la rasante en cada punto: la de la simulación (plataforma plana en cada unión, rampa hacia el perfil del terreno por tramo).</summary>
public sealed class Rasante
{
    private readonly Red _red;
    public Red Red => _red;
    private readonly Terreno _ter;
    private readonly double[] _rnuc, _z;
    private readonly double _rampa;

    public Rasante(Red red, Terreno ter, double[] rNucleo, double rampa)
    {
        _red = red; _ter = ter; _rnuc = rNucleo; _rampa = rampa;
        _z = red.Nodos.Select(ter.H).ToArray();
    }

    public double ZNodo(int n) => _z[n];

    public double HTramo(int e, double t)
    {
        var tr = _red.Tramos[e];
        double ra = _rnuc[tr.A], rb = _rnuc[tr.B];
        double libre = tr.Largo - ra - rb;
        // sin tramo libre entre plataformas: se pasa de una altura a la otra a lo largo de todo el tramo
        if (libre <= 1e-9) return _z[tr.A] + (_z[tr.B] - _z[tr.A]) * G.Smooth(0, 1, Math.Clamp(t / tr.Largo, 0, 1));
        // cada rampa ocupa como mucho la mitad del tramo libre: las plataformas de los nodos quedan exactamente planas
        double rampa = Math.Min(_rampa, libre * 0.5);
        double tc = _ter.H(_red.Nodos[tr.A] + tr.Dir * t);
        double wa = 1 - G.Smooth(ra, ra + rampa, t);
        double wb = 1 - G.Smooth(rb, rb + rampa, tr.Largo - t);
        return tc * (1 - wa - wb) + _z[tr.A] * wa + _z[tr.B] * wb;
    }

    public double H(V2 p)
    {
        double best = double.MaxValue, bt = 0; int be = 0;
        for (int e = 0; e < _red.Tramos.Count; e++)
        {
            var tr = _red.Tramos[e];
            double d = G.DistSeg(p, _red.Nodos[tr.A], _red.Nodos[tr.B], out double t);
            if (d < best) { best = d; bt = t; be = e; }
        }
        return HTramo(be, bt);
    }
}

/// <summary>Resultado del enfoque A: uniones, piezas de la huella y malla.</summary>
public sealed class FormaA : IForma
{
    public string Nombre => "A";
    public readonly Union[] Uniones;
    public readonly List<Pieza> Piezas = new();
    public readonly MallaA Malla = new();
    public readonly Rasante Rasante;
    public bool Conflicto => Uniones.Any(u => u.Conflicto) || ConflictoTramos;
    public bool ConflictoTramos;
    public string Motivo = "";

    public const double Corte = 6;

    public FormaA(Caso caso, Terreno ter, Params p)
    {
        var red = caso.Red;
        Uniones = new Union[red.Nodos.Count];
        for (int i = 0; i < red.Nodos.Count; i++) Uniones[i] = Poligonos.Construir(red, i, p);
        Rasante = new Rasante(red, ter, Uniones.Select(u => u.RNucleo).ToArray(), p.RampaM);
        foreach (var u in Uniones.Where(u => u.Conflicto)) Motivo += $"[nodo {u.Nodo}: {u.Motivo}] ";
        for (int e = 0; e < red.Tramos.Count; e++)
        {
            var tr = red.Tramos[e];
            double libre = tr.Largo - Uniones[tr.A].RNucleo - Uniones[tr.B].RNucleo;
            if (libre < -1e-9) { ConflictoTramos = true; Motivo += $"[tramo {e}: plataformas de {Uniones[tr.A].RNucleo + Uniones[tr.B].RNucleo:0.##} m en {tr.Largo:0.##} m] "; }
        }
        foreach (var u in Uniones) MallarNucleo(u, p);
        for (int e = 0; e < red.Tramos.Count; e++) MallarTramo(red, e, p);
    }

    private void MallarNucleo(Union u, Params p)
    {
        if (u.Contorno.Count < 3 || Math.Abs(G.SignedArea(u.Contorno)) < 1e-6) return;
        double z = Rasante.ZNodo(u.Nodo) + p.OffsetMallaM;
        var tris = Poligonos.OrejasCortadas(u.Contorno);
        // los triángulos del núcleo son una sola pieza para la huella (el contorno)
        var u0 = u; var c0 = Rasante.Red.Nodos[u.Nodo];
        bool EsCorte(V2 a, V2 b)
        {
            foreach (var r in u0.Ramas)
            {
                var ra = c0 - r.N * r.H + r.D * r.Sc; var rb = c0 + r.N * r.H + r.D * r.Sc;
                if (((a - ra).Len < 1e-6 && (b - rb).Len < 1e-6) || ((a - rb).Len < 1e-6 && (b - ra).Len < 1e-6)) return true;
            }
            return false;
        }
        Piezas.Add(new Pieza(u.Contorno, EsCorte));
        foreach (var t in tris)
            Malla.Tri(u.Contorno[t[0]], z, u.Contorno[t[1]], z, u.Contorno[t[2]], z);
    }

    private void MallarTramo(Red red, int e, Params p)
    {
        var tr = red.Tramos[e];
        double sa = Uniones[tr.A].De(e).Sc, sb = Uniones[tr.B].De(e).Sc;
        double largo = tr.Largo - sa - sb;
        if (largo < -1e-9) { ConflictoTramos = true; Motivo += $"[tramo {e}: los núcleos suman {sa + sb:0.##} m en {tr.Largo:0.##} m] "; return; }
        if (largo < 1e-9) return;
        int n = Math.Max(1, (int)Math.Ceiling(largo / p.PasoAnilloM));
        var a = red.Nodos[tr.A]; var nn = tr.Dir.Perp;
        V2? l0 = null, r0 = null; double z0 = 0;
        for (int k = 0; k <= n; k++)
        {
            double s = sa + largo * k / n;
            var l = a + tr.Dir * s + nn * tr.Mitad; var r = a + tr.Dir * s - nn * tr.Mitad;
            double z = Rasante.HTramo(e, s) + p.OffsetMallaM;
            if (k > 0)
            {
                Malla.Tri(r0!.Value, z0, r, z, l, z);
                Malla.Tri(r0.Value, z0, l, z, l0!.Value, z0);
            }
            l0 = l; r0 = r; z0 = z;
        }
        var a1 = a + tr.Dir * sa; var b1 = a + tr.Dir * (tr.Largo - sb);
        var rect = new[] { a1 - nn * tr.Mitad, b1 - nn * tr.Mitad, b1 + nn * tr.Mitad, a1 + nn * tr.Mitad };
        // los lados cortos (en los núcleos) son costuras; los largos son borde
        Piezas.Add(new Pieza(rect, (p0, p1) => Math.Abs(V2.Dot(p1 - p0, tr.Dir)) < 1e-6));
    }

    /// <summary>Distancia con signo a la unión de piezas: signo por pertenencia a alguna pieza; módulo al borde exterior (sin costuras entre piezas).</summary>
    public double Sd(V2 p)
    {
        double d = Corte;
        bool dentro = false;
        foreach (var pz in Piezas)
        {
            double e = pz.DistBorde(p, Corte); if (e < d) d = e;
            if (!dentro && pz.Dentro(p)) dentro = true;
        }
        return dentro ? -d : d;
    }
}

/// <summary>Malla soldada por cuantización a 0,1 mm; ejes (x, y del plano) y z de altura.</summary>
public sealed class MallaA
{
    public readonly List<double> V = new();   // x, y, z por vértice
    public readonly List<int> I = new();
    private readonly Dictionary<(long, long, long), int> _map = new();

    private int Vert(V2 p, double z)
    {
        var k = ((long)Math.Round(p.X * 1e4), (long)Math.Round(p.Y * 1e4), (long)Math.Round(z * 1e4));
        if (!_map.TryGetValue(k, out int i)) { i = V.Count / 3; _map[k] = i; V.Add(p.X); V.Add(p.Y); V.Add(z); }
        return i;
    }

    public void Tri(V2 a, double za, V2 b, double zb, V2 c, double zc)
    {
        int ia = Vert(a, za), ib = Vert(b, zb), ic = Vert(c, zc);
        if (ia == ib || ib == ic || ia == ic) return;
        I.Add(ia); I.Add(ib); I.Add(ic);
    }

    public int Vertices => V.Count / 3;
    public int Triangulos => I.Count / 3;
}

public interface IForma
{
    string Nombre { get; }
    /// <summary>Distancia con signo al borde de la huella (negativa dentro), recortada a ±6 m.</summary>
    double Sd(V2 p);
}
