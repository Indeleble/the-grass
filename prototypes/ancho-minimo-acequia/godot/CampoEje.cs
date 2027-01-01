// PROTOTIPO (historia obras-hidraulicas 042) - NO PARA PRODUCCION
using Godot;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.View;

namespace AnchoMinimo;

/// <summary>El campo de una tesela con el eje: cuatro enteros de 16 bits por muestra, en los modos 1 (A) y 2 (A con dirección).</summary>
public sealed class CampoEje
{
    private const int Muestra = 250;
    private const int Margen = 1_000;
    // La diagonal de una casilla de muestras: lo más lejos que está un punto de una muestra que lo dibuja.
    private const double Alcance = 355;
    public const int Lado = 129;
    private readonly (double D2, int Cuerda)[][] _cerca = new (double, int)[4][];
    private readonly Forma?[][] _formas = new Forma?[4][];
    private readonly Toma[] _tomas = new Toma[Lado * Lado];
    public readonly ushort[] Datos = new ushort[Lado * Lado * 4];
    public double BaseMetros { get; private set; }

    public CampoEje()
    {
        for (var r = 0; r < 4; r++)
        {
            (_cerca[r], _formas[r]) = (new (double, int)[Lado * Lado], new Forma?[Lado * Lado]);
        }
    }

    public bool Genera(int modo, long oeste, long norte, IReadOnlyList<Forma> formas)
    {
        for (var r = 0; r < 4; r++)
        {
            Array.Clear(_formas[r]);
        }

        var alguna = false;
        foreach (var f in formas)
        {
            var alcance = f.Radio + Margen;
            if (f.Este + alcance < oeste || f.Oeste - alcance > oeste + 32_000 || f.Sur + alcance < norte || f.Norte - alcance > norte + 32_000)
            {
                continue;
            }

            for (var c = 0; c < f.Cuerdas.Length; c++)
            {
                alguna |= Ofrece(f, c, alcance, oeste, norte);
            }
        }

        if (!alguna)
        {
            return false;
        }

        Reparte(modo, oeste, norte);
        Codifica(modo);
        return true;
    }

    private bool Ofrece(Forma f, int c, double alcance, long oeste, long norte)
    {
        var (de, a, _, _, _, _) = f.Cuerdas[c];
        var x0 = Math.Max(0, (int)Math.Ceiling((Math.Min(de.X, a.X) - alcance - oeste) / Muestra));
        var x1 = Math.Min(Lado - 1, (int)Math.Floor((Math.Max(de.X, a.X) + alcance - oeste) / Muestra));
        var z0 = Math.Max(0, (int)Math.Ceiling((Math.Min(de.Z, a.Z) - alcance - norte) / Muestra));
        var z1 = Math.Min(Lado - 1, (int)Math.Floor((Math.Max(de.Z, a.Z) + alcance - norte) / Muestra));
        var (cerca, suyas) = (_cerca[f.Ranura], _formas[f.Ranura]);
        var alguna = false;
        for (var z = z0; z <= z1; z++)
        {
            for (var x = x0; x <= x1; x++)
            {
                f.Cuadrado(c, oeste + ((long)x * Muestra), norte + ((long)z * Muestra), out var d2);
                if (d2 > alcance * alcance)
                {
                    continue;
                }

                var i = (z * Lado) + x;
                if (suyas[i] is { } otra && Math.Sqrt(cerca[i].D2) - otra.Radio <= Math.Sqrt(d2) - f.Radio)
                {
                    continue;
                }

                (cerca[i], suyas[i], alguna) = ((d2, c), f, true);
            }
        }

        return alguna;
    }

    // De quién es cada muestra. En el modo 2, donde se juntan varias, a cada una le toca la de su turno (2 x 2): así las
    // cuatro esquinas de cualquier casilla hablan de hasta cuatro acequias distintas y ninguna se pierde.
    private void Reparte(int modo, long oeste, long norte)
    {
        for (var i = 0; i < _tomas.Length; i++)
        {
            var (x, z) = (i % Lado, i / Lado);
            var turno = (x & 1) + (2 * (z & 1));
            _tomas[i] = default;
            for (var r = 0; r < 4; r++)
            {
                if (_formas[r][i] is not { } f)
                {
                    continue;
                }

                var toma = f.Mide(_cerca[r][i].Cuerda, oeste + ((long)x * Muestra), norte + ((long)z * Muestra));
                if (modo == 2 && r == turno && toma.Borde < Alcance)
                {
                    _tomas[i] = toma;
                    break;
                }

                // Hasta que llega su turno, la más cercana; dentro de varias, la más honda.
                if (_tomas[i].De is not { } hay || Delante(toma, _tomas[i]))
                {
                    _tomas[i] = toma;
                }
            }
        }
    }

