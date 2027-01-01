// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se lee la acequia de 0,5 y 1 m como un surco liso con su agua, sin ver la rejilla de 2 m?
// Fecha: 2026-12-29
using Godot;

namespace SpikeGodot;

/// <summary>
/// El campo: por muestra, distancia en planta más allá del pie del talud (r), cota del fondo (g) y nivel del agua a lo largo
/// del trazo (b). Donde se juntan trazos manda el que deja el suelo más bajo, como en DugRuling.
/// </summary>
public sealed class Campo
{
    public ImageTexture Texture = null!;
    public float Muestra;

    public void Generar(List<Trazo> trazos, float muestra, float llenado)
    {
        Muestra = muestra;
        int n = (int)(Datos.Mapa / muestra) + 1;
        var t = new float[n * n]; var fondo = new float[n * n]; var nivel = new float[n * n]; var alto = new float[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                t[i] = Datos.Margen; fondo[i] = Datos.Suelo(z * muestra) - Datos.Calado; nivel[i] = -100f; alto[i] = float.MaxValue;
            }
        foreach (var tr in trazos)
        {
            float alcance = tr.Ancho / 2 + Datos.Margen, hb = tr.MedioFondo, talud = tr.Talud;
            for (int k = 1; k < tr.P.Length; k++)
            {
                Vector2 a = tr.P[k - 1], b = tr.P[k];
                float len = a.DistanceTo(b);
                if (len < 1e-4f) continue;
                var dir = (b - a) / len;
                int x0 = Math.Max(0, (int)((Math.Min(a.X, b.X) - alcance) / muestra)), x1 = Math.Min(n - 1, (int)((Math.Max(a.X, b.X) + alcance) / muestra) + 1);
                int z0 = Math.Max(0, (int)((Math.Min(a.Y, b.Y) - alcance) / muestra)), z1 = Math.Min(n - 1, (int)((Math.Max(a.Y, b.Y) + alcance) / muestra) + 1);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2(x * muestra, z * muestra);
                        float largo = (p - a).Dot(dir), c = Math.Clamp(largo, 0, len);
                        var cerca = a + dir * c;
                        float d = p.DistanceTo(cerca) - hb;
                        // Extremos planos: el fondo sube en talud hasta el final del trazo.
                        float s = tr.S[k - 1] + largo;
                        if (tr.S[k - 1] < alcance) d = Math.Max(d, talud - s);
                        if (tr.Largo - tr.S[k] < alcance) d = Math.Max(d, talud - (tr.Largo - s));
                        if (d >= Datos.Margen) continue;
                        float f = Datos.Suelo(cerca.Y) - tr.Fondo, h = f + Math.Max(0, d) * Datos.Pendiente;
                        int i = z * n + x;
                        if (h > alto[i] || (h == alto[i] && d >= t[i])) continue;
                        alto[i] = h; t[i] = d; fondo[i] = f;
                        nivel[i] = llenado < 0 ? -100f : tr.NivelEn(tr.S[k - 1] + c, llenado);
                    }
            }
        }
        var datos = new float[n * n * 3];
        for (int i = 0; i < n * n; i++) { datos[i * 3] = t[i]; datos[i * 3 + 1] = fondo[i]; datos[i * 3 + 2] = nivel[i]; }
        var bytes = new byte[datos.Length * 4];
        Buffer.BlockCopy(datos, 0, bytes, 0, bytes.Length);
        Texture = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgbf, bytes));
    }

    /// <summary>El agua "por celdas": un nivel por celda de 2 m (r) y si está mojada (g).</summary>
    public static ImageTexture Celdas(List<Trazo> trazos, float llenado)
    {
        int n = (int)(Datos.Mapa / Datos.Celda);
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgf);
        if (llenado >= 0)
            foreach (var tr in trazos)
                for (int i = 0; i < tr.Cadena.Count; i++)
                {
                    var c = tr.Cadena[i].Celda;
                    if (c.X >= 0 && c.Y >= 0 && c.X < n && c.Y < n && img.GetPixel(c.X, c.Y).G == 0)
                        img.SetPixel(c.X, c.Y, new Color(tr.NivelCelda(i, llenado), 1, 0));
                }
        return ImageTexture.CreateFromImage(img);
    }
}
