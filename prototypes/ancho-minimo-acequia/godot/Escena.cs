// PROTOTIPO (historia obras-hidraulicas 042) - NO PARA PRODUCCION
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace AnchoMinimo;

/// <summary>Las acequias de la ficha, en un hueco libre de la escena de DugTrial. Los encuadres de medida salen de aquí.</summary>
public static class Escena
{
    public static readonly (int Ancho, int Hondo)[] Secciones =
        [(200, 200), (200, 1_000), (300, 200), (300, 1_000), (500, 200), (500, 1_000), (1_000, 200), (1_000, 1_000)];

    /// <summary>Nombre, centro (m) y alto (m) de lo que mide la captura cenital.</summary>
    public static readonly (string Nombre, double X, double Z, double Alto)[] Zonas =
    [
        ("recta 0, 0,2 y 0,3 m", 296, 245, 11), ("recta 0, 0,5 y 1 m", 296, 256.5, 12),
        ("recta 20, 0,2 y 0,3 m", 315, 248, 14), ("recta 20, 0,5 y 1 m", 315, 260, 14),
        ("recta 45, 0,2 y 0,3 m", 337, 250, 17), ("recta 45, 0,5 y 1 m", 337, 262, 17),
        ("arcos 2 m, 0,2 y 0,3 m", 302, 279, 10), ("arcos 2 m, 0,5 y 1 m", 325, 279, 10),
        ("T 0,2 en 0,2", 294, 292, 5), ("T 0,2 en 1", 302, 292, 5), ("T 1 en 0,2", 310, 292, 5),
        ("T 0,5 en 0,5", 318, 292, 5), ("T a 45, 0,2 en 0,2", 326, 292, 5), ("T a 45, 0,2 en 1", 334, 292, 5),
        ("cruz 0,2 con 0,2", 294, 302, 5), ("cruz 0,2 con 1", 302, 302, 5), ("cruz 0,2 honda con 1 somera", 310, 302, 5),
        ("cruz 0,3 con 0,5", 318, 302, 5), ("cruz a 20, 0,2 con 0,2", 326, 302, 5), ("Y 0,2", 334, 302, 5),
        ("seguida 0,2 y 1", 342, 292, 5), ("dos juntas de 0,2 a 0,3 m", 342, 302, 5),
    ];

    public static List<(PublishedDitch, int)> Acequias(Func<int, int, int> altura)
    {
        var todas = new List<(PublishedDitch, int)>();
        void Pon(int ancho, int hondo, params Mm2[] trazo) =>
            todas.Add((Hace(5_000 + todas.Count, ancho, trazo, hondo * 10, altura), hondo * 10));
        static Mm2 P(double x, double z) => new((int)Math.Round(x * 1_000), (int)Math.Round(z * 1_000));

        // El eje cae a una distancia distinta de las muestras en cada fila; en la primera, justo en medio de dos.
        for (var i = 0; i < 8; i++)
        {
            var (ancho, hondo) = Secciones[i];
            var z = 240.125 + (i * 2.75) + (i * 0.037);
            Pon(ancho, hondo, P(290.06, z), P(302.06, z));
            Pon(ancho, hondo, P(308.06, z), P(308.06 + (12 * Math.Cos(Math.PI / 9)), z + (12 * Math.Sin(Math.PI / 9))));
            Pon(ancho, hondo, P(332.06, z), P(341.06, z + 9));
            Pon(ancho, hondo, Semicirculo(293.1 + (i * 5.5) + (i > 3 ? 2 : 0), 280.3, 2));
        }

        // T: el ramal acaba en el eje de la otra.
        void T(double x, double z, int principal, int hondoP, int ramal, int hondoR, double dx)
        {
            Pon(principal, hondoP, P(x - 2, z + 0.11), P(x + 2, z + 0.11));
            Pon(ramal, hondoR, P(x + 0.07, z + 0.11), P(x + 0.07 + dx, z + 2.11));
        }

        T(294, 291.3, 200, 200, 200, 200, 0);
        T(302, 291.3, 1_000, 1_000, 200, 200, 0);
        T(310, 291.3, 200, 200, 1_000, 1_000, 0);
        T(318, 291.3, 500, 200, 500, 200, 0);
        T(325, 291.3, 200, 200, 200, 200, 2);
        T(333, 291.3, 1_000, 200, 200, 200, 2);

        void Cruz(double x, double z, int a, int hondoA, int b, int hondoB, double inclina)
        {
            Pon(a, hondoA, P(x - 2, z + 0.11), P(x + 2, z + 0.11));
            Pon(b, hondoB, P(x + 0.07 - inclina, z - 2), P(x + 0.07 + inclina, z + 2));
        }

        Cruz(294, 302, 200, 200, 200, 200, 0);
        Cruz(302, 302, 1_000, 1_000, 200, 200, 0);
        Cruz(310, 302, 1_000, 200, 200, 1_000, 0);
        Cruz(318, 302, 300, 200, 500, 200, 1);
        Pon(200, 200, P(324, 302.11), P(328, 302.11));
        Pon(200, 200, P(324, 301.38), P(328, 302.84));
        Pon(200, 200, P(332.2, 300.2), P(334.1, 302.1));
        Pon(200, 200, P(335.9, 300.1), P(334.1, 302.1));
        Pon(200, 200, P(334.1, 302.1), P(334.1, 304.1));
        Pon(200, 200, P(340, 292.13), P(342.1, 292.13));
        Pon(1_000, 200, P(342.1, 292.13), P(344, 292.13));
        Pon(200, 200, P(340, 302), P(344, 302.4));
        Pon(200, 1_000, P(340, 302.3), P(344, 302.7));
        return todas;
    }

