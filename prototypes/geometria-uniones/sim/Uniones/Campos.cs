// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Enfoques B (campo de distancias) y C (forma de A como campo), rejilla del terreno aplanado y texturas.
namespace Uniones;

/// <summary>Enfoque B: campo de distancias a la red. Cápsulas por tramo; los tramos casi rectos del mismo ancho se agrupan (mínimo) y los grupos se unen con smin.</summary>
public sealed class FormaB : IForma
{
    public string Nombre => "B";
    private readonly Red _red;
    private readonly List<int[]> _grupos = new();
    private readonly double _k;

    public FormaB(Caso caso, Params p)
    {
        _red = caso.Red; _k = p.SuavizadoM;
        var padre = Enumerable.Range(0, _red.Tramos.Count).ToArray();
        int Raiz(int x) { while (padre[x] != x) x = padre[x] = padre[padre[x]]; return x; }
        double cosMax = Math.Cos((180 - p.AnguloRectoGrados) * Math.PI / 180);
        for (int n = 0; n < _red.Nodos.Count; n++)
        {
            var inc = _red.Incidentes(n);
            for (int i = 0; i < inc.Count; i++)
                for (int j = i + 1; j < inc.Count; j++)
                {
                    var a = _red.Tramos[inc[i]]; var b = _red.Tramos[inc[j]];
                    var da = a.A == n ? a.Dir : -a.Dir; var db = b.A == n ? b.Dir : -b.Dir;
                    // casi rectos: el ángulo entre las ramas es ≥ ángulo_recto, es decir, -dot ≥ cos(180° - ángulo_recto)
                    if (Math.Abs(a.Ancho - b.Ancho) < 1e-9 && -V2.Dot(da, db) >= cosMax) padre[Raiz(inc[i])] = Raiz(inc[j]);
                }
        }
        foreach (var g in Enumerable.Range(0, _red.Tramos.Count).GroupBy(Raiz).OrderBy(g => g.Min())) _grupos.Add(g.OrderBy(x => x).ToArray());
    }

    public double F(V2 p)
    {
        double f = double.MaxValue; bool primero = true;
        foreach (var g in _grupos)
        {
            double d = double.MaxValue;
            foreach (int e in g)
            {
                var t = _red.Tramos[e];
                d = Math.Min(d, G.DistSeg(p, _red.Nodos[t.A], _red.Nodos[t.B], out _) - t.Mitad);
            }
            f = primero ? d : G.Smin(f, d, _k);
            primero = false;
        }
        return f;
    }

    public double Sd(V2 p) => Math.Clamp(F(p), -6, 6);
}

/// <summary>Enfoque C: el campo con signo sale del contorno de A (misma forma), pintado como B.</summary>
public sealed class FormaC : IForma
{
    public string Nombre => "C";
    private readonly FormaA _a;
    public FormaC(FormaA a) { _a = a; }
    public FormaA Origen => _a;
    public double Sd(V2 p) => _a.Sd(p);
}

/// <summary>Huella ideal: unión de cápsulas de ancho nominal. Sirve solo de referencia para medir huecos y exceso.</summary>
public sealed class Ideal
{
    private readonly Red _red;
    public Ideal(Red red) { _red = red; }

    public double F(V2 p)
    {
        double d = double.MaxValue;
        foreach (var t in _red.Tramos) d = Math.Min(d, G.DistSeg(p, _red.Nodos[t.A], _red.Nodos[t.B], out _) - t.Mitad);
        return d;
    }
}

public sealed class Rejilla
{
    public readonly int N;
    public readonly double Cell;
    public readonly V2 Origen;
    public readonly float[] Z;

    public Rejilla(int n, double cell, V2 origen) { N = n; Cell = cell; Origen = origen; Z = new float[n * n]; }

    public double Bil(double x, double y)
    {
        double fx = Math.Clamp((x - Origen.X) / Cell, 0, N - 1.000001), fy = Math.Clamp((y - Origen.Y) / Cell, 0, N - 1.000001);
        int ix = (int)fx, iy = (int)fy; double tx = fx - ix, ty = fy - iy;
        double a = Z[iy * N + ix], b = Z[iy * N + ix + 1], c = Z[(iy + 1) * N + ix], d = Z[(iy + 1) * N + ix + 1];
        return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty;
    }
}

public static class Terraformar
{
    public static Rejilla Aplanar(Terreno ter, Rasante ras, IForma f, Params p)
    {
        int n = (int)Math.Round(p.MarcoM / p.CeldaM) + 1;
        var rj = new Rejilla(n, p.CeldaM, new V2(-p.MarcoM / 2, -p.MarcoM / 2));
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                var q = new V2(rj.Origen.X + i * p.CeldaM, rj.Origen.Y + j * p.CeldaM);
                double h = ter.H(q);
                double sd = f.Sd(q);
                double w = 1 - G.Smooth(p.MargenAplanadoM, p.MargenAplanadoM + p.TaludM, sd);
                if (w > 0) h += (ras.H(q) - h) * w;
                rj.Z[j * n + i] = (float)h;
            }
        return rj;
    }

    /// <summary>Textura de distancias con signo (m, recortada) que lee el shader. Resolución <c>textura_m</c> sobre el marco.</summary>
    public static float[] Textura(IForma f, Params p, out int lado)
    {
        lado = (int)Math.Round(p.MarcoM / p.TexturaM);
        var t = new float[lado * lado];
        double o = -p.MarcoM / 2;
        for (int j = 0; j < lado; j++)
            for (int i = 0; i < lado; i++)
                t[j * lado + i] = (float)Math.Clamp(f.Sd(new V2(o + (i + 0.5) * p.TexturaM, o + (j + 0.5) * p.TexturaM)), -4, 6);
        return t;
    }

    /// <summary>Celdas de la simulación ocupadas (centro dentro de la huella), en una caja alrededor de la red.</summary>
    public static (int celdas, ulong hash) Celdas(IForma f, Params p)
    {
        int n = (int)Math.Round(p.MarcoM / p.CeldaM);
        double o = -p.MarcoM / 2;
        int cuenta = 0; ulong h = 14695981039346656037UL;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                bool dentro = f.Sd(new V2(o + (i + 0.5) * p.CeldaM, o + (j + 0.5) * p.CeldaM)) <= 0;
                if (dentro) cuenta++;
                h ^= dentro ? 1UL : 0UL; h *= 1099511628211UL;
            }
        return (cuenta, h);
    }

    public static ulong HashMalla(MallaA m)
    {
        ulong h = 14695981039346656037UL;
        foreach (double d in m.V) { h ^= (ulong)BitConverter.DoubleToInt64Bits(d); h *= 1099511628211UL; }
        foreach (int i in m.I) { h ^= (uint)i; h *= 1099511628211UL; }
        return h;
    }
}