    private static bool Delante(in Toma a, in Toma b) =>
        a.Borde < 0 && b.Borde < 0 ? a.De!.Solera(a.Largo) < b.De!.Solera(b.Largo) : a.Borde < b.Borde;

    private void Codifica(int modo)
    {
        var baja = double.MaxValue;
        foreach (ref readonly var t in _tomas.AsSpan())
        {
            if (t.De is { } f)
            {
                baja = Math.Min(baja, f.Solera(t.Largo));
            }
        }

        BaseMetros = baja / 10_000;
        for (var i = 0; i < _tomas.Length; i++)
        {
            ref readonly var t = ref _tomas[i];
            var d = Datos.AsSpan(i * 4, 4);
            if (t.De is not { } f)
            {
                d.Clear();
                continue;
            }

            d[3] = (ushort)Math.Clamp(Math.Round((f.Solera(t.Largo) - baja) / 5), 0, ushort.MaxValue);
            if (modo == 1)
            {
                // Más allá del extremo no hay lado: la misma distancia a los dos.
                var eje = t.Pasado > 0 && !t.Redondo ? t.Borde + f.Radio : t.AlReves ? -t.Eje : t.Eje;
                d[0] = (ushort)Math.Clamp(Math.Round(eje * 10) + 32_768, 0, ushort.MaxValue);
                d[1] = (ushort)f.Radio;
                d[2] = (ushort)(f.Hondo / 10);
                continue;
            }

            // Una muestra que no dibuja nada solo dice a qué distancia queda el borde, para que el rayo no lo salte.
            if (t.Borde >= Alcance)
            {
                d.Clear();
                d[2] = (ushort)((1 + (int)((Margen - Math.Min(t.Borde, Margen)) / 10)) << 8);
                continue;
            }

            d[0] = (ushort)Math.Clamp(Math.Round(t.Eje * 10) + 32_768, 0, ushort.MaxValue);
            d[1] = (ushort)(((int)Math.Round(Giro(t.Nx, t.Nz) * 4_096) & 16_383) | (f.Ranura << 14));
            var pasado = t.Pasado < -600 ? 0 : 1 + Math.Min(254, (int)Math.Round((t.Pasado + 600) / 5));
            d[2] = (ushort)((int)(f.Radio / 5) | (t.Redondo ? 128 : 0) | (pasado << 8));
        }
    }

    private static double Giro(double x, double z)
    {
        var a = x / (Math.Abs(x) + Math.Abs(z));
        return z >= 0 ? 1 - a : 3 + a;
    }
}

/// <summary>Las teselas en la tarjeta: la misma memoria por muestra que hoy (8 bytes), y la base de las soleras en la tabla.</summary>
public sealed class TexturasEje : FieldTileTextures
{
    private readonly Image _tabla;
    private readonly ImageTexture _tablaTextura;
    private readonly int _lado;

    public TexturasEje(TerrainHeightLayout layout, int teselas)
        : base(layout, new FieldTileFormat("ditch", teselas, 32_000, 250, Image.Format.Rgba16I, 8))
    {
        _lado = layout.WidthCells / layout.ChunkSideCells;
        _tabla = Image.CreateEmpty(_lado, _lado, false, Image.Format.Rgf);
        _tablaTextura = ImageTexture.CreateFromImage(_tabla);
    }

    public void Escribe(int trozo, CampoEje campo)
    {
        var bytes = Reserve(trozo, CampoEje.Lado, out var capa);
        System.Runtime.InteropServices.MemoryMarshal.AsBytes(campo.Datos.AsSpan()).CopyTo(bytes);
        Upload(trozo, capa);
        _tabla.SetPixel(trozo % _lado, trozo / _lado, new Color(capa + 1, (float)campo.BaseMetros, 0));
    }

    public void Publica()
    {
        CommitTiles();
        _tablaTextura.Update(_tabla);
    }

    public void Enlaza(GodotObject material, int pasos)
    {
        material.Call("set_shader_param", "ditch_layers", Layers);
        material.Call("set_shader_param", "ditch_indirection", _tablaTextura);
        material.Call("set_shader_param", "ditch_chunk_side_m", 32.0f);
        material.Call("set_shader_param", "ditch_ray_steps_max", pasos);
    }
}
