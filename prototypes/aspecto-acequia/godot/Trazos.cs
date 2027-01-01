// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se lee la acequia de 0,5 y 1 m como un surco liso con su agua, sin ver la rejilla de 2 m?
// Fecha: 2026-12-29
using Godot;

namespace SpikeGodot;

/// <summary>Un trazo de acequia (o el río, que es un trazo ancho) con su agua inventada.</summary>
public sealed class Trazo
{
    public readonly float Ancho, Fondo;
    public readonly bool Rio;
    public readonly Vector2[] P;
    public readonly float[] S;
    // Celdas de 2 m de la cadena, en orden, y el punto del trazo (longitud de arco) que les corresponde.
    public readonly List<(Vector2I Celda, float S)> Cadena = new();

    public Trazo(float ancho, IEnumerable<Vector2> puntos, bool rio = false)
    {
        Ancho = ancho;
        Rio = rio;
        Fondo = rio ? 0.6f : Datos.Calado;
        P = puntos.ToArray();
        S = new float[P.Length];
        for (int i = 1; i < P.Length; i++) S[i] = S[i - 1] + P[i - 1].DistanceTo(P[i]);
        var suma = new Dictionary<Vector2I, (float Suma, int N)>();
        var orden = new List<Vector2I>();
        for (float s = 0; s <= Largo; s += 0.1f)
        {
            var p = En(s);
            var lado = Rio ? ancho / 2 - 0.1f : 0f;
            for (float o = -lado; o <= lado + 0.01f; o += 1f)
            {
                var c = new Vector2I((int)((p.X + o) / Datos.Celda), (int)(p.Y / Datos.Celda));
                if (!suma.ContainsKey(c)) orden.Add(c);
                suma.TryGetValue(c, out var v);
                suma[c] = (v.Suma + s, v.N + 1);
            }
        }
        foreach (var c in orden) Cadena.Add((c, suma[c].Suma / suma[c].N));
    }

    public float Largo => S[^1];
    /// <summary>Cuánto sube el talud en horizontal desde el fondo hasta el borde.</summary>
    public float Talud => Fondo / Datos.Pendiente;
    public float MedioFondo => Math.Max(0.02f, Ancho / 2 - Talud);

    public Vector2 En(float s)
    {
        int i = 1;
        while (i < P.Length - 1 && S[i] < s) i++;
        float t = S[i] > S[i - 1] ? Math.Clamp((s - S[i - 1]) / (S[i] - S[i - 1]), 0, 1) : 0;
        return P[i - 1].Lerp(P[i], t);
    }

    /// <summary>Nivel inventado de una celda: el del terreno menos lo que falta por llenar, con un escalón de 1,5 a 3 cm.</summary>
    public float NivelCelda(int i, float llenado)
    {
        float suelo = Datos.Suelo(En(Cadena[i].S).Y);
        float escalon = Rio ? 0 : (i % 3 - 1) * 0.015f;
        return suelo - Datos.Calado + llenado * Datos.Calado + escalon;
    }

    /// <summary>Nivel a lo largo del trazo, interpolado entre los puntos de las celdas.</summary>
    public float NivelEn(float s, float llenado)
    {
        if (s <= Cadena[0].S) return NivelCelda(0, llenado);
        for (int i = 1; i < Cadena.Count; i++)
            if (s <= Cadena[i].S)
            {
                float t = (s - Cadena[i - 1].S) / Math.Max(Cadena[i].S - Cadena[i - 1].S, 1e-4f);
                return Mathf.Lerp(NivelCelda(i - 1, llenado), NivelCelda(i, llenado), t);
            }
        return NivelCelda(Cadena.Count - 1, llenado);
    }
}

public static class Datos
{
    public const float Mapa = 128f, Celda = 2f, Calado = 0.3f, Pendiente = 2f, Margen = 1.5f;

    /// <summary>Llano hasta z = 64 y ladera del 2 % a partir de ahí.</summary>
    public static float Suelo(float z) => z < 64f ? 0f : -(z - 64f) * 0.02f;

    private static Vector2 V(float x, float z) => new(x, z);

    /// <summary>Recta, giro a la derecha con arco de radio r hasta girar 'grados', recta.</summary>
    private static List<Vector2> Codo(Vector2 inicio, float antes, float r, float despues, float grados = 90, float rumbo = 0)
    {
        var dir = Vector2.FromAngle(Mathf.DegToRad(rumbo));
        var p = new List<Vector2> { inicio };
        var a = inicio + dir * antes;
        p.Add(a);
        var centro = a + dir.Rotated(Mathf.Pi / 2) * r;
        int n = Math.Max(4, (int)(r * Mathf.DegToRad(grados) / 0.25f));
        for (int i = 1; i <= n; i++) p.Add(centro + (a - centro).Rotated(Mathf.DegToRad(grados) * i / n));
        p.Add(p[^1] + dir.Rotated(Mathf.DegToRad(grados)) * despues);
        return p;
    }

    public static List<Trazo> Casos()
    {
        var t = new List<Trazo>();
        void Recta(float a, float x0, float z0, float x1, float z1) => t.Add(new Trazo(a, new[] { V(x0, z0), V(x1, z1) }));
        // Río en el borde oeste.
        t.Add(new Trazo(6f, new[] { V(4, 1), V(4, 127) }, rio: true));
        // Rectas alineadas.
        Recta(0.5f, 16, 9, 56, 9); Recta(1f, 16, 13, 56, 13);
        // 45 grados.
        Recta(0.5f, 64, 6, 92.3f, 34.3f); Recta(1f, 69, 6, 97.3f, 34.3f);
        // 20 grados.
        Recta(0.5f, 16, 22, 53.6f, 35.7f); Recta(1f, 16, 27, 53.6f, 40.7f);
        // Uniones: T, Y y cruce.
        Recta(1f, 16, 52, 56, 52); Recta(0.5f, 30, 52, 30, 66); Recta(1f, 42, 52, 54, 64); Recta(0.5f, 22, 45, 22, 60);
        // Curvas: radios 20, 5 y 2 m.
        t.Add(new Trazo(0.5f, Codo(V(68, 43), 4, 20, 2)));
        t.Add(new Trazo(1f, Codo(V(76, 40), 4, 20, 2)));
        t.Add(new Trazo(0.5f, Codo(V(102, 43), 8, 5, 8)));
        t.Add(new Trazo(1f, Codo(V(112, 41), 8, 5, 8)));
        t.Add(new Trazo(0.5f, Codo(V(102, 60), 8, 2, 8)));
        t.Add(new Trazo(1f, Codo(V(112, 60), 8, 2, 8)));
        // Desde el río, girando ladera abajo.
        t.Add(new Trazo(1f, Codo(V(4, 80), 26, 8, 28)));
        t.Add(new Trazo(0.5f, Codo(V(4, 96), 12, 5, 19)));
        return t;
    }

    /// <summary>Pantalla llena de acequias, para medir el coste.</summary>
    public static List<Trazo> Llenas()
    {
        var t = new List<Trazo>();
        for (float z = 6; z < 124; z += 4) t.Add(new Trazo((int)(z / 4) % 2 == 0 ? 0.5f : 1f, new[] { V(10, z), V(122, z + 3) }));
        return t;
    }
}
