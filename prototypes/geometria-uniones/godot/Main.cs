// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Presentación de las uniones: solo dibuja lo que calcula la simulación (../sim/Uniones).
using System.Globalization;
using Godot;
using Uniones;

namespace SpikeGodot;

/// <summary>
/// Argumentos tras "--": mode=capture|bench  caso=todos|nombre  enfoque=todos|A|B|C  out=carpeta  vistas=obl,top
/// capture: una imagen por caso, enfoque y vista, con el mismo encuadre. bench: tiempo de fotograma orientativo por enfoque.
/// </summary>
public partial class Main : Node3D
{
    private static readonly Dictionary<string, string> Args = new();
    private Params _p = null!;
    private Node3D? _escena;
    private Camera3D _cam = null!;
    private Label _rotulo = null!;
    private Shader _shader = null!;

    private static string Arg(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;

    // Encuadre fijo por caso (centro x, y de la simulación, distancia de cámara): el mismo para los tres enfoques.
    private static (double x, double y, double dist) Encuadre(string caso) => caso switch
    {
        "anillo" => (0, 0, 64),
        "lateral" => (0, 0, 40),
        _ => (0, 0, 30),
    };

    public override async void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string paramsPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "sim", "uniones.params.json"));
        _p = Params.Load(paramsPath);
        _shader = GD.Load<Shader>("res://camino.gdshader");

        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55, 35, 0), ShadowEnabled = true, LightEnergy = 1.1f });
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.75f, 0.82f, 0.9f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.45f,
            },
        });
        _cam = new Camera3D { Near = 0.5f, Far = 600f, Current = true };
        AddChild(_cam);
        var capa = new CanvasLayer();
        _rotulo = new Label { Position = new Vector2(12, 8) };
        _rotulo.AddThemeFontSizeOverride("font_size", 22);
        _rotulo.AddThemeColorOverride("font_color", Colors.White);
        _rotulo.AddThemeColorOverride("font_outline_color", Colors.Black);
        _rotulo.AddThemeConstantOverride("outline_size", 6);
        capa.AddChild(_rotulo);
        AddChild(capa);

        string modo = Arg("mode", "capture");
        string soloCaso = Arg("caso", "todos"), soloEnf = Arg("enfoque", "todos");
        var vistas = Arg("vistas", "obl,top").Split(',');
        string outDir = Arg("out", "capturas");
        System.IO.Directory.CreateDirectory(outDir);

        var enfoques = new[] { "A", "B", "C" }.Where(e => soloEnf == "todos" || soloEnf == e).ToArray();
        var log = new List<string>();
        foreach (var caso in Casos.Minimos(_p).Where(c => soloCaso == "todos" || soloCaso == c.Nombre))
        {
            var ter = new Terreno(_p, caso.PendienteGrados);
            var fa = new FormaA(caso, ter, _p);
            foreach (var enf in enfoques)
            {
                IForma f = enf switch { "A" => fa, "B" => new FormaB(caso, _p), _ => new FormaC(fa) };
                Construir(caso, ter, fa, f, enf);
                if (modo == "bench") { log.Add(await Medir(caso.Nombre, enf)); continue; }
                foreach (var v in vistas)
                {
                    Encuadrar(caso.Nombre, v);
                    _rotulo.Text = $"{caso.Nombre}  ·  enfoque {enf}  ·  vista {v}" + (enf != "B" && fa.Conflicto ? "  ·  A: CONFLICTO (no construible)" : "");
                    await Capture.SaveAfterFrames(this, System.IO.Path.Combine(outDir, $"{caso.Nombre}-{enf}-{v}.png"), 6);
                }
                GD.Print($"capturado {caso.Nombre} {enf}");
            }
        }
        if (log.Count > 0) { System.IO.File.WriteAllLines(System.IO.Path.Combine(outDir, "bench.txt"), log); foreach (var l in log) GD.Print(l); }
        GetTree().Quit();
    }

    private void Encuadrar(string caso, string vista)
    {
        var (x, y, d) = Encuadre(caso);
        var objetivo = new Vector3((float)x, 0, (float)y);
        double yaw = 0.6, pitch = vista == "top" ? 1.5707 : 0.85;
        var dir = new Vector3((float)(Math.Cos(pitch) * Math.Sin(yaw)), (float)Math.Sin(pitch), (float)(Math.Cos(pitch) * Math.Cos(yaw)));
        _cam.Position = objetivo + dir * (float)d;
        _cam.LookAt(objetivo, vista == "top" ? new Vector3(0, 0, -1) : Vector3.Up);
    }

    private void Construir(Caso caso, Terreno ter, FormaA fa, IForma f, string enf)
    {
        _escena?.QueueFree();
        _escena = new Node3D();
        AddChild(_escena);
        var rej = Terraformar.Aplanar(ter, fa.Rasante, f, _p);
        var mat = new ShaderMaterial { Shader = _shader };
        mat.SetShaderParameter("marco", (float)_p.MarcoM);
        mat.SetShaderParameter("origen", new Vector2((float)(-_p.MarcoM / 2), (float)(-_p.MarcoM / 2)));
        mat.SetShaderParameter("ruido_borde", (float)_p.RuidoBordeM);
        bool pintar = enf != "A";
        mat.SetShaderParameter("pintar", pintar);
        if (pintar) mat.SetShaderParameter("sdf", TexturaSdf(f));
        _escena.AddChild(new MeshInstance3D { Mesh = MallaTerreno(rej), MaterialOverride = mat });
        if (enf == "A") _escena.AddChild(new MeshInstance3D { Mesh = MallaCamino(fa.Malla), MaterialOverride = MaterialCamino() });
    }

    private ImageTexture TexturaSdf(IForma f)
    {
        var d = Terraformar.Textura(f, _p, out int lado);
        var bytes = new byte[lado * lado * 2];
        for (int i = 0; i < d.Length; i++) BitConverter.TryWriteBytes(new Span<byte>(bytes, i * 2, 2), (Half)d[i]);
        return ImageTexture.CreateFromImage(Image.CreateFromData(lado, lado, false, Image.Format.Rh, bytes));
    }

    private ArrayMesh MallaTerreno(Rejilla r)
    {
        int n = r.N; float c = (float)r.Cell;
        var v = new Vector3[n * n]; var nor = new Vector3[n * n]; var col = new Color[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int k = j * n + i;
                v[k] = new Vector3((float)(r.Origen.X + i * r.Cell), r.Z[k], (float)(r.Origen.Y + j * r.Cell));
                float hl = r.Z[j * n + Math.Max(0, i - 1)], hr = r.Z[j * n + Math.Min(n - 1, i + 1)];
                float hu = r.Z[Math.Max(0, j - 1) * n + i], hd = r.Z[Math.Min(n - 1, j + 1) * n + i];
                nor[k] = new Vector3(hl - hr, 2 * c, hu - hd).Normalized();
                col[k] = new Color(0.30f, 0.46f, 0.20f);
            }
        var idx = new int[(n - 1) * (n - 1) * 6]; int q = 0;
        for (int j = 0; j < n - 1; j++)
            for (int i = 0; i < n - 1; i++)
            {
                int a = j * n + i, b = a + 1, cc = a + n, d = cc + 1;
                // sentido horario visto desde arriba (cara frontal en Godot); con cull_disabled una cara trasera daría la normal invertida
                idx[q++] = a; idx[q++] = b; idx[q++] = cc; idx[q++] = b; idx[q++] = d; idx[q++] = cc;
            }
        return Malla(v, nor, col, idx);
    }

    private ArrayMesh MallaCamino(MallaA m)
    {
        int nv = m.Vertices;
        var v = new Vector3[nv]; var nor = new Vector3[nv]; var col = new Color[nv];
        for (int i = 0; i < nv; i++) { v[i] = new Vector3((float)m.V[i * 3], (float)m.V[i * 3 + 2], (float)m.V[i * 3 + 1]); nor[i] = Vector3.Up; col[i] = Colors.White; }
        return Malla(v, nor, col, m.I.ToArray());
    }

    private static ArrayMesh Malla(Vector3[] v, Vector3[] nor, Color[] col, int[] idx)
    {
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nor; arr[(int)Mesh.ArrayType.Color] = col; arr[(int)Mesh.ArrayType.Index] = idx;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return m;
    }

    private ShaderMaterial MaterialCamino()
    {
        var m = new ShaderMaterial { Shader = _shader };
        m.SetShaderParameter("malla", true);
        m.SetShaderParameter("pintar", false);
        return m;
    }

    /// <summary>Tiempo de fotograma orientativo: otra sesión usa la CPU a la vez.</summary>
    private async Task<string> Medir(string caso, string enf)
    {
        Encuadrar(caso, "obl");
        _rotulo.Text = "";
        for (int i = 0; i < 30; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var t = new List<double>();
        long prev = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < 300; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            t.Add(System.Diagnostics.Stopwatch.GetElapsedTime(prev, now).TotalMilliseconds); prev = now;
        }
        t.Sort();
        double prim = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        double draws = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        return string.Create(CultureInfo.InvariantCulture, $"{caso} {enf} frame_ms mediana={t[t.Count / 2]:0.00} p95={t[(int)(t.Count * 0.95)]:0.00} max={t[^1]:0.00} primitivas={prim} llamadas={draws}");
    }
}
