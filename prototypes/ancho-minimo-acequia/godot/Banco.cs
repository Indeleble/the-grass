// PROTOTIPO (historia obras-hidraulicas 042) - NO PARA PRODUCCION
// Suelo, zanjas, luz y encuadres de src/Game/Terrain/Trial/DugTrial*.cs, con el campo de las acequias intercambiable.
// Argumentos: modo=0|1|2 (hoy, A, A con dirección) hace=capturas|borde|cpu|gpu salida=<carpeta> vistas=<filtro>
using System.Diagnostics;
using System.Globalization;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace AnchoMinimo;

public sealed partial class Banco : Node3D
{
    private const int Celdas = 256;
    private const int Trozo = 16;
    private const int Trozos = Celdas / Trozo;
    private const int Asienta = 30;
    private static readonly Vector2I Tamano = new(1920, 1080);
    private static readonly TerrainHeightLayout Layout = new(Celdas, Celdas, Trozo, 2f);

    private static readonly (string Nombre, Vector3 Ojo, Vector3 Mira)[] Encuadres =
    [
        ("rectas-0-10m-alta", new(296, 16.5f, 256), new(296, 7, 247)),
        ("rectas-0-10m-baja", new(286.5f, 8.7f, 249), new(300, 7, 249)),
        ("rectas-0-40m-alta", new(312, 38, 282), new(314, 7, 255)),
        ("rectas-0-40m-baja", new(262, 13, 262), new(300, 7, 252)),
        ("rectas-20-10m-alta", new(314, 16.5f, 260), new(314, 7, 251)),
        ("rectas-45-10m-alta", new(337, 16.5f, 262), new(337, 7, 253)),
        ("arcos-10m-alta", new(306, 15.5f, 289), new(306, 7, 279.5f)),
        ("arcos-10m-baja", new(292, 9.5f, 284), new(304, 7, 279)),
        ("uniones-t-10m-alta", new(302, 14, 300), new(302, 7, 292)),
        ("uniones-t45-10m-alta", new(330, 14, 300), new(330, 7, 292)),
        ("cruces-10m-alta", new(302, 14, 310), new(302, 7, 302)),
        ("cruces-10m-baja", new(296, 8.8f, 309), new(303, 7, 301)),
        ("cruz-1m-con-02-honda", new(310, 11, 305.5f), new(310, 6.6f, 302)),
        ("y-y-cruz-20-10m-alta", new(331, 14, 310), new(331, 7, 302)),
        ("uniones-40m-alta", new(318, 36, 324), new(318, 7, 296)),
        ("uniones-40m-baja", new(318, 13, 335), new(318, 7, 296)),
        ("puntas-4m", new(304.5f, 10, 245), new(302, 7, 242)),
        // Las de la 017e.
        ("017e-straights-10", new(294, 10, 54), new(294, 1, 42)),
        ("017e-straights-40", new(300, 34, 78), new(295, 1, 46)),
        ("017e-arcs-10", new(339, 12, 44), new(339, 1, 29)),
        ("017e-t-10", new(362, 9, 74), new(360, 1, 62)),
        ("017e-y-10", new(360, 8, 100), new(360, 1, 86)),
        ("017e-cross-10", new(390, 9, 80), new(386, 1, 70)),
        ("017e-mouth-10", new(58, 9, 122), new(56, 0, 106)),
        ("017e-grazing", new(270, 1.9f, 34), new(300, 1, 34)),
        ("017e-slope", new(300, 24, 108), new(324, 2, 143)),
        ("017e-broken", new(300, 12, 204), new(300, 3, 182)),
    ];

    private static readonly (string Nombre, Vector3 Ojo, Vector3 Mira, bool Zanjas)[] Vistas =
    [
        ("150 m, sin zanjas", new(110, 106, 206), new(110, 0, 100), false),
        ("150 m, zanjas", new(110, 106, 206), new(110, 0, 100), true),
        ("junto al cruce", new(223, 12, 128), new(223, 0, 111), true),
        ("a ras", new(20, 6, 62), new(90, 0, 62), true),
        ("densas a 40 m", new(450, 34, 100), new(450, 1, 70), true),
        ("densas a 10 m", new(450, 10, 84), new(450, 1, 70), true),
        ("densas a ras", new(402, 4, 68), new(450, 1, 70), true),
        ("laboratorio a 10 m", new(302, 14, 310), new(302, 7, 302), true),
    ];

