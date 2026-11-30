// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿a qué velocidad se VE andar un colono en un mapa de 1 km² según la duración
// del día y la velocidad de juego, y qué ritmo hace falta para que parezca creíble?
// Fecha: 2026-11-30
using System;
using System.Collections.Generic;
using Godot;

public partial class Mapa1km : Node3D
{
    const float Lado = 1000f;                    // m
    const double VelocidadAndar = 1.5;           // m/s of world time (colonos/transporte F1)
    const double SegundosDia = 86400;
    static readonly double[] DuracionesDia = { 240, 600, 900, 1800, 3600, 86400 };
    static readonly double[] Velocidades = { 1, 0.5, 0.25, 0.1, 0.05, 0.02 };
    static readonly double[] EsperasMundo = { 1800, 3600, 900 }; // world seconds at each stop

    int _iDia, _iVel;
    bool _pausa, _seguir, _adaptativo, _fantasma = true;
    double _objetivoVeces = 4;                   // adaptive mode: visible speed = N x real

    double _tMundo = 6 * 3600;                   // world clock (s since 00:00)
    readonly List<Vector3> _ruta = new()
    {
        new(120, 0, 140),   // casa
        new(760, 0, 640),   // bosque
        new(180, 0, 170),   // pila
        new(520, 0, 880),   // otra zona
    };
    readonly string[] _nombres = { "casa", "bosque", "pila", "zona lejana" };

    Node3D _colono, _sombra;
    int _iDestColono = 1, _iDestSombra = 1;
    double _esperaColono, _esperaSombra;
    double _velocidadEfectiva = 1;

    Camera3D _cam;
    Vector3 _foco = new(450, 0, 450);
    float _yaw = 0.6f, _pitch = 0.9f, _dist = 900f;
    Label _hud;

    public override void _Ready()
    {
        CrearEntorno();
        CrearSuelo();
        CrearArboles();
        CrearEdificios();
        _colono = CrearPersona(new Color(1f, 0.55f, 0.1f));
        _sombra = CrearPersona(new Color(0.3f, 0.7f, 1f));
        _colono.Position = _ruta[0];
        _sombra.Position = _ruta[0];

        _cam = new Camera3D { Far = 6000f, Near = 0.1f, Fov = 50f };
        AddChild(_cam);

        _hud = new Label { Position = new Vector2(10, 8) };
        _hud.AddThemeFontSizeOverride("font_size", 18);
        _hud.AddThemeColorOverride("font_color", Colors.White);
        _hud.AddThemeColorOverride("font_outline_color", Colors.Black);
        _hud.AddThemeConstantOverride("outline_size", 6);
        var capa = new CanvasLayer();
        capa.AddChild(_hud);
        AddChild(capa);
    }

