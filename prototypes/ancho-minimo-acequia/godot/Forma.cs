// PROTOTIPO (historia obras-hidraulicas 042) - NO PARA PRODUCCION
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace AnchoMinimo;

/// <summary>Lo que una muestra sabe de la acequia más cercana.</summary>
public struct Toma
{
    public Forma? De;
    public double Borde;      // mm al borde dibujado, negativo dentro
    public double Eje;        // mm al eje, con signo
    public double Nx, Nz;     // normal del eje
    public double Pasado;     // mm más allá del extremo más cercano
    public bool Redondo;      // ese extremo sigue en otra acequia
    public double Largo;      // mm a lo largo del trazo
    public bool AlReves;      // el signo se ha tomado desde el final del trazo hacia el inicio
}

/// <summary>Una acequia como franja alrededor de su trazo: extremos planos, o redondos donde sigue otra.</summary>
public sealed class Forma
{
    public readonly PublishedDitch Acequia;
    public readonly double Radio;
    public readonly double Pie;
    public readonly int Hondo;
    public int Ranura;
    public double TopeInicio, TopeFinal;
    public bool InicioRedondo, FinalRedondo;
    public readonly double Total;
    public readonly (Mm2 De, Mm2 A, double Dx, double Dz, double Largo, double Antes)[] Cuerdas;
    public readonly int Oeste, Este, Norte, Sur;

    public Forma(PublishedDitch acequia, int hondo)
    {
        (Acequia, Hondo, Radio) = (acequia, hondo, acequia.WidthMm / 2.0);
        Pie = Math.Min(150, 0.3 * acequia.WidthMm);
        Cuerdas = new (Mm2, Mm2, double, double, double, double)[acequia.Trace.Count - 1];
        for (var i = 0; i < Cuerdas.Length; i++)
        {
            var (a, b) = (acequia.Trace[i], acequia.Trace[i + 1]);
            var (dx, dz) = ((double)b.X - a.X, (double)b.Z - a.Z);
            var largo = Math.Sqrt((dx * dx) + (dz * dz));
            Cuerdas[i] = (a, b, dx / largo, dz / largo, largo, Total);
            Total += largo;
        }

        (Oeste, Este) = (acequia.Trace.Min(p => p.X), acequia.Trace.Max(p => p.X));
        (Norte, Sur) = (acequia.Trace.Min(p => p.Z), acequia.Trace.Max(p => p.Z));
    }

    public static List<Forma> Todas(IReadOnlyList<(PublishedDitch Acequia, int Hondo)> acequias)
    {
        var formas = acequias.Select(a => new Forma(a.Acequia, a.Hondo)).ToList();
        var extremos = formas.SelectMany(f => new[] { f.Acequia.Trace[0], f.Acequia.Trace[^1] })
            .GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count());
        foreach (var f in formas)
        {
            (f.TopeInicio, f.InicioRedondo) = Tope(f, f.Acequia.Trace[0]);
            (f.TopeFinal, f.FinalRedondo) = Tope(f, f.Acequia.Trace[^1]);

            // Un número de 0 a 3 distinto del de toda acequia a menos de una muestra: por orden de id.
            var usadas = formas.TakeWhile(o => o != f).Where(o => SeAcercan(o, f)).Select(o => o.Ranura).ToHashSet();
            f.Ranura = Enumerable.Range(0, 4).FirstOrDefault(n => !usadas.Contains(n), 3);
        }

        return formas;

