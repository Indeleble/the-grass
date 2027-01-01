// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se lee la acequia de 0,5 y 1 m como un surco liso con su agua, sin ver la rejilla de 2 m?
// Fecha: 2026-12-29
using Godot;

namespace SpikeGodot;

public static class Mallas
{
    /// <summary>Rejilla plana sobre el mapa a la cota del terreno.</summary>
    public static ArrayMesh Terreno(float paso)
    {
        int n = (int)(Datos.Mapa / paso) + 1;
        var v = new Vector3[n * n]; var nor = new Vector3[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                v[z * n + x] = new Vector3(x * paso, Datos.Suelo(z * paso), z * paso);
                nor[z * n + x] = z * paso <= 64 ? Vector3.Up : new Vector3(0, 1, 0.02f).Normalized();
            }
        var idx = new int[(n - 1) * (n - 1) * 6]; int k = 0;
        for (int z = 0; z < n - 1; z++)
            for (int x = 0; x < n - 1; x++)
            {
                int a = z * n + x, b = a + 1, c = a + n, d = c + 1;
                idx[k++] = a; idx[k++] = b; idx[k++] = c; idx[k++] = b; idx[k++] = d; idx[k++] = c;
            }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nor; arr[(int)Mesh.ArrayType.Index] = idx;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return m;
    }

    /// <summary>Muestras a lo largo del trazo cada 0,25 m, con la normal en planta (en inglete en los quiebros).</summary>
    private static List<(Vector2 P, Vector2 N, float S)> Estaciones(Trazo tr)
    {
        var s = new SortedSet<float> { 0, tr.Largo, tr.Talud, tr.Largo - tr.Talud };
        foreach (var v in tr.S) s.Add(v);
        for (float v = 0.25f; v < tr.Largo; v += 0.25f) s.Add(v);
        var r = new List<(Vector2, Vector2, float)>();
        foreach (var v in s)
        {
            var dir = (tr.En(Math.Min(v + 0.05f, tr.Largo)) - tr.En(Math.Max(v - 0.05f, 0))).Normalized();
            r.Add((tr.En(v), dir.Orthogonal(), v));
        }
        return r;
    }

    private static ArrayMesh Banda(List<Trazo> trazos, Func<Trazo, float[]> desplazamientos, Func<Trazo, Vector2, float, float, float> cota)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue);
        foreach (var tr in trazos)
        {
            var o = desplazamientos(tr);
            var est = Estaciones(tr);
            Vector3 Punto(int i, int j)
            {
                var p = est[i].P + est[i].N * o[j];
                return new Vector3(p.X, cota(tr, est[i].P, o[j], est[i].S), p.Y);
            }
            for (int i = 1; i < est.Count; i++)
                for (int j = 1; j < o.Length; j++)
                {
                    Vector3 a = Punto(i - 1, j - 1), b = Punto(i - 1, j), c = Punto(i, j - 1), d = Punto(i, j);
                    foreach (var v in new[] { a, c, b, b, c, d }) st.AddVertex(v);
                }
        }
        st.GenerateNormals();
        return st.Commit();
    }

    /// <summary>Opción B: la zanja como pieza propia (taludes y fondo) a lo largo del trazo.</summary>
    public static ArrayMesh Zanja(List<Trazo> trazos) => Banda(
        trazos,
        tr => new[] { -tr.Ancho / 2, -tr.MedioFondo, 0, tr.MedioFondo, tr.Ancho / 2 },
        (tr, eje, o, s) =>
        {
            float suelo = Datos.Suelo(eje.Y), extremo = Math.Min(s, tr.Largo - s);
            float t = Math.Max(Math.Abs(o) - tr.MedioFondo, tr.Talud - extremo);
            return Math.Min(suelo, suelo - tr.Fondo + Math.Max(0, t) * Datos.Pendiente);
        });

    /// <summary>Opción C: dos caballones de tierra a los lados, sobre el terreno.</summary>
    public static ArrayMesh Bordos(List<Trazo> trazos)
    {
        var m = new ArrayMesh();
        foreach (float lado in new[] { -1f, 1f })
        {
            var parte = Banda(
                trazos.Where(t => !t.Rio).ToList(),
                tr => new[] { lado * tr.Ancho / 2, lado * (tr.Ancho / 2 + 0.125f), lado * (tr.Ancho / 2 + 0.25f) },
                (tr, eje, o, s) => Datos.Suelo(eje.Y) + (Math.Abs(Math.Abs(o) - tr.Ancho / 2 - 0.125f) < 0.01f ? 0.12f : 0f));
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, parte.SurfaceGetArrays(0));
        }
        return m;
    }
}
