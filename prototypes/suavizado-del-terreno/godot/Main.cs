// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
// Fecha: 2026-12-24
using System.Diagnostics;
using System.Globalization;
using Godot;

namespace SpikeGodot;

/// <summary>
/// A fake simulation of 128 x 128 cells of 2 m (a river with its sand strip, four drawn ditches one cell wide) and
/// four ways of drawing it. User args after "--": mode=0..3 sub=1|4 cam=general|zanja|orilla capture=x.png bench=300 out=log.txt
/// </summary>
public partial class Main : Node3D
{
    private const int N = 128;
    private const float Cell = 2f;
    // Second round (2026-12-24): the drawn width is an argument (w=2|1.5|1|0.5); the bank keeps the proportions of the first round (0.7 and 1.3 m for 2 m).
    private static float HalfBed = 0.7f, HalfTop = 1.3f;
    private static int SdfN = 1024;
    private static float SdfTexel = N * Cell / SdfN;
    private const float SdfMax = 8f;
    private const float RiverHalf = 3.2f;
    private const float RiverK = 0.12f;

    private static readonly Dictionary<string, string> Args = new();
    private static StreamWriter? _out;
    private static readonly string[] ModeNames = { "ANTES (como el juego hoy)", "A: suavizado desde las casillas", "B: zanja desde la linea dibujada", "A+B: linea para lo dibujado, suavizado para lo generado", "A+B v2" };

    private readonly bool[] _river = new bool[N * N];
    private float[] _land = null!, _rbed = null!, _maskB = null!;
    private bool _widen;

    private readonly float[] _h0 = new float[N * N], _h = new float[N * N], _depth = new float[N * N], _level = new float[N * N];
    private readonly float[] _hOut = new float[N * N], _bed = new float[N * N];
    private float[] _hS = null!, _hOutS = null!;
    private float _blur;
    private readonly int[] _cls = new int[N * N], _clsOut = new int[N * N];
    private readonly bool[] _ditch = new bool[N * N];
    private readonly List<(Vector2 A, Vector2 B)> _segs = new();

    private static string Arg(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;
    private static double ArgD(string k, double d) => Args.TryGetValue(k, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : d;
    private static void Log(string s) { GD.Print(s); _out?.WriteLine(s); _out?.Flush(); }

    public override async void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string outPath = Arg("out", "");
        if (outPath.Length > 0) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!); _out = new StreamWriter(outPath, false); }
        int mode = (int)ArgD("mode", 0), sub = (int)ArgD("sub", 4);
        float width = (float)ArgD("w", 2);
        HalfBed = 0.35f * width; HalfTop = 0.65f * width;
        SdfN = (int)ArgD("sdf", 1024); SdfTexel = N * Cell / SdfN;
        _widen = Arg("widen", "0") == "1";
        bool carve = Arg("carve", "1") == "1";
        Log($"# godot={Engine.GetVersionInfo()["string"]} driver={RenderingServer.GetCurrentRenderingDriverName()} gpu={RenderingServer.GetVideoAdapterName()} args={string.Join(' ', Args.Select(kv => kv.Key + '=' + kv.Value))}");

        var sw = Stopwatch.StartNew();
        BuildSim();
        double simMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        BuildDerived();
        _blur = (float)ArgD("blur", 0);
        float blurH = (float)ArgD("blurh", _blur);
        _hS = Blur(_h, blurH); _hOutS = Blur(_hOut, blurH);
        double derivedMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        // v2: the generated river is carved from a blurred mask of its cells (smooth bank, full depth), not from blurred heights.
        _land = Spread(_h, j => !_ditch[j] && !_river[j], i => _ditch[i] || _river[i], 4);
        _rbed = Spread(_h, j => _river[j], i => !_river[i], 4);
        var mask = new float[N * N];
        for (int i = 0; i < N * N; i++) mask[i] = _river[i] ? 1f : 0f;
        _maskB = Blur(mask, (float)ArgD("rs", 1.2));
        double genMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        Log($"cpu_ms v2_river_layers={genMs:F2}");
        var sdf = BuildSdf();
        double sdfMs = sw.Elapsed.TotalMilliseconds;
        Log($"cpu_ms sim={simMs:F2} derived_cells(out,bed)={derivedMs:F2} sdf_1024x1024={sdfMs:F2} segments={_segs.Count} ditch_cells={_ditch.Count(b => b)}");
        if (Arg("metrics", "0") == "1") Metrics();