        // El ramal llega con el fondo plano hasta el eje de la otra, sin asomar por el lado contrario.
        (double, bool) Tope(Forma f, Mm2 punto)
        {
            if (extremos[punto] > 1)
            {
                return (0, true);
            }

            var otra = formas.Find(o => o != f && o.DistanciaAlEje(punto.X, punto.Z) < o.Radio);
            return (otra is null ? 0 : Math.Min(f.Pie, otra.Radio), false);
        }
    }

    private static bool SeAcercan(Forma a, Forma b)
    {
        var alcance = a.Radio + b.Radio + 800;
        if (a.Este + alcance < b.Oeste || b.Este + alcance < a.Oeste || a.Sur + alcance < b.Norte || b.Sur + alcance < a.Norte)
        {
            return false;
        }

        // Basta con mirar cada 0,2 m: el alcance lleva margen.
        for (var s = 0.0; s <= a.Total; s += 200)
        {
            var (x, z) = a.Punto(s);
            if (b.DistanciaAlEje(x, z) < alcance)
            {
                return true;
            }
        }

        return false;
    }

    public (double X, double Z) Punto(double largo)
    {
        foreach (var c in Cuerdas)
        {
            if (largo <= c.Antes + c.Largo)
            {
                return (c.De.X + (c.Dx * (largo - c.Antes)), c.De.Z + (c.Dz * (largo - c.Antes)));
            }
        }

        return (Cuerdas[^1].A.X, Cuerdas[^1].A.Z);
    }

    public double DistanciaAlEje(double x, double z)
    {
        var mejor = double.MaxValue;
        for (var c = 0; c < Cuerdas.Length; c++)
        {
            Cuadrado(c, x, z, out var d2);
            mejor = Math.Min(mejor, d2);
        }

        return Math.Sqrt(mejor);
    }

    public void Cuadrado(int cuerda, double x, double z, out double d2)
    {
        ref readonly var c = ref Cuerdas[cuerda];
        var (px, pz) = (x - c.De.X, z - c.De.Z);
        var t = Math.Clamp((px * c.Dx) + (pz * c.Dz), 0, c.Largo);
        var (ox, oz) = (px - (t * c.Dx), pz - (t * c.Dz));
        d2 = (ox * ox) + (oz * oz);
    }

    /// <summary>La distancia exacta al borde: la verdad contra la que se mide la captura.</summary>
    public double Borde(double x, double z)
    {
        var (mejor, en) = (double.MaxValue, 0);
        for (var c = 0; c < Cuerdas.Length; c++)
        {
            Cuadrado(c, x, z, out var d2);
            if (d2 < mejor)
            {
                (mejor, en) = (d2, c);
            }
        }

        return Mide(en, x, z).Borde;
    }

    public Toma Mide(int cuerda, double x, double z)
    {
        ref readonly var c = ref Cuerdas[cuerda];
        var (px, pz) = (x - c.De.X, z - c.De.Z);
        var libre = (px * c.Dx) + (pz * c.Dz);
        var lado = (-px * c.Dz) + (pz * c.Dx);
        var toma = new Toma { De = this, Nx = -c.Dz, Nz = c.Dx, Eje = lado, Largo = Math.Clamp(c.Antes + libre, 0, Total) };
        var antes = -(c.Antes + libre);
        var despues = c.Antes + libre - Total;
        var (porInicio, porFinal) = (antes - TopeInicio, despues - TopeFinal);

        // Junto a un vértice, fuera de las dos cuerdas, la dirección al vértice; en los extremos del trazo, la cuerda sigue.
        var esquina = (libre < 0 && c.Antes > 0) ? c.De : (libre > c.Largo && c.Antes + c.Largo < Total - 0.001) ? c.A : (Mm2?)null;
        if (esquina is { } v)
        {
            var (ox, oz) = (x - v.X, z - v.Z);
            var d = Math.Sqrt((ox * ox) + (oz * oz));
            if (d > 1)
            {
                var signo = lado < 0 ? -1 : 1;
                (toma.Eje, toma.Nx, toma.Nz) = (signo * d, signo * ox / d, signo * oz / d);
            }
        }

        if (porInicio > porFinal)
        {
            // Mirado al revés: así "más allá del extremo" siempre crece en el sentido de la marcha.
            (toma.Eje, toma.Nx, toma.Nz, toma.Pasado, toma.Redondo, toma.AlReves) = (-toma.Eje, -toma.Nx, -toma.Nz, porInicio, InicioRedondo, true);
        }
        else
        {
            (toma.Pasado, toma.Redondo) = (porFinal, FinalRedondo);
        }

        var ancho = Math.Abs(toma.Eje) - Radio;
        toma.Borde = toma.Redondo
            ? (toma.Pasado > 0 ? Math.Sqrt((toma.Eje * toma.Eje) + (toma.Pasado * toma.Pasado)) - Radio : ancho)
            : Math.Max(ancho, toma.Pasado);
        return toma;
    }

    /// <summary>La solera, en unidades del relieve, como DitchShape.BedUnits.</summary>
    public double Solera(double largo)
    {
        var caras = Acequia.Faces;
        var p = Math.Clamp((largo * caras.Count / Total) - 0.5, 0, caras.Count - 1);
        var i = (int)p;
        return double.Lerp(caras[i].BedElevationUnits, caras[Math.Min(i + 1, caras.Count - 1)].BedElevationUnits, p - i);
    }
}