    private readonly Terrain3DView _suelo = new();
    private readonly Camera3D _camara = new() { Current = true, Far = 4_000 };
    private readonly DirectionalLight3D _sol = new() { ShadowEnabled = true, Rotation = new Vector3(-0.5f, 0.8f, 0) };
    private int _modo;
    private string _salida = "";
    private List<(PublishedDitch Acequia, int Hondo)> _acequias = [];
    private TexturasEje? _texturas;

    public override void _Ready()
    {
        _modo = int.Parse(Argumento("modo") ?? "2", CultureInfo.InvariantCulture);
        _salida = Argumento("salida") ?? ".";
        Terrain3DView.DitchMode = _modo;
        var ventana = GetWindow();
        ventana.Borderless = true;
        ventana.Size = Tamano;
        ventana.Position = new Vector2I(-2_500, 0);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        AddChild(_suelo);
        AddChild(_camara);
        AddChild(_sol);
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.55f, 0.68f, 0.82f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.7f, 0.75f, 0.85f),
                AmbientLightEnergy = 0.35f,
            },
        });
        _ = Corre();
    }

    private static string? Argumento(string nombre) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(nombre + "=", StringComparison.Ordinal))?[(nombre.Length + 1)..];

    private static void Di(FormattableString linea) => GD.Print("042: " + linea.ToString(CultureInfo.InvariantCulture));

    private async Task Fotogramas(int n)
    {
        for (var i = 0; i < n; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Corre()
    {
        try
        {
            await Fotogramas(Asienta);
            Construye();
            switch (Argumento("hace"))
            {
                case "capturas": await Capturas(); break;
                case "borde": await Borde(); break;
                case "cpu": Cpu(); break;
                case "gpu": await Gpu(); break;
            }
        }
        catch (Exception e)
        {
            GD.PrintErr(e.ToString());
        }

        GetTree().Quit();
    }

    private void Construye()
    {
        var datos = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "..", "..", "data"));
        var terreno = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(datos));
        var relieve = new MirrorLayer<int>(new LayerId(1), Trozos * Trozos);
        var zanjas = TerrainDugSource.From(terreno.Dug);
        var hoy = TerrainDitchSource.From(terreno.Ditch);
        _suelo.Build(new TerrainBuildSource(Layout, relieve, 1_024) { Dug = zanjas, Ditches = _modo == 0 ? hoy : null });
        SubeSuelo();

        var campo = DugTrialShapes.Field(zanjas.Field, Layout);
        var bomba = new DugFieldUploadPump(Trozos * Trozos, terreno.Dug.TilesPerFrameMax);
        bomba.Mark(campo.Update());
        while (bomba.UploadFrame(campo, _suelo) > 0)
        {
        }

        // Las de la 017e (0,5 y 1 m, 0,3 m de hondo) están en los tres modos: son la vara de medir.
        int[] anchos = Argumento("densas") is { } d ? [.. d.Split(',').Select(int.Parse)] : [500, 1_000];
        var hondo = int.Parse(Argumento("hondo") ?? "300", CultureInfo.InvariantCulture);
        _acequias = [.. DugTrialShapes.Ditches(Altura).Select(a => (a, 3_000)), .. Escena.Densas(Altura, anchos, hondo), .. Escena.Acequias(Altura)];
        if (_modo == 0)
        {
            var deHoy = new DitchField(hoy.Field, 32_000, Trozos, Trozos);
            var suBomba = new DugFieldUploadPump(Trozos * Trozos, terreno.Ditch.TilesPerFrameMax);
            suBomba.Mark(deHoy.Update([.. _acequias.Select(a => a.Acequia)]));
            while (suBomba.UploadFrame(deHoy, _suelo.Ditches) > 0)
            {
            }

            return;
        }

        _texturas = new TexturasEje(Layout, hoy.TilesResidentMax);
        var formas = Forma.Todas(_acequias);
        var eje = new CampoEje();
        for (var t = 0; t < Trozos * Trozos; t++)
        {
            if (eje.Genera(_modo, t % Trozos * 32_000L, t / Trozos * 32_000L, formas))
            {
                _texturas.Escribe(t, eje);
            }
        }

        _texturas.Publica();
        _texturas.Enlaza(_suelo.SurfaceMaterial, hoy.RayStepsMax);
    }

    private void SubeSuelo()
    {
        var (alturas, colores) = (new int[Trozo * Trozo], new PaintColour[Trozo * Trozo]);
        for (var t = 0; t < Trozos * Trozos; t++)
        {
            for (var c = 0; c < alturas.Length; c++)
            {
                var (columna, fila) = ((t % Trozos * Trozo) + (c % Trozo), (t / Trozos * Trozo) + (c / Trozo));
                alturas[c] = Altura(columna, fila);
                colores[c] = fila < Celdas / 3 || fila > 110 ? new PaintColour(0x6f, 0x8a, 0x45) : new PaintColour(0x9c, 0x96, 0x8a);
            }

            _suelo.UploadChunk(t, alturas);
            _suelo.UploadColours(t, colores);
        }

        _suelo.CommitUploads();
        _suelo.RefreshColourMipmaps(Trozos * Trozos);
    }

    // La de DugTrial.HeightOf, con --dug-ditches.
    private static int Altura(int columna, int fila)
    {
        var onda = 1_500 * MathF.Sin(columna / 9f) * MathF.Sin(fila / 9f);
        var sube = Math.Clamp((fila - 65) / 8f, 0f, 1f);
        var alto = Math.Clamp((fila - 100) / 8f, 0f, 1f);
        var roto = columna is >= 135 and <= 165 && fila is >= 85 and <= 97 ? ((((columna * 7) + (fila * 13)) % 5) - 2) * 1_000 : 0;
        return (int)(10_000 + (20_000 * sube) + (40_000 * alto) + onda) + roto;
    }

    private async Task<Image> Foto()
    {
        await Fotogramas(Asienta);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        return GetViewport().GetTexture().GetImage();
    }

    private async Task Capturas()
    {
        var filtro = Argumento("vistas") ?? "";
        foreach (var (nombre, ojo, mira) in Encuadres.Where(e => e.Nombre.Contains(filtro, StringComparison.Ordinal)))
        {
            _camara.Position = ojo;
            _camara.LookAt(mira);
            using var foto = await Foto();
            foto.SavePng($"{_salida}/{nombre}-modo{_modo}.png");
        }

        Di($"capturas hechas, modo {_modo}, {GetViewport().GetVisibleRect().Size}");
    }

    // Cada píxel de una foto cenital sin perspectiva, contra la distancia exacta a las franjas.
    private async Task Borde()
    {
        var formas = Forma.Todas(_acequias);
        _suelo.SurfaceMaterial.Call("set_shader_param", "ditch_mask", true);
        _camara.Projection = Camera3D.ProjectionType.Orthogonal;
        _camara.RotationDegrees = new Vector3(-90, 0, 0);
        foreach (var (nombre, x, z, alto) in Escena.Zonas)
        {
            _camara.Size = (float)alto;
            _camara.Position = new Vector3((float)x, 40, (float)z);
            using var foto = await Foto();
            var (w, h) = (foto.GetWidth(), foto.GetHeight());
            var pixel = alto * 1_000 / h;
            var cerca = formas.Where(f => f.Este > (x * 1_000) - 16_000 && f.Oeste < (x * 1_000) + 16_000
                && f.Sur > (z * 1_000) - 10_000 && f.Norte < (z * 1_000) + 10_000).ToList();
            foto.Convert(Image.Format.Rgb8);
            var puntos = foto.GetData();
            double falta = 0, sobra = 0;
            int dentro = 0, mal3 = 0;
            (double, double) donde = default;
            var cerrojo = new object();
            Parallel.For(0, h, new ParallelOptions { MaxDegreeOfParallelism = 4 }, py =>
            {
                var mz = (z * 1_000) + ((py + 0.5 - (h / 2.0)) * pixel);
                var deFila = cerca.Where(f => mz > f.Norte - 1_500 && mz < f.Sur + 1_500).ToArray();
                double filaFalta = 0, filaSobra = 0;
                int filaDentro = 0, filaMal = 0;
                (double, double) filaDonde = default;
                for (var px = 0; px < w; px++)
                {
                    var mx = (x * 1_000) + ((px + 0.5 - (w / 2.0)) * pixel);
                    // Lejos de toda acequia basta saber que es mucho: lo que se pinte ahí cuenta como 1,5 m.
                    var verdad = 1_500.0;
                    foreach (var f in deFila)
                    {
                        if (mx > f.Oeste - 1_500 && mx < f.Este + 1_500)
                        {
                            verdad = Math.Min(verdad, f.Borde(mx, mz));
                        }
                    }

                    var visto = puntos[((py * w) + px) * 3] > 127;
                    filaDentro += verdad < 0 ? 1 : 0;
                    if (visto == verdad < 0)
                    {
                        continue;
                    }

                    filaMal += Math.Abs(verdad) > 30 ? 1 : 0;
                    if (Math.Abs(verdad) > Math.Max(filaFalta, filaSobra))
                    {
                        filaDonde = (mx / 1_000, mz / 1_000);
                    }

                    (filaFalta, filaSobra) = visto ? (filaFalta, Math.Max(filaSobra, verdad)) : (Math.Max(filaFalta, -verdad), filaSobra);
                }

                lock (cerrojo)
                {
                    donde = Math.Max(filaFalta, filaSobra) > Math.Max(falta, sobra) ? filaDonde : donde;
                    (falta, sobra, dentro, mal3) = (Math.Max(falta, filaFalta), Math.Max(sobra, filaSobra), dentro + filaDentro, mal3 + filaMal);
                }
            });

            foto.SavePng($"{_salida}/borde-{nombre.Replace(' ', '-').Replace(",", "")}-modo{_modo}.png");
            Di($"borde;{_modo};{nombre};pixel {pixel:F1} mm;falta {falta:F0} mm;sobra {sobra:F0} mm;a mas de 30 mm {mal3} de {dentro} px;peor en {donde.Item1:F2} {donde.Item2:F2}");
        }
    }

    // Rehacer la tesela más cargada: generarla, codificarla y subirla.
    private void Cpu()
    {
        var formas = Forma.Todas(_acequias);
        var eje = new CampoEje();
        (string, int)[] teselas = [("laboratorio, rectas", 9 + (7 * Trozos)), ("laboratorio, uniones", 9 + (9 * Trozos)), ("densas", 13 + (1 * Trozos)), ("uniones 017e", 11 + (2 * Trozos))];
        foreach (var (nombre, t) in teselas)
        {
            var (genera, sube) = (new List<double>(), new List<double>());
            for (var i = 0; i < 300; i++)
            {
                var reloj = Stopwatch.GetTimestamp();
                eje.Genera(_modo, t % Trozos * 32_000L, t / Trozos * 32_000L, formas);
                var medio = Stopwatch.GetTimestamp();
                _texturas!.Escribe(t, eje);
                _texturas.Publica();
                genera.Add(Stopwatch.GetElapsedTime(reloj, medio).TotalMilliseconds);
                sube.Add(Stopwatch.GetElapsedTime(medio).TotalMilliseconds);
            }

            // Las primeras son del compilador al vuelo.
            genera = [.. genera.Skip(100).Order()];
            sube = [.. sube.Skip(100).Order()];
            Di($"cpu;{_modo};{nombre};generar {genera[100]:F2} ms (p95 {genera[190]:F2});subir {sube[100]:F2} ms (p95 {sube[190]:F2})");
        }

        var todo = Stopwatch.GetTimestamp();
        Forma.Todas(_acequias);
        Di($"cpu;preparar las {_acequias.Count} acequias;{Stopwatch.GetElapsedTime(todo).TotalMilliseconds:F1} ms");
    }

    private async Task Gpu()
    {
        Engine.MaxFps = 0;
        var puerto = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(puerto, true);
        Di($"gpu {GetViewport().GetVisibleRect().Size} {RenderingServer.GetVideoAdapterName()}");
        var suelo = _suelo.SurfaceMaterial;
        var (ladoZanja, ladoAcequia) = (suelo.Call("get_shader_param", "dug_chunk_side_m"), suelo.Call("get_shader_param", "ditch_chunk_side_m"));
        var medidas = new Dictionary<(string, bool), List<double>>();
        for (var pasada = 0; pasada < 3; pasada++)
        {
            foreach (var (nombre, ojo, mira, zanjas) in Vistas.Where(v => v.Nombre.Contains(Argumento("vistas") ?? "", StringComparison.Ordinal)))
            {
                _camara.Position = ojo;
                _camara.LookAt(mira);
                _camara.CullMask = 0;
                var vacio = await Serie(puerto);
                _camara.CullMask = uint.MaxValue;
                suelo.Call("set_shader_param", "dug_chunk_side_m", zanjas ? ladoZanja : 0.0f);
                foreach (var con in new[] { true, false })
                {
                    suelo.Call("set_shader_param", "ditch_chunk_side_m", con ? ladoAcequia : 0.0f);
                    medidas.TryAdd((nombre, con), []);
                    medidas[(nombre, con)].Add(await Serie(puerto) - vacio);
                }
            }
        }

        foreach (var ((nombre, con), v) in medidas)
        {
            v.Sort();
            Di($"gpu;{_modo};{nombre};{(con ? "con acequias" : "sin acequias")};{v[1]:F2} ms ({v[0]:F2} a {v[2]:F2})");
        }
    }

    private async Task<double> Serie(Rid puerto)
    {
        await Fotogramas(90);
        var t = new double[300];
        for (var i = 0; i < t.Length; i++)
        {
            await Fotogramas(1);
            t[i] = RenderingServer.ViewportGetMeasuredRenderTimeGpu(puerto);
        }

        Array.Sort(t);
        return t[150];
    }
}
