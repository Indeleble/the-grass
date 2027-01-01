// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se lee la acequia de 0,5 y 1 m como un surco liso con su agua, sin ver la rejilla de 2 m?
// Fecha: 2026-12-29
using System.Globalization;
using Godot;

namespace SpikeGodot;

/// <summary>Escena: opciones en vivo, capturas (-- capturas=carpeta) y coste (-- coste=archivo).</summary>
public partial class Main : Node3D
{
    private record Opcion(string Nombre, int Modo, bool Zanja, bool Bordos, bool Agua, bool PorTrazo);

    private static readonly Opcion[] Opciones =
    {
        new("A  pintada", 1, false, false, false, true),
        new("B  hueco + pieza + cinta por el trazo", 2, true, false, true, true),
        new("B1 hueco + pieza + lamina por celdas", 2, true, false, true, false),
        new("C  bordos sin hueco", 4, false, true, true, true),
        new("E  tallada por pixel, agua por el trazo", 3, false, false, true, true),
        new("E1 tallada por pixel, lamina por celdas", 3, false, false, true, false),
    };
    private static readonly float[] Muestras = { 0.5f, 0.25f, 0.125f };
    private static readonly (string Nombre, float Llenado)[] Aguas = { ("seca", -1f), ("media", 0.5f), ("llena", 0.93f) };
    // Nombre, punto que mira, giro de la cámara, punto y giro de la vista cercana, distancia cercana.
    private static readonly (string Nombre, Vector2 Lejos, Vector2 Cerca, float Giro, float Dist)[] Casos =
    {
        ("recta", new(36, 13), new(36, 11), Mathf.Pi + 0.35f, 9),
        ("diagonal45", new(81, 22), new(81, 20), Mathf.Pi, 9),
        ("diagonal20", new(35, 31), new(35, 31), Mathf.Pi, 9),
        ("union", new(36, 54), new(30, 52), 0.3f, 8),
        ("curvas", new(97, 52), new(108, 55), 0.2f, 16),
        ("rio", new(22, 92), new(8, 80), -0.5f, 11),
    };

    private readonly Campo _campo = new();
    private List<Trazo> _trazos = Datos.Casos();
    private ShaderMaterial _terreno = null!, _agua = null!, _zanja = null!, _bordos = null!;
    private MeshInstance3D _nAgua = null!, _nZanja = null!, _nBordos = null!;
    private OrbitCamera _camara = null!;
    private Label _rotulo = null!;
    private int _opcion = 4, _muestra = 1, _llenado = 1, _caso = 3;
    private bool _rejilla, _cerca;