    void CrearEntorno()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.62f, 0.75f, 0.9f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.55f, 0.6f),
        };
        AddChild(new WorldEnvironment { Environment = env });
        var sol = new DirectionalLight3D { ShadowEnabled = true };
        sol.RotationDegrees = new Vector3(-50, 35, 0);
        AddChild(sol);
    }

    void CrearSuelo()
    {
        var shader = new Shader
        {
            Code = @"
shader_type spatial;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
float linea(vec2 p, float paso, float grosor) {
    vec2 q = p / paso;
    vec2 g = abs(fract(q - 0.5) - 0.5) / fwidth(q);
    return 1.0 - clamp(min(g.x, g.y) / grosor, 0.0, 1.0);
}
void fragment() {
    vec3 c = vec3(0.40, 0.50, 0.27);
    c = mix(c, vec3(0.33, 0.42, 0.22), linea(wp.xz, 10.0, 1.0) * 0.7);
    c = mix(c, vec3(0.92, 0.90, 0.80), linea(wp.xz, 100.0, 1.5) * 0.8);
    ALBEDO = c;
    ROUGHNESS = 1.0;
}"
        };
        var suelo = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(Lado, Lado) },
            MaterialOverride = new ShaderMaterial { Shader = shader },
            Position = new Vector3(Lado / 2, 0, Lado / 2),
        };
        AddChild(suelo);
    }

    void CrearArboles()
    {
        var rng = new Random(7);
        var copa = new CylinderMesh { TopRadius = 0f, BottomRadius = 2.5f, Height = 9f };
        copa.Material = new StandardMaterial3D { AlbedoColor = new Color(0.15f, 0.35f, 0.15f) };
        var transformadas = new List<Transform3D>();
        for (int i = 0; i < 2500; i++)
        {
            float x = (float)(550 + rng.NextDouble() * 430);
            float z = (float)(380 + rng.NextDouble() * 520);
            transformadas.Add(new Transform3D(Basis.Identity, new Vector3(x, 4.5f, z)));
        }
        for (int i = 0; i < 300; i++)
        {
            float x = (float)(rng.NextDouble() * Lado);
            float z = (float)(rng.NextDouble() * Lado);
            transformadas.Add(new Transform3D(Basis.Identity, new Vector3(x, 4.5f, z)));
        }
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = copa,
            InstanceCount = transformadas.Count,
        };
        for (int i = 0; i < transformadas.Count; i++) mm.SetInstanceTransform(i, transformadas[i]);
        AddChild(new MultiMeshInstance3D { Multimesh = mm });
    }

    void CrearEdificios()
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.65f, 0.45f, 0.3f) };
        var pila = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.6f, 0.35f) };
        Caja(new Vector3(120, 0, 125), new Vector3(8, 4, 6), mat);
        Caja(new Vector3(135, 0, 128), new Vector3(8, 4, 6), mat);
        Caja(new Vector3(110, 0, 150), new Vector3(10, 4, 6), mat);
        Caja(new Vector3(185, 0, 175), new Vector3(4, 1.5f, 3), pila);
        Caja(new Vector3(520, 0, 895), new Vector3(12, 5, 8), mat);
        // Sendero recto entre paradas, como referencia visual
        var senda = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.45f, 0.3f) };
        for (int i = 0; i < _ruta.Count; i++)
        {
            var a = _ruta[i];
            var b = _ruta[(i + 1) % _ruta.Count];
            var medio = (a + b) / 2;
            float largo = a.DistanceTo(b);
            var tramo = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(2.5f, 0.05f, largo) },
                MaterialOverride = senda,
                Position = medio + new Vector3(0, 0.03f, 0),
            };
            AddChild(tramo);
            tramo.LookAt(b + new Vector3(0, 0.03f, 0), Vector3.Up);
        }
    }

    void Caja(Vector3 baseCentro, Vector3 tam, Material m)
    {
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = tam },
            MaterialOverride = m,
            Position = baseCentro + new Vector3(0, tam.Y / 2, 0),
        });
    }

    Node3D CrearPersona(Color color)
    {
        var n = new Node3D();
        var cuerpo = new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.75f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color, EmissionEnabled = true, Emission = color * 0.4f },
            Position = new Vector3(0, 0.875f, 0),
        };
        n.AddChild(cuerpo);
        // Marcador alto para verlo de lejos
        var marca = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 3f, Height = 6f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(color, 0.55f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha },
            Position = new Vector3(0, 12f, 0),
        };
        n.AddChild(marca);
        AddChild(n);
        return n;
    }

    public override void _Process(double delta)
    {
        double factorDia = SegundosDia / DuracionesDia[_iDia];   // world seconds per real second at 1x
        bool andando = _esperaColono <= 0;
        if (_adaptativo)
            _velocidadEfectiva = andando ? _objetivoVeces / factorDia : 1.0;
        else
            _velocidadEfectiva = Velocidades[_iVel];

        if (!_pausa)
        {
            double dtMundo = delta * factorDia * _velocidadEfectiva;
            _tMundo += dtMundo;
            Avanzar(_colono, ref _iDestColono, ref _esperaColono, dtMundo, true);
            // The reference walks in real time and never stops: it shows what 1.5 m/s looks like.
            if (_fantasma) Avanzar(_sombra, ref _iDestSombra, ref _esperaSombra, delta, false);
        }
        _sombra.Visible = _fantasma;

        if (_seguir) _foco = _foco.Lerp(_colono.Position, (float)Math.Min(1, delta * 8));
        MoverCamara(delta);
        PintarHud(factorDia, andando);
    }

    void Avanzar(Node3D quien, ref int iDest, ref double espera, double dtMundo, bool paraEnDestino)
    {
        while (dtMundo > 0)
        {
            if (espera > 0)
            {
                double usado = Math.Min(espera, dtMundo);
                espera -= usado;
                dtMundo -= usado;
                continue;
            }
            var destino = _ruta[iDest];
            var hacia = destino - quien.Position;
            double dist = hacia.Length();
            double paso = VelocidadAndar * dtMundo;
            if (paso >= dist)
            {
                quien.Position = destino;
                dtMundo -= dist / VelocidadAndar;
                espera = paraEnDestino ? EsperasMundo[iDest % EsperasMundo.Length] : 0;
                iDest = (iDest + 1) % _ruta.Count;
            }
            else
            {
                quien.Position += hacia / (float)dist * (float)paso;
                quien.LookAt(destino, Vector3.Up);
                dtMundo = 0;
            }
        }
    }

    void MoverCamara(double delta)
    {
        float pan = _dist * 0.8f * (float)delta;
        var adelante = new Vector3(Mathf.Sin(_yaw), 0, Mathf.Cos(_yaw));
        var derecha = new Vector3(adelante.Z, 0, -adelante.X);
        if (Input.IsKeyPressed(Key.Up)) { _foco -= adelante * pan; _seguir = false; }
        if (Input.IsKeyPressed(Key.Down)) { _foco += adelante * pan; _seguir = false; }
        if (Input.IsKeyPressed(Key.Left)) { _foco -= derecha * pan; _seguir = false; }
        if (Input.IsKeyPressed(Key.Right)) { _foco += derecha * pan; _seguir = false; }
        var offset = new Vector3(
            Mathf.Sin(_yaw) * Mathf.Cos(_pitch),
            Mathf.Sin(_pitch),
            Mathf.Cos(_yaw) * Mathf.Cos(_pitch)) * _dist;
        _cam.Position = _foco + offset;
        _cam.LookAt(_foco, Vector3.Up);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.Pressed)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) _dist = Mathf.Max(3f, _dist * 0.85f);
            if (mb.ButtonIndex == MouseButton.WheelDown) _dist = Mathf.Min(2000f, _dist / 0.85f);
        }
        if (e is InputEventMouseMotion mm && (mm.ButtonMask & MouseButtonMask.Right) != 0)
        {
            _yaw -= mm.Relative.X * 0.005f;
            _pitch = Mathf.Clamp(_pitch + mm.Relative.Y * 0.005f, 0.1f, 1.5f);
        }
        if (e is InputEventKey k && k.Pressed && !k.Echo) Tecla(k.Keycode);
    }

    void Tecla(Key tecla)
    {
        long vel = (long)tecla - (long)Key.Key1;
        if (vel >= 0 && vel < Velocidades.Length) { _iVel = (int)vel; _adaptativo = false; return; }
        {
            switch (tecla)
            {
                case Key.T: _iDia = (_iDia + 1) % DuracionesDia.Length; break;
                case Key.F: _seguir = !_seguir; if (_seguir) _dist = Mathf.Min(_dist, 60f); break;
                case Key.M: _adaptativo = !_adaptativo; break;
                case Key.G: _fantasma = !_fantasma; break;
                case Key.Equal: case Key.KpAdd: _objetivoVeces = Math.Min(20, _objetivoVeces + 1); break;
                case Key.Minus: case Key.KpSubtract: _objetivoVeces = Math.Max(1, _objetivoVeces - 1); break;
                case Key.Space: _pausa = !_pausa; break;
            }
        }
    }

    void PintarHud(double factorDia, bool andando)
    {
        double vista = VelocidadAndar * factorDia * _velocidadEfectiva;
        int h = (int)(_tMundo % SegundosDia / 3600), m = (int)(_tMundo % 3600 / 60);
        int dia = (int)(_tMundo / SegundosDia) + 1;
        string destino = _nombres[_iDestColono];
        double cruzar = Lado / Math.Max(vista, 1e-9);
        double diaReal = DuracionesDia[_iDia] / _velocidadEfectiva;
        _hud.Text =
            $"Mapa de 1 km × 1 km (líneas claras cada 100 m, finas cada 10 m)\n" +
            $"Día de {DuracionesDia[_iDia]:0} s reales a 1x   ·   velocidad de juego {(_adaptativo ? "ADAPTATIVA" : "")} {_velocidadEfectiva:0.###}x\n" +
            $"Día {dia}, {h:00}:{m:00}   ·   colono {(andando ? "andando hacia " + destino : "parado en " + _nombres[(_iDestColono + _ruta.Count - 1) % _ruta.Count])}\n" +
            $"Se VE andar a {vista:0.#} m/s = {vista / VelocidadAndar:0.#} veces lo real   ·   cruzar 1 km: {cruzar:0.#} s reales\n" +
            $"A este ritmo un día de juego dura {FormatoDuracion(diaReal)} reales" +
            (_adaptativo ? $"   ·   objetivo andando: {_objetivoVeces:0}x lo real (+/-)" : "") + "\n" +
            $"Naranja: colono simulado   ·   Azul: persona real a 1,5 m/s (referencia{(_fantasma ? "" : ", oculta")})\n" +
            "[T] duración del día  [1-6] velocidad 1 / 0,5 / 0,25 / 0,1 / 0,05 / 0,02x  [M] modo adaptativo  [+/-] objetivo\n" +
            "[F] seguir al colono  [rueda] zum  [botón dcho.] girar  [flechas] mover  [G] referencia  [Espacio] pausa";
    }

    static string FormatoDuracion(double s)
    {
        if (s < 120) return $"{s:0} s";
        if (s < 7200) return $"{s / 60:0.#} min";
        return $"{s / 3600:0.#} h";
    }
}
