// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Geometría 2D mínima (doble precisión) de la simulación de uniones.
using System.Text.Json;

namespace Uniones;

public readonly struct V2
{
    public readonly double X, Y;
    public V2(double x, double y) { X = x; Y = y; }
    public static V2 operator +(V2 a, V2 b) => new(a.X + b.X, a.Y + b.Y);
    public static V2 operator -(V2 a, V2 b) => new(a.X - b.X, a.Y - b.Y);
    public static V2 operator *(V2 a, double k) => new(a.X * k, a.Y * k);
    public static V2 operator -(V2 a) => new(-a.X, -a.Y);
    public double Len => Math.Sqrt(X * X + Y * Y);
    public V2 Norm() { var l = Len; return l < 1e-12 ? new V2(0, 0) : new V2(X / l, Y / l); }
    /// <summary>Rotación de 90° antihoraria.</summary>
    public V2 Perp => new(-Y, X);
    public static double Dot(V2 a, V2 b) => a.X * b.X + a.Y * b.Y;
    public static double Cross(V2 a, V2 b) => a.X * b.Y - a.Y * b.X;
    public static V2 Polar(double ang, double r) => new(Math.Cos(ang) * r, Math.Sin(ang) * r);
    public override string ToString() => $"({X:0.###},{Y:0.###})";
}

public static class G
{
    public const double Tau = Math.PI * 2;

    public static double DistSeg(V2 p, V2 a, V2 b, out double t)
    {
        var ab = b - a; double l2 = V2.Dot(ab, ab);
        double u = l2 < 1e-18 ? 0 : Math.Clamp(V2.Dot(p - a, ab) / l2, 0, 1);
        t = u * Math.Sqrt(l2);
        return (p - (a + ab * u)).Len;
    }

    public static double Smooth(double e0, double e1, double x)
    {
        if (e1 <= e0) return x >= e1 ? 1 : 0;
        double t = Math.Clamp((x - e0) / (e1 - e0), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Unión suave polinómica (la habitual en shaders de campo de distancias).</summary>
    public static double Smin(double a, double b, double k)
    {
        if (k <= 1e-9) return Math.Min(a, b);
        double h = Math.Max(k - Math.Abs(a - b), 0) / k;
        return Math.Min(a, b) - h * h * k * 0.25;
    }

    public static double SignedArea(IReadOnlyList<V2> p)
    {
        double s = 0;
        for (int i = 0; i < p.Count; i++) s += V2.Cross(p[i], p[(i + 1) % p.Count]);
        return s * 0.5;
    }

    public static double NormAng(double a) { a %= Tau; if (a < 0) a += Tau; return a; }

    /// <summary>Resuelve a*s + b*u = c (a, b, c vectores) y devuelve s, u.</summary>
    public static bool Solve(V2 a, V2 b, V2 c, out double s, out double u)
    {
        double det = V2.Cross(a, b);
        s = u = 0;
        if (Math.Abs(det) < 1e-12) return false;
        s = V2.Cross(c, b) / det;
        u = V2.Cross(a, c) / det;
        return true;
    }
}

/// <summary>Polígono simple (cualquier orientación) con distancia con signo (negativa dentro) y recorte por caja.</summary>
public sealed class Pieza
{
    public readonly V2[] P;
    public readonly double MinX, MaxX, MinY, MaxY;

    /// <summary>Arista i (de P[i-1] a P[i]) compartida con otra pieza: no es borde de la huella.</summary>
    public readonly bool[] Interno;

    public Pieza(IEnumerable<V2> pts, Func<V2, V2, bool>? esInterno = null)
    {
        P = pts.ToArray();
        Interno = new bool[P.Length];
        if (esInterno != null)
            for (int i = 0, j = P.Length - 1; i < P.Length; j = i++) Interno[i] = esInterno(P[j], P[i]);
        MinX = P.Min(v => v.X); MaxX = P.Max(v => v.X); MinY = P.Min(v => v.Y); MaxY = P.Max(v => v.Y);
    }

    public bool EnCaja(V2 p, double m) => p.X >= MinX - m && p.X <= MaxX + m && p.Y >= MinY - m && p.Y <= MaxY + m;

    public bool Dentro(V2 p)
    {
        if (!EnCaja(p, 0)) return false;
        bool inside = false;
        for (int i = 0, j = P.Length - 1; i < P.Length; j = i++)
            if ((P[i].Y > p.Y) != (P[j].Y > p.Y) && p.X < (P[j].X - P[i].X) * (p.Y - P[i].Y) / (P[j].Y - P[i].Y) + P[i].X) inside = !inside;
        if (inside) return true;
        // un punto sobre una costura entre piezas cuenta como dentro de ambas
        for (int i = 0, j = P.Length - 1; i < P.Length; j = i++)
            if (G.DistSeg(p, P[j], P[i], out _) < 1e-7) return true;
        return false;
    }

    /// <summary>Distancia sin signo al borde propio de la pieza (sin las aristas internas); fuera de la caja ampliada devuelve <paramref name="corte"/>.</summary>
    public double DistBorde(V2 p, double corte)
    {
        if (!EnCaja(p, corte)) return corte;
        double d = corte;
        for (int i = 0, j = P.Length - 1; i < P.Length; j = i++)
        {
            if (Interno[i]) continue;
            double e = G.DistSeg(p, P[j], P[i], out _);
            if (e < d) d = e;
        }
        return d;
    }
}