    public override async void _Ready()
    {
        var args = OS.GetCmdlineUserArgs().Select(a => a.Split('=', 2)).Where(a => a.Length == 2).ToDictionary(a => a[0], a => a[1]);

        _terreno = Material("terreno");
        _terreno.SetShaderParameter("color_suelo", new Color("8a8656"));
        _terreno.SetShaderParameter("color_zanja", new Color("5c4a33"));
        _terreno.SetShaderParameter("agua_somera", new Color("6f9aa0"));
        _zanja = Material("pieza");
        _zanja.SetShaderParameter("color", new Color("5c4a33"));
        _bordos = Material("pieza");
        _bordos.SetShaderParameter("color", new Color("7a6a52"));
        _bordos.SetShaderParameter("bordos", true);
        _agua = Material("agua");
        _agua.SetShaderParameter("somera", new Color("6f9aa0"));
        _agua.SetShaderParameter("honda", new Color("12333d"));

        AddChild(new MeshInstance3D { Mesh = Mallas.Terreno(2f), MaterialOverride = _terreno });
        _nZanja = new MeshInstance3D { MaterialOverride = _zanja };
        _nBordos = new MeshInstance3D { MaterialOverride = _bordos };
        _nAgua = new MeshInstance3D { Mesh = Mallas.Terreno(0.25f), MaterialOverride = _agua, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_nZanja); AddChild(_nBordos); AddChild(_nAgua);
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48, 35, 0), ShadowEnabled = true, DirectionalShadowMaxDistance = 200 });
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.72f, 0.81f, 0.9f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.45f,
            },
        });
        _camara = new OrbitCamera();
        AddChild(_camara);
        var capa = new CanvasLayer();
        _rotulo = new Label { Position = new Vector2(12, 8) };
        _rotulo.AddThemeFontSizeOverride("font_size", 26);
        _rotulo.AddThemeConstantOverride("outline_size", 8);
        _rotulo.AddThemeColorOverride("font_outline_color", Colors.Black);
        capa.AddChild(_rotulo);
        AddChild(capa);

        Rehacer();
        Encuadrar();

        if (args.TryGetValue("capturas", out var carpeta)) { await Capturas(carpeta); GetTree().Quit(); }
        else if (args.TryGetValue("coste", out var archivo)) { await Coste(archivo); GetTree().Quit(); }
    }

    private static ShaderMaterial Material(string nombre) => new() { Shader = GD.Load<Shader>($"res://{nombre}.gdshader") };

    private void Rehacer()
    {
        _campo.Generar(_trazos, Muestras[_muestra], Aguas[_llenado].Llenado);
        foreach (var m in new[] { _terreno, _agua, _zanja, _bordos })
        {
            m.SetShaderParameter("campo", _campo.Texture);
            m.SetShaderParameter("muestra", _campo.Muestra);
            m.SetShaderParameter("talud", Datos.Pendiente);
        }
        _agua.SetShaderParameter("celdas", Campo.Celdas(_trazos, Aguas[_llenado].Llenado));
        _nZanja.Mesh = Mallas.Zanja(_trazos);
        _nBordos.Mesh = Mallas.Bordos(_trazos);
        Aplicar();
    }

    private void Aplicar()
    {
        var o = Opciones[_opcion];
        _terreno.SetShaderParameter("modo", o.Modo);
        _terreno.SetShaderParameter("rejilla", _rejilla);
        _agua.SetShaderParameter("por_trazo", o.PorTrazo);
        _agua.SetShaderParameter("sobre_el_suelo", o.Bordos);
        _nZanja.Visible = o.Zanja;
        _nBordos.Visible = o.Bordos;
        _nAgua.Visible = o.Agua;
        _rotulo.Text = $"{o.Nombre} | agua {Aguas[_llenado].Nombre} | muestra {Muestras[_muestra].ToString(CultureInfo.InvariantCulture)} m";
    }

    private void Mirar(Vector2 punto, float distancia, float picado, float giro)
    {
        _camara.Target = new Vector3(punto.X, Datos.Suelo(punto.Y), punto.Y);
        _camara.Distance = distancia;
        _camara.Pitch = Mathf.DegToRad(picado);
        _camara.Yaw = giro;
        _camara.Place();
    }

    private void Encuadrar()
    {
        var c = Casos[_caso];
        if (_cerca) Mirar(c.Cerca, c.Dist, 40, c.Giro);
        else Mirar(c.Lejos, 40, 55, c.Giro);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        bool rehacer = false;
        switch (k.Keycode)
        {
            case >= Key.Key1 and <= Key.Key6: _opcion = (int)(k.Keycode - Key.Key1); break;
            case Key.M: _muestra = (_muestra + 1) % Muestras.Length; rehacer = true; break;
            case Key.N: _llenado = (_llenado + 1) % Aguas.Length; rehacer = true; break;
            case Key.G: _rejilla = !_rejilla; break;
            case Key.Tab: _caso = (_caso + 1) % Casos.Length; Encuadrar(); break;
            case Key.C: _cerca = !_cerca; Encuadrar(); break;
            case Key.H: _rotulo.Visible = !_rotulo.Visible; break;
            default: return;
        }
        if (rehacer) Rehacer(); else Aplicar();
    }

    public override void _Process(double delta)
    {
        var mueve = new Vector2(
            (Input.IsKeyPressed(Key.D) ? 1 : 0) - (Input.IsKeyPressed(Key.A) ? 1 : 0),
            (Input.IsKeyPressed(Key.S) ? 1 : 0) - (Input.IsKeyPressed(Key.W) ? 1 : 0));
        if (mueve == Vector2.Zero) return;
        var m = mueve.Rotated(-_camara.Yaw) * _camara.Distance * 0.8f * (float)delta;
        _camara.Target += new Vector3(m.X, 0, m.Y);
        _camara.Place();
    }

    private async Task Fotogramas(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task<Image> Foto()
    {
        await Fotogramas(3);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        img.Convert(Image.Format.Rgb8);
        return img;
    }

    /// <summary>Una hoja: las fotos a media resolución, en dos columnas y en el orden dado.</summary>
    private static void Hoja(string ruta, List<Image> fotos)
    {
        const int w = 800, h = 450;
        var hoja = Image.CreateEmpty(w * 2, h * ((fotos.Count + 1) / 2), false, Image.Format.Rgb8);
        for (int i = 0; i < fotos.Count; i++)
        {
            fotos[i].Resize(w, h, Image.Interpolation.Lanczos);
            hoja.BlitRect(fotos[i], new Rect2I(0, 0, w, h), new Vector2I(i % 2 * w, i / 2 * h));
        }
        hoja.SaveJpg(ruta, 0.88f);
        GD.Print(ruta);
    }

    private async Task Capturas(string carpeta)
    {
        System.IO.Directory.CreateDirectory(carpeta);
        _rotulo.AddThemeFontSizeOverride("font_size", 34);
        await Fotogramas(10);
        // 1. Cada caso, cerca y a 40 m, con las seis opciones.
        for (_caso = 0; _caso < Casos.Length; _caso++)
            foreach (var cerca in new[] { true, false })
            {
                _cerca = cerca;
                Encuadrar();
                var fotos = new List<Image>();
                for (_opcion = 0; _opcion < Opciones.Length; _opcion++) { Aplicar(); fotos.Add(await Foto()); }
                Hoja($"{carpeta}/{_caso + 1}-{Casos[_caso].Nombre}-{(cerca ? "cerca" : "40m")}.jpg", fotos);
            }
        // 2. Cámara baja (20 grados), a 10 y 40 m, B y E.
        var baja = new List<Image>();
        foreach (var (punto, dist) in new[] { (new Vector2(81, 20), 10f), (new Vector2(81, 20), 40f), (new Vector2(36, 53), 10f), (new Vector2(36, 53), 40f) })
            foreach (var op in new[] { 1, 4 }) { _opcion = op; Aplicar(); Mirar(punto, dist, 20, 0.2f); baja.Add(await Foto()); }
        Hoja($"{carpeta}/7-camara-baja-B-E.jpg", baja);
        // 3. 150 m.
        var lejos = new List<Image>();
        foreach (var op in new[] { 0, 1, 3, 4 }) { _opcion = op; Aplicar(); Mirar(new Vector2(64, 60), 150, 55, 0); lejos.Add(await Foto()); }
        Hoja($"{carpeta}/8-150m.jpg", lejos);
        // 4. Tamaño de la muestra del campo en E.
        var muestras = new List<Image>();
        _opcion = 4;
        for (_muestra = 0; _muestra < Muestras.Length; _muestra++)
        {
            Rehacer();
            Mirar(new Vector2(81, 20), 6, 60, Mathf.Pi); muestras.Add(await Foto());
            Mirar(new Vector2(108, 62), 9, 60, 0); muestras.Add(await Foto());
        }
        Hoja($"{carpeta}/9-muestra-E.jpg", muestras);
        _muestra = 1;
        // 5. Seca y llena.
        var aguas = new List<Image>();
        foreach (var llenado in new[] { 0, 2 })
        {
            _llenado = llenado;
            Rehacer();
            foreach (var op in new[] { 1, 4 }) { _opcion = op; Aplicar(); Mirar(new Vector2(30, 52), 8, 40, 0.3f); aguas.Add(await Foto()); }
        }
        Hoja($"{carpeta}/10-seca-y-llena-B-E.jpg", aguas);
        _llenado = 1;
        Rehacer();
        await Mascara(carpeta);
    }

    /// <summary>V3: en planta (ortogonal), píxeles de agua a más de un píxel fuera del ancho de todo trazo.</summary>
    private async Task Mascara(string carpeta)
    {
        var texto = new System.Text.StringBuilder();
        _rotulo.Visible = false;
        _agua.SetShaderParameter("mascara", true);
        const float alto = 24;
        _camara.Projection = Camera3D.ProjectionType.Orthogonal;
        _camara.Size = alto;
        foreach (var op in new[] { 1, 2, 3, 4, 5 })
        {
            _opcion = op; Aplicar();
            long agua = 0, fuera = 0;
            foreach (var centro in new[] { new Vector2(36, 54), new Vector2(81, 20), new Vector2(108, 52), new Vector2(30, 88) })
            {
                _camara.Position = new Vector3(centro.X, 50, centro.Y);
                _camara.Rotation = new Vector3(-Mathf.Pi / 2, 0, 0);
                var img = await Foto();
                float px = alto / img.GetHeight();
                for (int y = 0; y < img.GetHeight(); y++)
                    for (int x = 0; x < img.GetWidth(); x++)
                    {
                        var c = img.GetPixel(x, y);
                        if (!(c.R > 0.7f && c.B > 0.7f && c.G < 0.35f)) continue;
                        agua++;
                        var w = centro + new Vector2(x + 0.5f - img.GetWidth() / 2f, y + 0.5f - img.GetHeight() / 2f) * px;
                        if (_trazos.All(t => Distancia(t, w) > t.Ancho / 2 + px)) fuera++;
                    }
            }
            texto.AppendLine($"{Opciones[op].Nombre}: pixeles de agua {agua}, fuera de la zanja {fuera}");
        }
        System.IO.File.WriteAllText($"{carpeta}/v3-agua-fuera.txt", texto.ToString());
        GD.Print(texto.ToString());
    }

    private static float Distancia(Trazo t, Vector2 p)
    {
        float d = float.MaxValue;
        for (int i = 1; i < t.P.Length; i++)
            d = Math.Min(d, p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, t.P[i - 1], t.P[i])));
        return d;
    }

    private async Task Coste(string archivo)
    {
        _trazos = Datos.Llenas();
        _rotulo.Visible = false;
        var vista = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(vista, true);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        var texto = new System.Text.StringBuilder($"# GPU {RenderingServer.GetVideoAdapterName()} | 1600x900 MSAA 2x | pantalla llena de acequias cada 4 m\n");
        Rehacer();
        foreach (var (distancia, picado) in new[] { (40f, 55f), (10f, 40f) })
        {
            Mirar(new Vector2(60, 60), distancia, picado, 0);
            // La primera fila es la referencia: el terreno liso, sin acequias dibujadas.
            for (int op = -1; op < Opciones.Length; op++)
            {
                if (op < 0) { _terreno.SetShaderParameter("modo", 0); _nZanja.Visible = _nBordos.Visible = _nAgua.Visible = false; }
                else { _opcion = op; Aplicar(); }
                await Fotogramas(120);
                var ms = new List<double>();
                for (int i = 0; i < 400; i++) { await Fotogramas(1); ms.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(vista)); }
                ms.Sort();
                texto.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{distancia} m | {(op < 0 ? "terreno liso" : Opciones[op].Nombre)} | GPU mediana {ms[200]:F2} ms | p95 {ms[380]:F2} ms"));
            }
        }
        foreach (var m in Muestras)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            _campo.Generar(_trazos, m, 0.5f);
            texto.AppendLine(string.Create(CultureInfo.InvariantCulture, $"campo con muestra {m} m: {reloj.ElapsedMilliseconds} ms en CPU para {_trazos.Sum(t => t.Largo):F0} m de acequia en 128x128 m"));
        }
        System.IO.File.WriteAllText(archivo, texto.ToString());
        GD.Print(texto.ToString());
    }
}