    /// <summary>Acequias cada 4 m, como DugTrialShapes.DenseDitches, con los anchos dados y en varios ángulos.</summary>
    public static List<(PublishedDitch, int)> Densas(Func<int, int, int> altura, int[] anchos, int hondo) =>
        [.. Enumerable.Range(0, 25).Select(i =>
        {
            var z = 20_000 + (i * 4_000);
            return (Hace(1_000 + i, anchos[i % anchos.Length], [new(400_000, z), new(500_000, z)], hondo * 10, altura), hondo * 10);
        })];

    private static Mm2[] Semicirculo(double x, double z, double radio)
    {
        // Dos cuartos, con las cuerdas que da el juego a un arco.
        Mm2 En(double g) => new(
            (int)Math.Round((x + (radio * Math.Cos(g))) * 1_000), (int)Math.Round((z + (radio * Math.Sin(g))) * 1_000));
        var puntos = new List<Mm2>();
        for (var q = 0; q < 2; q++)
        {
            var (a, b) = (En(Math.PI * (1 + (q / 2.0))), En(Math.PI * (1.5 + (q / 2.0))));
            var flecha = (int)Math.Round(radio * 1_000 * (1 - Math.Cos(Math.PI / 4)));
            var v = new Mm2[ArcSampling.ChordCount(a, b, flecha) + 1];
            ArcSampling.WriteVertices(a, b, flecha, v);
            puntos.AddRange(q == 0 ? v : v[1..]);
        }

        return [.. puntos];
    }

    private static PublishedDitch Hace(long id, int ancho, Mm2[] trazo, int hondo, Func<int, int, int> altura)
    {
        var total = trazo.Zip(trazo.Skip(1), (a, b) => Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Z - a.Z, 2))).Sum();
        var caras = new PublishedDitchFace[Math.Max(1, (int)Math.Round(total / 2_000))];
        var tramo = new PublishedDitch(id, 0, ancho, trazo, caras, []);
        var forma = new Forma(tramo, hondo);
        for (var i = 0; i < caras.Length; i++)
        {
            var (x, z) = forma.Punto((i + 0.5) * total / caras.Length);
            caras[i] = new PublishedDitchFace(
                (int)(total / caras.Length), DugTrialShapes.GroundAt(altura, (int)x, (int)z) - hondo);
        }

        return tramo;
    }
}