        var simTex = FloatTex(N, 4, (i, c) => c switch { 0 => _h[i], 1 => _depth[i], 2 => _level[i], _ => 0f });
        var outTex = FloatTex(N, 4, (i, c) => c switch { 0 => _hOut[i], 1 => _bed[i], 2 => _level[i] > -500f ? _level[i] : 0f, _ => _level[i] > -500f ? 1f : 0f });
        var smoothTex = FloatTex(N, 4, (i, c) => c switch { 0 => _hS[i], 1 => _hOutS[i], _ => 0f });
        var genTex = FloatTex(N, 4, (i, c) => c switch { 0 => _land[i], 1 => _rbed[i], 2 => _maskB[i], _ => 0f });
        var clsTex = ClassTex(_cls, mode is 1 or 3 or 4 ? _blur : 0);
        var clsOutTex = ClassTex(_clsOut, mode is 1 or 3 or 4 ? _blur : 0);
        var sdfImg = Image.CreateFromData(SdfN, SdfN, false, Image.Format.Rf, ToBytes(sdf));
        var sdfTex = ImageTexture.CreateFromImage(sdfImg);

        foreach (string shader in new[] { "res://terrain.gdshader", "res://water.gdshader" })
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>(shader) };
            mat.SetShaderParameter("mode", mode);
            mat.SetShaderParameter("cell_m", Cell);
            mat.SetShaderParameter("map_cells", (float)N);
            mat.SetShaderParameter("half_bed_m", HalfBed);
            mat.SetShaderParameter("half_top_m", HalfTop);
            mat.SetShaderParameter("sim_tex", simTex);
            mat.SetShaderParameter("out_tex", outTex);
            mat.SetShaderParameter("smooth_tex", smoothTex);
            mat.SetShaderParameter("cls_tex", clsTex);
            mat.SetShaderParameter("cls_out_tex", clsOutTex);
            mat.SetShaderParameter("sdf_tex", sdfTex);
            mat.SetShaderParameter("gen_tex", genTex);
            mat.SetShaderParameter("carve", carve);
            mat.SetShaderParameter("river_k", RiverK);
            mat.SetShaderParameter("pixel_normals", Arg("pn", "1") == "1");
            float side = (N - 1) * Cell;
            var plane = new PlaneMesh { Size = new Vector2(side, side), SubdivideWidth = (N - 1) * sub - 1, SubdivideDepth = (N - 1) * sub - 1 };
            AddChild(new MeshInstance3D
            {
                Mesh = plane,
                MaterialOverride = mat,
                Position = new Vector3(N * Cell * 0.5f, 0, N * Cell * 0.5f),
                CustomAabb = new Aabb(new Vector3(-side, -50, -side), new Vector3(2 * side, 200, 2 * side)),
            });
        }

        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38, 35, 0), ShadowEnabled = false });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.75f, 0.82f, 0.9f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.3f } });

        var cam = new OrbitCamera();
        switch (Arg("cam", "general"))
        {
            case "zanja": cam.Target = new Vector3(62, 20, 52); cam.Distance = 42; cam.Pitch = 0.95f; cam.Yaw = 0.25f; break;
            case "orilla": cam.Target = new Vector3(150, 20, 140); cam.Distance = 75; cam.Pitch = 1.0f; cam.Yaw = 0f; break;
            // Second round. 150 m is the initial distance of the game camera (data/game/camera/camera.jsonc).
            case "borde": cam.Target = new Vector3(60, 20, 50); cam.Distance = 14; cam.Pitch = 0.95f; cam.Yaw = 0.25f; break;
            case "normal": cam.Target = new Vector3(128, 20, 85); cam.Distance = 150; cam.Pitch = 1.05f; cam.Yaw = 0f; break;
            case "media": cam.Target = new Vector3(132, 20, 52); cam.Distance = 80; cam.Pitch = 1.05f; cam.Yaw = 0f; break;
            case "c-diagonal": cam.Target = new Vector3(55, 20, 49); cam.Distance = 22; cam.Pitch = 0.95f; cam.Yaw = 0.25f; break;
            case "c-quiebro": cam.Target = new Vector3(130, 20, 58); cam.Distance = 22; cam.Pitch = 0.95f; cam.Yaw = 0.25f; break;
            case "c-cruce": cam.Target = new Vector3(217, 20, 44); cam.Distance = 22; cam.Pitch = 0.95f; cam.Yaw = 0.25f; break;
            case "c-rio": cam.Target = new Vector3(139, 20, 156); cam.Distance = 30; cam.Pitch = 0.95f; cam.Yaw = 0.25f; break;
            default: cam.Target = new Vector3(128, 20, 100); cam.Distance = 165; cam.Pitch = 1.15f; cam.Yaw = 0f; break;
        }
        AddChild(cam);

        var layer = new CanvasLayer();
        string v2 = mode == 4 ? string.Create(CultureInfo.InvariantCulture, $": zanja de {width} m{(_widen ? ", ensanchada en diagonal" : "")}{(carve ? "" : ", sin tallar la malla")}{(SdfN != 1024 ? $", distancias a {SdfTexel} m" : "")}") : "";
        var label = new Label { Text = ModeNames[mode] + v2 + (_blur > 0 && mode is 1 or 3 ?$" (color suavizado ancho, sigma {_blur} casillas{(ArgD("blurh", _blur) > 0 ? "; alturas tambien" : "")})" : "") + (sub != 4 ? $" [malla {Cell / sub} m]" : ""), Position = new Vector2(12, 8) };
        label.AddThemeFontSizeOverride("font_size", 26);
        label.AddThemeColorOverride("font_color", Colors.White);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(label);
        AddChild(layer);

        string capture = Arg("capture", "");
        if (capture.Length > 0)
        {
            await Capture.SaveAfterFrames(this, capture, 6);
            Log($"captured {capture}");
        }
        int bench = (int)ArgD("bench", 0);
        if (bench > 0) await Bench(bench, mode, sub);
        if (capture.Length > 0 || bench > 0) { _out?.Dispose(); GetTree().Quit(); }
    }

    private async Task Bench(int frames, int mode, int sub)
    {
        var vp = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(vp, true);
        for (int i = 0; i < 60; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var gpu = new List<double>(); var cpu = new List<double>(); var wall = new List<double>();
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < frames; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            wall.Add(sw.Elapsed.TotalMilliseconds); sw.Restart();
            gpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp));
            cpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp));
        }
        gpu.Sort(); cpu.Sort(); wall.Sort();
        Log(string.Create(CultureInfo.InvariantCulture, $"bench mode={mode} sub={sub} cam={Arg("cam", "general")} frames={frames} gpu_ms_median={gpu[frames / 2]:F3} gpu_ms_p95={gpu[frames * 95 / 100]:F3} render_cpu_ms_median={cpu[frames / 2]:F3} frame_wall_ms_median={wall[frames / 2]:F3}"));
    }

    // ---- fake simulation -------------------------------------------------------------------------------------------

    private void BuildSim()
    {
        var river = new List<Vector2>();
        for (float x = -20; x <= 276; x += 1f) river.Add(new Vector2(x, 200f - 0.3f * x + 8f * MathF.Sin(x / 20f)));
        var noise = new FastNoiseLite { Seed = 7, Frequency = 0.02f, FractalOctaves = 3 };
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++)
        {
            int i = z * N + x;
            var p = new Vector2((x + 0.5f) * Cell, (z + 0.5f) * Cell);
            float dr = float.MaxValue;
            foreach (var r in river) dr = MathF.Min(dr, p.DistanceTo(r));
            _h0[i] = 20f + noise.GetNoise2D(p.X, p.Y) * 0.25f + MathF.Max(0, dr - 40f) * 0.04f;
            _cls[i] = dr < 26f ? 1 : dr < 36f ? 0 : 2;
            _clsOut[i] = _cls[i];
            _h[i] = _h0[i];
            if (dr < RiverHalf) { _h[i] -= 1f; _depth[i] = 0.6f; _river[i] = true; }
        }

        if (Arg("scene", "1") == "2")
        {
            // Second round: a diagonal, a dogleg, a crossing and a ditch that reaches the river; all with water.
            AddDitch(new[] { new Vector2(30, 24), new Vector2(80, 74) }, 0.5f);
            AddDitch(new[] { new Vector2(100, 22), new Vector2(128, 62), new Vector2(168, 50) }, 0.5f);
            AddDitch(new[] { new Vector2(192, 20), new Vector2(242, 70) }, 0.5f);
            AddDitch(new[] { new Vector2(244, 26), new Vector2(194, 60) }, 0.5f);
            AddDitch(new[] { new Vector2(112, 96), new Vector2(141, 162) }, 0.6f);
        }
        else
        {
            // Drawn ditches, one cell wide and 1 m deep: 45 degrees, 1:2, 1:5 and a half circle. The first two hold water.
            AddDitch(new[] { new Vector2(34, 24), new Vector2(92, 82) }, 0.5f);
            AddDitch(new[] { new Vector2(104, 16), new Vector2(184, 56) }, 0.5f);
            AddDitch(new[] { new Vector2(16, 96), new Vector2(116, 116) }, 0f);
            var arc = new List<Vector2>();
            for (int k = 0; k <= 32; k++) { float a = MathF.PI * k / 32f; arc.Add(new Vector2(216 + 18 * MathF.Cos(a), 30 + 18 * MathF.Sin(a))); }
            AddDitch(arc.ToArray(), 0f);
        }

        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++)
        {
            int i = z * N + x;
            if (_depth[i] > 0) { _level[i] = _h[i] + _depth[i]; continue; }
            float lowest = float.MaxValue;
            for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
            {
                int xx = x + dx, zz = z + dz;
                if (xx < 0 || zz < 0 || xx >= N || zz >= N) continue;
                int j = zz * N + xx;
                if (_depth[j] > 0) lowest = MathF.Min(lowest, _h[j] + _depth[j]);
            }
            _level[i] = lowest == float.MaxValue ? -1000f : lowest;
        }
    }

    /// <summary>Marks every cell the line touches, joined by faces (the water of the simulation moves through faces).</summary>
    private void AddDitch(Vector2[] line, float water)
    {
        int px = -1, pz = -1;
        for (int s = 0; s + 1 < line.Length; s++)
        {
            _segs.Add((line[s], line[s + 1]));
            int steps = (int)(line[s].DistanceTo(line[s + 1]) / 0.05f) + 1;
            for (int k = 0; k <= steps; k++)
            {
                var p = line[s].Lerp(line[s + 1], k / (float)steps);
                int x = (int)(p.X / Cell), z = (int)(p.Y / Cell);
                if (x == px && z == pz) continue;
                if (px >= 0 && x != px && z != pz) Dig(px, z, water);
                Dig(x, z, water);
                px = x; pz = z;
            }
        }
    }

    private void Dig(int x, int z, float water)
    {
        int i = z * N + x;
        if (_ditch[i] || _depth[i] > 0 && !_ditch[i]) return;
        _ditch[i] = true;
        _h[i] = _h0[i] - 1f;
        _depth[i] = water;
        _cls[i] = 3;
    }

    /// <summary>What option B needs besides the line, taken from the cells alone: the ground without the drawn ditches and the height of their bed.</summary>
    private void BuildDerived()
    {
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++)
        {
            int i = z * N + x;
            float sumOut = 0, sumBed = 0, wOut = 0, wBed = 0;
            for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
            {
                int xx = x + dx, zz = z + dz;
                if (xx < 0 || zz < 0 || xx >= N || zz >= N) continue;
                int j = zz * N + xx;
                float w = 1f / MathF.Pow(dx * dx + dz * dz + 0.05f, 3);
                if (_ditch[j]) { sumBed += _h[j] * w; wBed += w; } else { sumOut += _h[j] * w; wOut += w; }
            }
            _hOut[i] = _ditch[i] && wOut > 0 ? sumOut / wOut : _h[i];
            _bed[i] = wBed > 0 ? sumBed / wBed : _h[i];
        }
    }

    /// <summary>Cells in <paramref name="into"/> take the weighted mean of the nearby cells in <paramref name="from"/>; the rest keep their value.</summary>
    private static float[] Spread(float[] src, Func<int, bool> from, Func<int, bool> into, int radius)
    {
        var o = new float[N * N];
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++)
        {
            int i = z * N + x;
            o[i] = src[i];
            if (!into(i)) continue;
            float sum = 0, wsum = 0;
            for (int dz = -radius; dz <= radius; dz++) for (int dx = -radius; dx <= radius; dx++)
            {
                int xx = x + dx, zz = z + dz;
                if (xx < 0 || zz < 0 || xx >= N || zz >= N) continue;
                int j = zz * N + xx;
                if (!from(j)) continue;
                float w = 1f / MathF.Pow(dx * dx + dz * dz + 0.05f, 3);
                sum += src[j] * w; wsum += w;
            }
            if (wsum > 0) o[i] = sum / wsum;
        }
        return o;
    }

    /// <summary>widen=1: a line at an angle is drawn wider by |cos| + |sin|, the width its staircase of cells really has.</summary>
    private float WidenFactor(Vector2 a, Vector2 b)
    {
        if (!_widen) return 1f;
        var d = (b - a).Normalized();
        return MathF.Abs(d.X) + MathF.Abs(d.Y);
    }

    private float[] BuildSdf()
    {
        var d = new float[SdfN * SdfN];
        Array.Fill(d, SdfMax);
        foreach (var (a, b) in _segs)
        {
            float f = WidenFactor(a, b);
            int x0 = Math.Max(0, (int)((MathF.Min(a.X, b.X) - SdfMax) / SdfTexel)), x1 = Math.Min(SdfN - 1, (int)((MathF.Max(a.X, b.X) + SdfMax) / SdfTexel));
            int z0 = Math.Max(0, (int)((MathF.Min(a.Y, b.Y) - SdfMax) / SdfTexel)), z1 = Math.Min(SdfN - 1, (int)((MathF.Max(a.Y, b.Y) + SdfMax) / SdfTexel));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                float dist = SegDist(new Vector2((x + 0.5f) * SdfTexel, (z + 0.5f) * SdfTexel), a, b) / f;
                int i = z * SdfN + x;
                if (dist < d[i]) d[i] = dist;
            }
        }
        return d;
    }

    private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float t = Math.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0f, 1f);
        return p.DistanceTo(a + ab * t);
    }

    private static float[] Blur(float[] a, float sigma)
    {
        if (sigma <= 0) return a;
        int r = (int)MathF.Ceiling(3 * sigma);
        var k = new float[2 * r + 1]; float sum = 0;
        for (int i = -r; i <= r; i++) { k[i + r] = MathF.Exp(-i * i / (2 * sigma * sigma)); sum += k[i + r]; }
        var t = new float[N * N]; var o = new float[N * N];
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++) { float v = 0; for (int i = -r; i <= r; i++) v += k[i + r] * At(a, x + i, z); t[z * N + x] = v / sum; }
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++) { float v = 0; for (int i = -r; i <= r; i++) v += k[i + r] * At(t, x, z + i); o[z * N + x] = v / sum; }
        return o;
    }

    // ---- textures --------------------------------------------------------------------------------------------------

    private static byte[] ToBytes(float[] f) { var b = new byte[f.Length * 4]; Buffer.BlockCopy(f, 0, b, 0, b.Length); return b; }

    private static ImageTexture FloatTex(int n, int channels, Func<int, int, float> value)
    {
        var f = new float[n * n * channels];
        for (int i = 0; i < n * n; i++) for (int c = 0; c < channels; c++) f[i * channels + c] = value(i, c);
        return ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgbaf, ToBytes(f)));
    }

    private static ImageTexture ClassTex(int[] cls, float blur)
    {
        var b = new byte[N * N * 4];
        for (int c = 0; c < 4; c++)
        {
            var one = new float[N * N];
            for (int i = 0; i < N * N; i++) one[i] = cls[i] == c ? 1f : 0f;
            one = Blur(one, blur);
            for (int i = 0; i < N * N; i++) b[i * 4 + c] = (byte)Math.Clamp(one[i] * 255f + 0.5f, 0, 255);
        }
        return ImageTexture.CreateFromImage(Image.CreateFromData(N, N, false, Image.Format.Rgba8, b));
    }

    // ---- how far each drawing is from the cells (same maths as the shaders, on the CPU) -----------------------------

    private static float At(float[] a, int x, int z) => a[Math.Clamp(z, 0, N - 1) * N + Math.Clamp(x, 0, N - 1)];

    private static float Tri(float[] a, float wx, float wz)
    {
        float px = wx / Cell - 0.5f, pz = wz / Cell - 0.5f;
        int x = (int)MathF.Floor(px), z = (int)MathF.Floor(pz);
        float fx = px - x, fz = pz - z;
        float h00 = At(a, x, z), h10 = At(a, x + 1, z), h01 = At(a, x, z + 1), h11 = At(a, x + 1, z + 1);
        return fx + fz < 1 ? h00 + fx * (h10 - h00) + fz * (h01 - h00) : h11 + (1 - fx) * (h01 - h11) + (1 - fz) * (h10 - h11);
    }

    private static float Bilinear(float[] a, float wx, float wz)
    {
        float px = wx / Cell - 0.5f, pz = wz / Cell - 0.5f;
        int x = (int)MathF.Floor(px), z = (int)MathF.Floor(pz);
        float fx = px - x, fz = pz - z;
        return Mathf.Lerp(Mathf.Lerp(At(a, x, z), At(a, x + 1, z), fx), Mathf.Lerp(At(a, x, z + 1), At(a, x + 1, z + 1), fx), fz);
    }

    private static float BSpline(float[] a, float wx, float wz)
    {
        float px = wx / Cell - 0.5f, pz = wz / Cell - 0.5f;
        int x = (int)MathF.Floor(px), z = (int)MathF.Floor(pz);
        var wxs = Weights(px - x); var wzs = Weights(pz - z);
        float sum = 0;
        for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) sum += wxs[i] * wzs[j] * At(a, x - 1 + i, z - 1 + j);
        return sum;
    }

    private static float[] Weights(float f)
    {
        float f2 = f * f, f3 = f2 * f;
        return new[] { (1 - 3 * f + 3 * f2 - f3) / 6f, (4 - 6 * f2 + 3 * f3) / 6f, (1 + 3 * f + 3 * f2 - 3 * f3) / 6f, f3 / 6f };
    }

    private float LineDist(float wx, float wz)
    {
        float d = SdfMax; var p = new Vector2(wx, wz);
        foreach (var (a, b) in _segs) d = MathF.Min(d, SegDist(p, a, b) / WidenFactor(a, b));
        return d;
    }

    private float SeenHeight(int mode, float wx, float wz, float lineDist)
    {
        if (mode == 0) return Tri(_h, wx, wz);
        if (mode == 1) return BSpline(_hS, wx, wz);
        float t = Math.Clamp((HalfTop - lineDist) / (HalfTop - HalfBed), 0f, 1f);
        if (mode == 4)
        {
            float m = Math.Clamp((BSpline(_maskB, wx, wz) - (0.5f - RiverK)) / (2 * RiverK), 0f, 1f);
            float gen = Mathf.Lerp(BSpline(_land, wx, wz), BSpline(_rbed, wx, wz), m * m * (3 - 2 * m));
            return MathF.Min(gen, Mathf.Lerp(gen, Bilinear(_bed, wx, wz), t * t * (3 - 2 * t)));
        }
        float outside = mode == 2 ? Tri(_hOut, wx, wz) : BSpline(_hOutS, wx, wz);
        return Mathf.Lerp(outside, Bilinear(_bed, wx, wz), t);
    }

    /// <summary>Only around the drawn ditches (within 6 m of a line): the river is not a drawn shape.</summary>
    private void Metrics()
    {
        const float step = 0.25f, dugBy = 0.25f;
        for (int mode = 0; mode < 5; mode++)
        {
            double raise = 0, raiseMax = 0; int cells = 0, wet = 0, hidden = 0;
            for (int i = 0; i < N * N; i++)
            {
                if (!_ditch[i]) continue;
                float wx = (i % N + 0.5f) * Cell, wz = (i / N + 0.5f) * Cell;
                float v = SeenHeight(mode, wx, wz, LineDist(wx, wz));
                double r = v - _h[i];
                raise += r; raiseMax = Math.Max(raiseMax, r); cells++;
                if (_depth[i] > 0) { wet++; if (v >= _h[i] + _depth[i] - 0.02f) hidden++; }
            }
            int riverWet = 0, riverHidden = 0; double riverSeenDepth = 0;
            for (int i = 0; i < N * N; i++)
            {
                if (_ditch[i] || _depth[i] <= 0) continue;
                float wx = (i % N + 0.5f) * Cell, wz = (i / N + 0.5f) * Cell;
                float v = SeenHeight(mode, wx, wz, LineDist(wx, wz));
                riverWet++; riverSeenDepth += Math.Max(0, _h[i] + _depth[i] - v);
                if (v >= _h[i] + _depth[i] - 0.02f) riverHidden++;
            }
            Log(string.Create(CultureInfo.InvariantCulture, $"metrics_river mode={mode} blur={_blur} wet_cells={riverWet} water_hidden_at_centre={riverHidden} seen_depth_mean_m={riverSeenDepth / riverWet:F3} (sim 0.600)"));
            long dugSim = 0, dugSeen = 0, seenOutside = 0, simNotSeen = 0;
            double volSeen = 0, waterSeen = 0, volSim = 0, waterSim = 0;
            for (int i = 0; i < N * N; i++) if (_ditch[i]) { volSim += Cell * Cell * (_h0[i] - _h[i]); waterSim += Cell * Cell * _depth[i]; }
            for (float wz = step / 2; wz < N * Cell; wz += step) for (float wx = step / 2; wx < N * Cell; wx += step)
            {
                float ld = LineDist(wx, wz);
                if (ld > 6f) continue;
                int ci = (int)(wz / Cell) * N + (int)(wx / Cell);
                bool sim = _ditch[ci];
                float sh = SeenHeight(mode, wx, wz, ld);
                bool seen = sh < Tri(_h0, wx, wz) - dugBy;
                if (!_river[ci])
                {
                    volSeen += Math.Max(0, Tri(_h0, wx, wz) - sh) * step * step;
                    if (_level[ci] > -500f) waterSeen += Math.Max(0, _level[ci] - sh) * step * step;
                }
                if (sim) dugSim++;
                if (seen) dugSeen++;
                if (seen && !sim) seenOutside++;
                if (sim && !seen) simNotSeen++;
            }
            Log(string.Create(CultureInfo.InvariantCulture, $"metrics mode={mode} blur={_blur} ditch_cells={cells} bed_raise_mean_m={raise / cells:F3} bed_raise_max_m={raiseMax:F3} wet_cells={wet} water_hidden_at_centre={hidden} area_sim_m2={dugSim * step * step:F0} area_seen_m2={dugSeen * step * step:F0} seen_outside_sim_m2={seenOutside * step * step:F0} sim_not_seen_m2={simNotSeen * step * step:F0}"));
            Log(string.Create(CultureInfo.InvariantCulture, $"metrics_volume mode={mode} w={HalfTop / 0.65f:F2} widen={_widen} dug_sim_m3={volSim:F0} dug_seen_m3={volSeen:F0} water_sim_m3={waterSim:F0} water_seen_m3={waterSeen:F0}"));
        }
    }
}
