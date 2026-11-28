// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Terreno de prueba, red de caminos y casos.
namespace Uniones;

/// <summary>Terreno analítico y determinista: ondulación suave por senos con fases de una semilla, más un plano inclinado opcional.</summary>
public sealed class Terreno
{
    private readonly double _amp, _tan;
    private readonly double[] _onda, _fx, _fy;

    public Terreno(Params p, double pendienteGrados)
    {
        _amp = p.TerrenoAmpM; _onda = p.TerrenoOndasM;
        _tan = Math.Tan(pendienteGrados * Math.PI / 180);
        uint s = (uint)p.TerrenoSemilla * 2654435761u + 1;
        double Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / (double)0x1000000 * G.Tau; }
        _fx = _onda.Select(_ => Next()).ToArray();
        _fy = _onda.Select(_ => Next()).ToArray();
    }

    public double H(double x, double y)
    {
        double h = 0;
        for (int i = 0; i < _onda.Length; i++)
            h += Math.Sin(G.Tau * x / _onda[i] + _fx[i]) * Math.Cos(G.Tau * y / (_onda[i] * 1.3) + _fy[i]);
        return _amp * h / _onda.Length * 2 + _tan * y;
    }

    public double H(V2 p) => H(p.X, p.Y);
}

public sealed class Tramo
{
    public int A, B;
    public double Ancho, Largo;
    public V2 Dir;
    public double Mitad => Ancho * 0.5;
}

public sealed class Red
{
    public readonly List<V2> Nodos = new();
    public readonly List<Tramo> Tramos = new();

    public int AddNodo(V2 p) { Nodos.Add(p); return Nodos.Count - 1; }

    public int AddTramo(int a, int b, double ancho)
    {
        var d = Nodos[b] - Nodos[a];
        Tramos.Add(new Tramo { A = a, B = b, Ancho = ancho, Largo = d.Len, Dir = d.Norm() });
        return Tramos.Count - 1;
    }

    public List<int> Incidentes(int nodo)
    {
        var r = new List<int>();
        for (int i = 0; i < Tramos.Count; i++) if (Tramos[i].A == nodo || Tramos[i].B == nodo) r.Add(i);
        return r;
    }

    public int Grado(int nodo) => Incidentes(nodo).Count;
}

public sealed class Caso
{
    public string Nombre = "";
    public string Descripcion = "";
    public Red Red = new();
    public double PendienteGrados;
    /// <summary>Nodo alrededor del que se encuadran las capturas.</summary>
    public int NodoFoco;
}

public static class Casos
{
    /// <summary>Estrella: un nodo central con una rama por ángulo (grados) y ancho dados.</summary>
    public static Red Estrella(double[] angulos, double[] anchos, double largo)
    {
        var r = new Red();
        int c = r.AddNodo(new V2(0, 0));
        for (int i = 0; i < angulos.Length; i++)
        {
            int e = r.AddNodo(V2.Polar(angulos[i] * Math.PI / 180, largo));
            r.AddTramo(c, e, anchos[i]);
        }
        return r;
    }

    public static Caso T(string nombre, double angRama, double ancho, double anchoRama, double largo) => new()
    {
        Nombre = nombre,
        Descripcion = $"T: camino de {ancho} m y rama de {anchoRama} m a {angRama}°",
        Red = Estrella(new[] { 0.0, angRama, 180.0 }, new[] { ancho, anchoRama, ancho }, largo),
    };

    /// <summary>Dos uniones sobre un camino principal (ancho w) a distancia d entre sí; ramas de ancho wr por lados opuestos.</summary>
    public static Caso Lateral(string nombre, double d, double w, double wr, double largo, double angAbajo = -70)
    {
        var r = new Red();
        int a = r.AddNodo(new V2(-largo - d / 2, 0)), j1 = r.AddNodo(new V2(-d / 2, 0)), j2 = r.AddNodo(new V2(d / 2, 0)), b = r.AddNodo(new V2(largo + d / 2, 0));
        r.AddTramo(a, j1, w); r.AddTramo(j1, j2, w); r.AddTramo(j2, b, w);
        int s1 = r.AddNodo(r.Nodos[j1] + V2.Polar(Math.PI / 2, largo));
        int s2 = r.AddNodo(r.Nodos[j2] + V2.Polar(angAbajo * Math.PI / 180, largo));
        r.AddTramo(j1, s1, wr); r.AddTramo(j2, s2, wr);
        return new Caso { Nombre = nombre, Descripcion = $"Camino de {w} m con dos ramas de {wr} m unidas por el lateral a {d} m entre uniones", Red = r, NodoFoco = j1 };
    }

    public static Caso Anillo(string nombre, int n, double radio, double w, double wRamal, double largo)
    {
        var r = new Red();
        var ids = new int[n];
        for (int i = 0; i < n; i++) ids[i] = r.AddNodo(V2.Polar(G.Tau * i / n, radio));
        for (int i = 0; i < n; i++) r.AddTramo(ids[i], ids[(i + 1) % n], w);
        int s = r.AddNodo(V2.Polar(0, radio + largo));
        r.AddTramo(ids[0], s, wRamal);
        return new Caso { Nombre = nombre, Descripcion = $"Anillo de {n} nodos y radio {radio} m ({w} m) con un ramal de {wRamal} m", Red = r, NodoFoco = ids[0] };
    }

    public static List<Caso> Minimos(Params p)
    {
        double L = p.LargoRamaM;
        var lista = new List<Caso>
        {
            T("t90", 90, 3, 3, L),
            T("t30", 30, 3, 3, L),
            new() { Nombre = "x_obl", Descripcion = "X oblicua: cruce de dos caminos de 3 m a 60°", Red = Estrella(new[] { 0.0, 60, 180, 240 }, new[] { 3.0, 3, 3, 3 }, L) },
            new() { Nombre = "y3", Descripcion = "Y de tres ramas de 3 m a 120°", Red = Estrella(new[] { 90.0, 210, 330 }, new[] { 3.0, 3, 3 }, L) },
            T("anchos", 90, 4, 2, L),
            new() { Nombre = "star5", Descripcion = "5 ramas de 2, 4 y 3 m en ángulos irregulares", Red = Estrella(new[] { 10.0, 80, 150, 225, 300 }, new[] { 2.0, 4, 3, 2, 4 }, L) },
            Lateral("lateral", 8, 4, 2, L),
            Anillo("anillo", 8, 12, 3, 2, L),
            new() { Nombre = "ladera10", Descripcion = "X a 90° de 3 m sobre ladera de 10°", Red = Estrella(new[] { 0.0, 90, 180, 270 }, new[] { 3.0, 3, 3, 3 }, L), PendienteGrados = 10 },
        };
        return lista;
    }
}
