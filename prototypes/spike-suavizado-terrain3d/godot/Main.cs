// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿funcionan los bordes según la línea dibujada sobre Terrain3D, y a qué coste? / Fecha: 2026-12-28
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Godot;

namespace SpikeGodot;

/// <summary>
/// 1024 x 1024 cells of 2 m on Terrain3D with the game's own shaders: a river and drawn trenches of 2, 4 and 8 m, dug
/// cell by cell as the simulation does. One hidden window; everything is drawn in a sub-viewport of 1920 x 1080.
/// User args after "--": do=captures|edges|bench|cpu|fidelity (joined by +) dir=folder of the results shots=folder of the captures
/// </summary>
public partial class Main : Node3D
{
    private const int N = 1024;
    private const float Cell = 2f, Map = N * Cell;
    private const int ChunkCells = 16, Samples = 65;
    private const float ChunkM = 32f, SampleM = 0.5f, Margin = 6f, Slope = 1f, Toe = 0.3f;

    private sealed record Trench(string Name, float Width, float Depth, float Water, Vector2[] Line) { public float Bottom; }

    private static readonly Trench[] Trenches =
    {
        new("d45-w2", 2, 1, 0.5f, new Vector2[] { new(400.3f, 400.7f), new(440.3f, 440.7f) }),
        new("d45-w4", 4, 1, 0.5f, new Vector2[] { new(430.3f, 400.7f), new(470.3f, 440.7f) }),
        new("d45-w8", 8, 1, 0.5f, new Vector2[] { new(470.3f, 400.7f), new(510.3f, 440.7f) }),
        new("d12-w2", 2, 1, 0.5f, new Vector2[] { new(400.3f, 460.7f), new(440.3f, 480.7f) }),
        new("d12-w4", 4, 1, 0.5f, new Vector2[] { new(450.3f, 455.7f), new(490.3f, 475.7f) }),
        new("d12-w8", 8, 1, 0.5f, new Vector2[] { new(505.3f, 450.7f), new(545.3f, 470.7f) }),
        new("arc-w4", 4, 1, 0.5f, Arc(new Vector2(560, 428), 18)),
        new("bend-w2-deep3", 2, 3, 0, new Vector2[] { new(580, 445), new(600, 475), new(640, 468) }),
        new("cross-a", 2, 1, 0.5f, new Vector2[] { new(600, 400), new(640, 430) }),
        new("cross-b", 2, 1, 0.5f, new Vector2[] { new(640, 395), new(605, 435) }),
        new("mouth-w4", 4, 1, 0.6f, new Vector2[] { new(470, 492), new(507, 567) }),
    };

    private sealed record Variant(string Name, bool After, string Defines, int Tessellation);

    private static readonly Variant[] Variants =
    {
        new("0-antes", false, "", 0),
        new("1-pintada", true, "", 0),
        new("2-tallada-05", true, "#define CARVE\n", 2),
        new("3-tallada-025", true, "#define CARVE\n", 3),
        new("4-relieve", true, "#define RELIEF 12\n", 0),
        new("5-relieve-profundidad", true, "#define RELIEF 12\n#define WRITE_DEPTH\n", 0),
        // As 5, but the shadow maps take the undug ground: the ray is not followed once per cascade.
        new("6-relieve-profundidad-sin-sombra", true, "#define RELIEF 12\n#define WRITE_DEPTH\n#define SKIP_SHADOW\n", 0),
        // The ground writes its depth and the sheet draws all the water, against the same shape.
        new("7-relieve-lamina", true, "#define RELIEF 12\n#define WRITE_DEPTH\n#define SHEET_WATER\n", 0),
        new("8-relieve-lamina-sin-sombra", true, "#define RELIEF 12\n#define WRITE_DEPTH\n#define SHEET_WATER\n#define SKIP_SHADOW\n", 0),
    };

    private static readonly Dictionary<string, string> Args = new();
    private static StreamWriter _out = null!;

    private readonly float[] _land0 = new float[N * N], _simH = new float[N * N], _level = new float[N * N], _depth = new float[N * N];
    private readonly bool[] _dug = new bool[N * N], _river = new bool[N * N];
    private readonly byte[] _sub = new byte[N * N], _simSub = new byte[N * N];
    private float[] _drawnH = null!;
    private Color[] _simColour = null!, _drawnColour = null!;
    private Rid _waterRid;
    private Texture2Drd _water = null!;
    private Texture2DArray _dugLayers = null!;
    private ImageTexture _dugIndex = null!, _groundTex = null!;
    private int _tiles;

    private SubViewport _view = null!;
    private Camera3D _camera = null!;
    private Node? _terrain;
    private Node3D? _sheet;
    private bool _grass = true;

    private static readonly Color[] Palette = { new("#d2b97c"), new("#9c968a"), new("#7a6a52"), new("#5c4a33") };

    private static Vector2[] Arc(Vector2 c, float r)
    {
        var p = new Vector2[25];
        for (int k = 0; k <= 24; k++) { float a = MathF.PI * k / 24f; p[k] = c + r * new Vector2(MathF.Cos(a), -MathF.Sin(a)); }
        return p;
    }

    private static void Log(string s) { GD.Print(s); _out.WriteLine(s); _out.Flush(); }
    private static string F(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
    private static string Arg(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception e) { GD.PrintErr(e.ToString()); _out?.WriteLine(e.ToString()); }
        finally { _out?.Dispose(); GetTree().Quit(); }
    }

    private async Task Run()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string dir = Arg("dir", "../resultados"), shots = Arg("shots", "../capturas");
        var todo = Arg("do", "captures").Split('+');
        Directory.CreateDirectory(dir); Directory.CreateDirectory(shots);
        _out = new StreamWriter(Path.Combine(dir, Arg("log", string.Join('-', todo)) + ".txt"), false);
        DisplayServer.WindowSetPosition(new Vector2I(-2000, -2000));
        GetViewport().Disable3D = true;
        Log($"# godot={Engine.GetVersionInfo()["string"]} gpu={RenderingServer.GetVideoAdapterName()} args={string.Join(' ', Args.Select(kv => kv.Key + '=' + kv.Value))}");

        BuildSim();
        BuildTextures();
        if (todo.Contains("cpu")) Cpu();
        if (todo.Contains("fidelity")) Fidelity();

        _view = new SubViewport { Size = new Vector2I(1920, 1080), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(_view);
        _view.AddChild(new DirectionalLight3D { Rotation = new Vector3(-0.5f, 0.8f, 0), ShadowEnabled = true });
        _view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.55f, 0.68f, 0.82f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.7f, 0.75f, 0.85f), AmbientLightEnergy = 0.35f } });
        _camera = new Camera3D { Fov = 50, Far = 20000, Near = 0.5f };
        _view.AddChild(_camera);
        _camera.Current = true;

        var only = Arg("variants", "");
        var variants = Variants.Where(v => only.Length == 0 || only.Split(',').Contains(v.Name[..1])).ToArray();
        if (todo.Contains("captures")) await Captures(variants, shots);
        if (todo.Contains("edges")) await Edges(variants, shots);
        if (todo.Contains("bench")) await Bench(variants);
        _water.TextureRdRid = default;
        RenderingServer.GetRenderingDevice().FreeRid(_waterRid);
    }

    // ---- the fake simulation -------------------------------------------------------------------------------------------

    private static float Base(float x, float z) => 20f + 0.004f * (x - 512f);

    private static float RiverDist(float x, float z)
    {
        float best = float.MaxValue;
        for (float rx = x - 24; rx <= x + 24; rx += 0.5f)
            best = MathF.Min(best, new Vector2(rx - x, 560f - 0.2f * (rx - 500f) + 10f * MathF.Sin(rx / 25f) - z).Length());
        return best;
    }

    private static float LineDist(Vector2 p, Vector2[] line)
    {
        float d = float.MaxValue;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var ab = line[i + 1] - line[i];
            float t = Math.Clamp((p - line[i]).Dot(ab) / ab.LengthSquared(), 0f, 1f);
            d = MathF.Min(d, p.DistanceTo(line[i] + ab * t));
        }
        return d;
    }

    private static Vector2 Centre(int i) => new((i % N + 0.5f) * Cell, (i / N + 0.5f) * Cell);

    private void BuildSim()
    {
        var noise = new FastNoiseLite { Seed = 7, Frequency = 0.02f, FractalOctaves = 3 };
        for (int i = 0; i < N * N; i++)
        {
            var p = Centre(i);
            float river = MathF.Abs(560f - 0.2f * (p.X - 500f) - p.Y) < 60f ? RiverDist(p.X, p.Y) : 1000f;
            _land0[i] = Base(p.X, p.Y) + noise.GetNoise2D(p.X, p.Y) * 0.25f;
            _simH[i] = _land0[i];
            _sub[i] = (byte)(river < 12f ? 0 : river < 22f ? 1 : 2);
            if (river < 4.5f) { _river[i] = true; _simH[i] = _land0[i] - 1f; _sub[i] = 1; }
            _simSub[i] = _sub[i];
        }
        foreach (var t in Trenches)
        {
            int first = (int)(t.Line[0].Y / Cell) * N + (int)(t.Line[0].X / Cell);
            t.Bottom = _land0[first] - t.Depth;
            if (t.Name == "mouth-w4") t.Bottom = Base(500, 550) - 1f;
            var band = Band(t);
            // The batter the simulation leaves around the band: one unit up per unit out from the edge of its cells.
            for (int z = (int)(380 / Cell); z < (int)(600 / Cell); z++) for (int x = (int)(380 / Cell); x < (int)(660 / Cell); x++)
            {
                int i = z * N + x;
                float h;
                if (band.Contains(i)) h = t.Bottom;
                else
                {
                    float d = LineDist(Centre(i), t.Line) - t.Width / 2f;
                    if (d > Margin) continue;
                    h = t.Bottom + MathF.Max(0.5f, d) * Slope;
                }
                if (h >= _simH[i] - 0.01f || _river[i]) continue;
                _simH[i] = h; _dug[i] = true; _simSub[i] = 3;
                if (t.Water > 0) _level[i] = t.Bottom + t.Water;
            }
        }
        for (int i = 0; i < N * N; i++)
        {
            if (_river[i]) { var p = Centre(i); _level[i] = Base(p.X, p.Y) - 0.4f; }
            _depth[i] = _level[i] > 0 ? MathF.Max(0, _level[i] - _simH[i]) : 0;
            if (_depth[i] <= 0) _level[i] = _simH[i];
        }

        // What the presentation would send instead: the undug ground, a smooth bank for the river, colours without the dug cells.
        var land = Fill(_simH, i => _dug[i] || _river[i], i => !_dug[i] && !_river[i]);
        var bed = Fill(_simH, i => !_river[i] && NearRiver(i), i => _river[i]);
        var mask = new float[N * N];
        for (int i = 0; i < N * N; i++) mask[i] = _river[i] ? 1f : 0f;
        mask = Blur(mask, 1.2f);
        _drawnH = new float[N * N];
        for (int i = 0; i < N * N; i++)
        {
            float m = Mathf.SmoothStep(0.5f - 0.35f, 0.5f + 0.35f, mask[i]);
            _drawnH[i] = Mathf.Lerp(land[i], m > 0 ? bed[i] : land[i], m);
        }
        _simColour = _simSub.Select(s => Palette[s]).ToArray();
        var clean = _sub.Select(s => Palette[s]).ToArray();
        var (r, g, b) = (Blur(clean.Select(c => c.R).ToArray(), 1f), Blur(clean.Select(c => c.G).ToArray(), 1f), Blur(clean.Select(c => c.B).ToArray(), 1f));
        _drawnColour = new Color[N * N];
        for (int i = 0; i < N * N; i++) _drawnColour[i] = new Color(r[i], g[i], b[i]);
    }

    private bool NearRiver(int i)
    {
        int x = i % N, z = i / N;
        for (int dz = -4; dz <= 4; dz++) for (int dx = -4; dx <= 4; dx++)
        {
            int xx = x + dx, zz = z + dz;
            if (xx >= 0 && zz >= 0 && xx < N && zz < N && _river[zz * N + xx]) return true;
        }
        return false;
    }

    // The cells of the band as StrokeBand.Cells: centre inside, or crossed by the axis and joined by faces.
    private static HashSet<int> Band(Trench t)
    {
        var cells = new HashSet<int>();
        for (int s = 0; s + 1 < t.Line.Length; s++)
        {
            int steps = (int)(t.Line[s].DistanceTo(t.Line[s + 1]) / 0.05f) + 1, px = -1, pz = -1;
            for (int k = 0; k <= steps; k++)
            {
                var p = t.Line[s].Lerp(t.Line[s + 1], k / (float)steps);
                int x = (int)(p.X / Cell), z = (int)(p.Y / Cell);
                if (px >= 0 && x != px && z != pz) cells.Add(pz * N + x);
                cells.Add(z * N + x); px = x; pz = z;
                for (int dz = -5; dz <= 5; dz++) for (int dx = -5; dx <= 5; dx++)
                {
                    int i = (z + dz) * N + x + dx;
                    if (!cells.Contains(i) && LineDist(Centre(i), t.Line) <= t.Width / 2f) cells.Add(i);
                }
            }
        }
        return cells;
    }

    private static float[] Fill(float[] src, Func<int, bool> into, Func<int, bool> from)
    {
        const int R = 8;
        var o = (float[])src.Clone();
        for (int i = 0; i < N * N; i++)
        {
            if (!into(i)) continue;
            float sum = 0, w = 0; int x = i % N, z = i / N;
            for (int dz = -R; dz <= R; dz++) for (int dx = -R; dx <= R; dx++)
            {
                int xx = x + dx, zz = z + dz;
                if (xx < 0 || zz < 0 || xx >= N || zz >= N || !from(zz * N + xx)) continue;
                float d2 = dx * dx + dz * dz, k = 1f / (d2 * d2 * d2);
                sum += k * src[zz * N + xx]; w += k;
            }
            if (w > 0) o[i] = sum / w;
        }
        return o;
    }

    private static float[] Blur(float[] a, float sigma)
    {
        int r = (int)MathF.Ceiling(3 * sigma);
        var k = Enumerable.Range(-r, 2 * r + 1).Select(i => MathF.Exp(-i * i / (2 * sigma * sigma))).ToArray();
        float sum = k.Sum();
        var t = new float[N * N]; var o = new float[N * N];
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++) { float v = 0; for (int i = -r; i <= r; i++) v += k[i + r] * a[z * N + Math.Clamp(x + i, 0, N - 1)]; t[z * N + x] = v / sum; }
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++) { float v = 0; for (int i = -r; i <= r; i++) v += k[i + r] * t[Math.Clamp(z + i, 0, N - 1) * N + x]; o[z * N + x] = v / sum; }
        return o;
    }

    // ---- textures ------------------------------------------------------------------------------------------------------

    private static byte[] Bytes(float[] f) => MemoryMarshal.AsBytes(f.AsSpan()).ToArray();

    private static (float D, float Bottom) FieldAt(Vector2 p, IEnumerable<Trench> near)
    {
        float best = Margin, bottom = 0;
        foreach (var t in near)
        {
            float d = LineDist(p, t.Line) - t.Width / 2f;
            if (d < best) { best = d; bottom = t.Bottom; }
        }
        return (best, bottom);
    }

    private static bool Touches(Trench t, int cx, int cz) =>
        LineDist(new Vector2((cx + 0.5f) * ChunkM, (cz + 0.5f) * ChunkM), t.Line) < ChunkM * 0.7072f + t.Width / 2f + Margin;

    private static float[]? Tile(int cx, int cz)
    {
        var near = Trenches.Where(t => Touches(t, cx, cz)).ToArray();
        if (near.Length == 0) return null;
        var f = new float[Samples * Samples * 2];
        for (int z = 0; z < Samples; z++) for (int x = 0; x < Samples; x++)
        {
            var (d, b) = FieldAt(new Vector2(cx * ChunkM + x * SampleM, cz * ChunkM + z * SampleM), near);
            f[(z * Samples + x) * 2] = d; f[(z * Samples + x) * 2 + 1] = b;
        }
        // The bottom must not fade to 0 where the distance saturates: take the nearest shape's.
        for (int i = 0; i < Samples * Samples; i++) if (f[i * 2 + 1] == 0) f[i * 2 + 1] = near[0].Bottom;
        return f;
    }

    private void BuildTextures()
    {
        const int C = N / ChunkCells;
        var index = new float[C * C];
        var images = new Godot.Collections.Array<Image>();
        for (int z = 0; z < C; z++) for (int x = 0; x < C; x++)
        {
            if (Tile(x, z) is not { } tile) continue;
            images.Add(Image.CreateFromData(Samples, Samples, false, Image.Format.Rgf, Bytes(tile)));
            index[z * C + x] = images.Count;
        }
        _tiles = images.Count;
        _dugLayers = new Texture2DArray();
        _dugLayers.CreateFromImages(images);
        _dugIndex = ImageTexture.CreateFromImage(Image.CreateFromData(C, C, false, Image.Format.Rf, Bytes(index)));
        _groundTex = ImageTexture.CreateFromImage(Image.CreateFromData(N, N, false, Image.Format.Rf, Bytes(_drawnH)));

        // As the game: a texture of the rendering device shared through Texture2Drd.
        var water = new float[N * N * 2];
        for (int i = 0; i < N * N; i++) { water[2 * i] = _level[i]; water[2 * i + 1] = _depth[i]; }
        var format = new RDTextureFormat { Width = N, Height = N, Format = RenderingDevice.DataFormat.R32G32Sfloat, UsageBits = RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.StorageBit | RenderingDevice.TextureUsageBits.CanUpdateBit };
        _waterRid = RenderingServer.GetRenderingDevice().TextureCreate(format, new RDTextureView(), new Godot.Collections.Array<byte[]> { Bytes(water) });
        _water = new Texture2Drd { TextureRdRid = _waterRid };
        Log($"tiles={_tiles} dug_cells={_dug.Count(d => d)}");
    }

    // ---- the drawing ---------------------------------------------------------------------------------------------------

    private static string Read(string res) => Godot.FileAccess.GetFileAsString(res).Replace("\r\n", "\n");

    private static string Swap(string code, string old, string now) =>
        code.Contains(old) ? code.Replace(old, now) : throw new InvalidOperationException("Not in the shader: " + old);

    private static string TerrainCode(Variant v)
    {
        string code = Read("res://shaders/terrain_game.gdshader");
        if (!v.After) return code;
        code = Swap(code, "void vertex() {\n", v.Defines + Read("res://shaders/dug_field.txt") + "void vertex() {\n");
        code = Swap(code, " v_vertex.y = h;\n", "#ifdef CARVE\n h = min(h, dug_height(dug_field(v_vertex.xz + vec2(draw_offset_m))));\n#endif\n v_vertex.y = h;\n");
        return Swap(code, " ROUGHNESS = roughness;\n", """
 vec3 seen = vec3(ground_world.x, v_vertex.y, ground_world.y);
#ifdef CARVE
 seen.y = bilerp ? dot(weights, vec4(h[0], h[1], h[2], h[3])) : seen.y;
#endif
 float pixel_m = 0.5 * (length(base_ddx) + length(base_ddy));
 vec3 seen_colour = ALBEDO;
 vec3 seen_normal = w_normal;
 vec3 undug = seen;
#ifdef SKIP_SHADOW
 if (!IN_SHADOW_PASS)
#endif
 dug_paint(seen, normalize((INV_VIEW_MATRIX * vec4(-VIEW, 0.0)).xyz), pixel_m, seen_colour, seen_normal);
 ALBEDO = seen_colour;
 NORMAL = normalize(mat3(VIEW_MATRIX) * seen_normal);
#ifdef WRITE_DEPTH
 DEPTH = FRAGCOORD.z;
 if (seen != undug) {
 vec4 clip = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(seen, 1.0));
 DEPTH = clip.z / clip.w;
 }
#endif
 ROUGHNESS = roughness;

""");
    }

    private static string SheetCode(Variant v)
    {
        string code = Read("res://shaders/water_game.gdshader");
        if (!v.After) return code;
        // The depth is the level less the ground that is drawn, so sheet and ground share one edge.
        code = Swap(code, "void vertex() {\n", (v.Tessellation > 0 ? "#define NO_FIELD\n" : "") + Read("res://shaders/dug_field.txt") + "void vertex() {\n");
        code = Swap(code, "void fragment() {\n", """
uniform highp sampler2D drawn_ground : filter_nearest, repeat_disable;
float smooth_depth(vec2 xz) {
	vec2 p = xz / cell_side_m - 0.5;
	ivec2 cell = ivec2(floor(p));
	vec2 f = p - vec2(cell);
	float ground = mix(mix(texelFetch(drawn_ground, cell, 0).r, texelFetch(drawn_ground, cell + ivec2(1, 0), 0).r, f.x),
		mix(texelFetch(drawn_ground, cell + ivec2(0, 1), 0).r, texelFetch(drawn_ground, cell + ivec2(1, 1), 0).r, f.x), f.y);
#ifndef NO_FIELD
	ground = min(ground, dug_height(dug_field(xz)));
#endif
	ivec2 centre = ivec2(floor(p + 0.5));
	vec2 t = p - vec2(centre);
	vec3 across = vec3(0.5 * (0.5 - t.x) * (0.5 - t.x), 0.75 - t.x * t.x, 0.5 * (0.5 + t.x) * (0.5 + t.x)) + 0.001;
	vec3 down = vec3(0.5 * (0.5 - t.y) * (0.5 - t.y), 0.75 - t.y * t.y, 0.5 * (0.5 + t.y) * (0.5 + t.y)) + 0.001;
	vec2 sum = vec2(0.0);
	for (int row = 0; row < 3; row++) {
		for (int column = 0; column < 3; column++) {
			vec2 s = level_and_depth(centre + ivec2(column - 1, row - 1));
			float w = s.g >= drawn_min_depth_m ? across[column] * down[row] : 0.0;
			sum += vec2(s.r, 1.0) * w;
		}
	}
	return sum.y > 0.0 ? sum.x / sum.y - ground : 0.0;
}

void fragment() {

""");
        return Swap(code, "float depth = depth_at(world_xz);", "float depth = smooth_depth(world_xz);");
    }

    private void Build(Variant v)
    {
        _sheet?.QueueFree();
        if (_terrain is not null) { _view.RemoveChild(_terrain); _terrain.QueueFree(); }
        var terrain = ClassDB.Instantiate("Terrain3D").As<Node>();
        _terrain = terrain;
        terrain.Set("free_editor_textures", false);
        _view.AddChild(terrain);
        terrain.Set("region_size", N);
        terrain.Set("vertex_spacing", Cell);
        terrain.Set("collision_mode", 0);
        terrain.Set("tessellation_level", v.Tessellation);
        terrain.Call("set_camera", _camera);
        terrain.Set("cull_margin", 4f);
        if (Args.ContainsKey("mesh")) terrain.Set("mesh_size", int.Parse(Arg("mesh", "48")));

        var material = terrain.Get("material").As<GodotObject>();
        material.Set("show_checkered", false);
        material.Set("world_background", 0);
        var plain = Image.CreateEmpty(16, 16, true, Image.Format.Rgba8);
        plain.Fill(Colors.White); plain.GenerateMipmaps();
        var texture = ClassDB.Instantiate("Terrain3DTextureAsset").As<Resource>();
        texture.Set("albedo_texture", ImageTexture.CreateFromImage(plain));
        terrain.Get("assets").As<GodotObject>().Set("texture_list", new Godot.Collections.Array<Resource> { texture });
        material.Set("shader_override", new Shader { Code = TerrainCode(v) });
        material.Set("shader_override_enabled", true);
        material.Call("update");
        void Param(string name, Variant2 value) => material.Call("set_shader_param", name, value.V);
        Param("draw_offset_m", new(Cell / 2));
        Param("_background_mode", new(0));
        BindGrass(Param, v.After);
        var (shallow, deep) = (new Color("#6f9aa0"), new Color("#12333d"));
        if (v.After)
        {
            Param("dug_layers", new(_dugLayers)); Param("dug_index", new(_dugIndex)); Param("dug_water", new(_water));
            Param("dug_colour", new(Palette[3])); Param("dug_shallow", new(shallow)); Param("dug_deep", new(deep));
        }

        var data = terrain.Get("data").As<GodotObject>();
        var region = data.Call("add_region_blank", new Vector2I(0, 0), false).As<GodotObject>();
        var whole = new Rect2I(0, 0, N, N);
        region.Get("height_map").As<Image>().BlitRect(Image.CreateFromData(N, N, false, Image.Format.Rf, Bytes(v.After ? _drawnH : _simH)), whole, Vector2I.Zero);
        var colours = new byte[N * N * 4];
        var from = v.After ? _drawnColour : _simColour;
        for (int i = 0; i < N * N; i++) { colours[4 * i] = (byte)from[i].R8; colours[4 * i + 1] = (byte)from[i].G8; colours[4 * i + 2] = (byte)from[i].B8; colours[4 * i + 3] = 128; }
        region.Get("color_map").As<Image>().BlitRect(Image.CreateFromData(N, N, false, Image.Format.Rgba8, colours), whole, Vector2I.Zero);
        region.Set("edited", true);
        data.Call("update_maps", 3, false, true);

        var sheet = new ShaderMaterial { Shader = new Shader { Code = SheetCode(v) }, RenderPriority = (int)Material.RenderPriorityMin };
        sheet.SetShaderParameter("surface", _water);
        sheet.SetShaderParameter("drawn_ground", _groundTex);
        sheet.SetShaderParameter("dug_layers", _dugLayers);
        sheet.SetShaderParameter("dug_index", _dugIndex);
        sheet.SetShaderParameter("map_cells", new Vector2I(N, N));
        sheet.SetShaderParameter("cell_side_m", Cell);
        sheet.SetShaderParameter("shore_reach_cells", 2);
        sheet.SetShaderParameter("drawn_min_depth_m", 0.01f);
        sheet.SetShaderParameter("edge_fade_depth_m", 0.05f);
        sheet.SetShaderParameter("shallow_colour", shallow);
        sheet.SetShaderParameter("deep_colour", deep);
        sheet.SetShaderParameter("deep_colour_depth_m", 1.5f);
        sheet.SetShaderParameter("shallow_opacity", 0.45f);
        sheet.SetShaderParameter("deep_opacity", 0.9f);
        _sheet = new Node3D();
        const float Block = 512f;
        var mesh = new PlaneMesh { Size = new Vector2(Block, Block), SubdivideWidth = 127, SubdivideDepth = 127, Material = sheet };
        for (int z = 0; z < 5; z++) for (int x = 0; x < 5; x++)
            _sheet.AddChild(new MeshInstance3D { Mesh = mesh, CustomAabb = new Aabb(-Block / 2, 10, -Block / 2, Block, 20, Block), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(-3 + (x + 0.5f) * Block, 0, -3 + (z + 0.5f) * Block) });
        _sheet.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f, 2f, 5f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#a9a49a") }, Position = new Vector3(612, Trenches[7].Bottom + 1f, 472.9f) });
        _sheet.Visible = Arg("sheet", "1") == "1";
        _view.AddChild(_sheet);
    }

    private readonly record struct Variant2(Godot.Variant V)
    {
        public Variant2(float v) : this(Godot.Variant.From(v)) { }
        public Variant2(int v) : this(Godot.Variant.From(v)) { }
        public Variant2(GodotObject v) : this(Godot.Variant.From(v)) { }
        public Variant2(Color v) : this(Godot.Variant.From(v)) { }
    }

    private void BindGrass(Action<string, Variant2> param, bool after)
    {
        param("road_chunk_side_m", new(0f));
        param("grass_regions", new(Godot.Variant.From(_grass ? new Vector2I(1, 1) : Vector2I.Zero)));
        if (!_grass) return;
        var cover = new byte[N * N * 2];
        for (int i = 0; i < N * N; i++)
        {
            bool bare = _river[i] || (!after && _dug[i]);
            cover[2 * i] = (byte)(bare || _sub[i] < 2 ? 0 : 150); cover[2 * i + 1] = (byte)(bare ? 0 : 40);
        }
        var layers = new Texture2DArray();
        layers.CreateFromImages(new Godot.Collections.Array<Image> { Image.CreateFromData(N, N, false, Image.Format.Rg8, cover) });
        param("grass_layers", new(layers));
        param("grass_strength", new(Godot.Variant.From(Enumerable.Range(0, 256).Select(i => i / 255f).ToArray())));
        param("grass_green_colour", new(new Color("#5f8a3a")));
        param("grass_parched_colour", new(new Color("#c2ad68")));
    }

    // ---- cameras and captures ------------------------------------------------------------------------------------------

    private void Look(float x, float z, float distance, float pitchDeg, float yawDeg)
    {
        _camera.Projection = Camera3D.ProjectionType.Perspective;
        float p = Mathf.DegToRad(pitchDeg), w = Mathf.DegToRad(yawDeg);
        var target = new Vector3(x, 20, z);
        _camera.Position = target + distance * new Vector3(MathF.Cos(p) * MathF.Sin(w), MathF.Sin(p), MathF.Cos(p) * MathF.Cos(w));
        _camera.LookAt(target);
    }

    private static readonly (string Name, float X, float Z, float Distance, float Pitch, float Yaw)[] Shots =
    {
        ("normal", 520, 470, 150, 45, 0),
        ("cerca-w4", 450, 421, 32, 40, 20),
        ("cerca-w2", 420, 421, 24, 40, 20),
        ("cerca-w8", 490, 421, 38, 40, 20),
        ("rasante", 450, 421, 30, 14, 60),
        ("profunda", 602, 468, 28, 45, 10),
        ("cruce", 621, 416, 28, 45, 10),
        ("arco", 560, 418, 50, 50, 0),
        ("boca", 504, 561, 40, 42, 10),
        ("orilla", 560, 548, 60, 45, 0),
        ("lejos", 520, 470, 600, 40, 0),
    };

    private async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    private async Task Captures(Variant[] variants, string dir)
    {
        var only = Arg("cams", "");
        foreach (var v in variants)
        {
            Build(v);
            await Frames(20);
            foreach (var s in Shots)
            {
                if (only.Length > 0 && !only.Split(',').Contains(s.Name)) continue;
                Look(s.X, s.Z, s.Distance, s.Pitch, s.Yaw);
                await Frames(8);
                _view.GetTexture().GetImage().SavePng(Path.Combine(dir, $"{s.Name}-{v.Name}.png"));
            }
            Log("captured " + v.Name);
        }
    }

    // ---- K2: how straight the edge is ----------------------------------------------------------------------------------

    /// <summary>From above, without perspective: at each station along the line, where the picture stops looking like the
    /// middle of the trench, on both sides. The deviation is from the straight line fitted to those points.</summary>
    private async Task Edges(Variant[] variants, string dir)
    {
        const float ViewM = 40f, PixelsPerM = 1080f / ViewM;
        _grass = false;
        foreach (var v in variants)
        {
            Build(v);
            await Frames(20);
            foreach (var t in Trenches.Take(6))
            {
                var (a, b) = (t.Line[0], t.Line[1]);
                var mid = (a + b) / 2;
                _camera.Projection = Camera3D.ProjectionType.Orthogonal;
                _camera.Size = ViewM;
                _camera.Position = new Vector3(mid.X, 80, mid.Y);
                _camera.RotationDegrees = new Vector3(-90, 0, 0);
                await Frames(8);
                var image = _view.GetTexture().GetImage();
                if (t.Name == "d45-w4") image.SavePng(Path.Combine(dir, $"cenital-{v.Name}.png"));
                var along = (b - a).Normalized(); var across = new Vector2(-along.Y, along.X);
                Color At(Vector2 p) { var q = (p - mid) * PixelsPerM + new Vector2(960, 540); return image.GetPixel(Math.Clamp((int)q.X, 0, 1919), Math.Clamp((int)q.Y, 0, 1079)); }
                static float Far(Color c, Color d) => MathF.Abs(c.R - d.R) + MathF.Abs(c.G - d.G) + MathF.Abs(c.B - d.B);
                foreach (int side in new[] { -1, 1 })
                {
                    var offsets = new List<(float S, float O)>();
                    for (float s = -12f; s <= 12f; s += 0.1f)
                    {
                        var p = mid + along * s;
                        var (water, outside) = (At(p), At(p + across * side * (t.Width / 2 + 5f)));
                        // From outside in: the water is where the picture is nearer to the middle than to the ground outside.
                        for (float o = t.Width / 2 + 4f; o > 0; o -= 0.02f)
                        {
                            var c = At(p + across * side * o);
                            if (c.B > c.R && Far(c, water) < 0.5f * Far(outside, water)) { offsets.Add((s, o)); break; }
                        }
                    }
                    if (offsets.Count < 100) { Log($"edge {v.Name} {t.Name} side={side} not found ({offsets.Count})"); continue; }
                    float ms = offsets.Average(q => q.S), mo = offsets.Average(q => q.O);
                    float k = offsets.Sum(q => (q.S - ms) * (q.O - mo)) / offsets.Sum(q => (q.S - ms) * (q.S - ms));
                    var dev = offsets.Select(q => MathF.Abs(q.O - mo - k * (q.S - ms))).Order().ToArray();
                    Log(F($"edge {v.Name} {t.Name} side={side} n={dev.Length} mean_offset_m={mo:F2} dev_p95_m={dev[dev.Length * 95 / 100]:F3} dev_max_m={dev[^1]:F3}"));
                }
            }
        }
        _grass = true;
    }

    // ---- K3: GPU -------------------------------------------------------------------------------------------------------

    private async Task Bench(Variant[] variants)
    {
        const int FrameCount = 300;
        var vp = _view.GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(vp, true);
        var all = new Dictionary<string, List<double>>();
        for (int pass = 0; pass < 3; pass++) foreach (var v in variants)
        {
            Build(v);
            await Frames(40);
            foreach (var s in Shots.Where(s => s.Name is "normal" or "cerca-w8" or "lejos" or "rasante"))
            {
                Look(s.X, s.Z, s.Distance, s.Pitch, s.Yaw);
                await Frames(30);
                var gpu = new List<double>();
                for (int i = 0; i < FrameCount; i++) { await Frames(1); gpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp)); }
                gpu.Sort();
                Log(F($"bench pass={pass} cam={s.Name} variant={v.Name} gpu_median_ms={gpu[FrameCount / 2]:F3} gpu_p95_ms={gpu[FrameCount * 95 / 100]:F3}"));
                string key = s.Name + " " + v.Name;
                if (!all.TryGetValue(key, out var list)) all[key] = list = new();
                list.Add(gpu[FrameCount / 2]);
            }
        }
        foreach (var (key, list) in all.OrderBy(p => p.Key)) Log(F($"summary {key} median_of_passes_ms={list.Order().ElementAt(list.Count / 2):F3} min={list.Min():F3} max={list.Max():F3}"));
    }

    // ---- K4 and K6 -----------------------------------------------------------------------------------------------------

    private void Cpu()
    {
        var tile = new List<double>(); var upload = new List<double>();
        var sw = new Stopwatch();
        for (int i = 0; i < 220; i++)
        {
            sw.Restart();
            var f = Tile(13 + i % 3, 13)!;
            double made = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            _dugLayers.UpdateLayer(Image.CreateFromData(Samples, Samples, false, Image.Format.Rgf, Bytes(f)), i % _tiles);
            if (i >= 20) { tile.Add(made); upload.Add(sw.Elapsed.TotalMilliseconds); }
        }
        // Undug ground of one chunk, with the neighbours it reads.
        var fill = new List<double>();
        for (int i = 0; i < 220; i++)
        {
            sw.Restart(); FillChunk(13, 13);
            if (i >= 20) fill.Add(sw.Elapsed.TotalMilliseconds);
        }
        foreach (var (name, list) in new[] { ("tile_build", tile), ("tile_upload", upload), ("undug_ground_chunk", fill) })
        {
            list.Sort();
            Log(F($"cpu {name} median_ms={list[list.Count / 2]:F3} max_ms={list[^1]:F3}"));
        }
        BuildTextures(); // the loop above wrote over the layers
    }

    private float FillChunk(int cx, int cz)
    {
        float keep = 0;
        for (int z = cz * ChunkCells; z < (cz + 1) * ChunkCells; z++) for (int x = cx * ChunkCells; x < (cx + 1) * ChunkCells; x++)
        {
            if (!_dug[z * N + x]) continue;
            float sum = 0, w = 0;
            for (int dz = -8; dz <= 8; dz++) for (int dx = -8; dx <= 8; dx++)
            {
                int j = (z + dz) * N + x + dx;
                if (_dug[j] || _river[j]) continue;
                float d2 = dx * dx + dz * dz, k = 1f / (d2 * d2 * d2);
                sum += k * _simH[j]; w += k;
            }
            keep += w > 0 ? sum / w : 0;
        }
        return keep;
    }

    private void Fidelity()
    {
        foreach (var t in Trenches.Take(6))
        {
            double simEarth = 0, simWater = 0, seenEarth = 0, seenWater = 0, beforeWater = 0; int wet = 0, hidden = 0;
            var (min, max) = (t.Line[0].Min(t.Line[1]) - Vector2.One * 9, t.Line[0].Max(t.Line[1]) + Vector2.One * 9);
            for (int z = (int)(min.Y / Cell); z < max.Y / Cell; z++) for (int x = (int)(min.X / Cell); x < max.X / Cell; x++)
            {
                int i = z * N + x;
                if (!_dug[i] || LineDist(Centre(i), t.Line) > t.Width / 2 + 3) continue;
                simEarth += Cell * Cell * (_land0[i] - _simH[i]); simWater += Cell * Cell * _depth[i];
                if (_depth[i] <= 0.01f) continue;
                wet++;
                float d = LineDist(Centre(i), t.Line) - t.Width / 2;
                if (t.Bottom + MathF.Max(0, d + Toe) * Slope >= _level[i] - 0.01f) hidden++;
            }
            const float Step = 0.1f;
            for (float z = min.Y; z < max.Y; z += Step) for (float x = min.X; x < max.X; x += Step)
            {
                float d = LineDist(new Vector2(x, z), t.Line) - t.Width / 2;
                if (d > 3) continue;
                float land = Bilinear(_drawnH, x, z), h = MathF.Min(land, t.Bottom + MathF.Max(0, d + Toe) * Slope);
                seenEarth += (land - h) * Step * Step; seenWater += MathF.Max(0, t.Bottom + t.Water - h) * Step * Step;
                beforeWater += MathF.Max(0, Bilinear(_depth, x, z)) * Step * Step;
            }
            Log(F($"fidelity {t.Name} earth_sim_m3={simEarth:F0} earth_seen_pct={100 * seenEarth / simEarth:F0} water_sim_m3={simWater:F0} water_seen_pct={100 * seenWater / simWater:F0} water_seen_before_pct={100 * beforeWater / simWater:F0} wet_cells={wet} wet_cells_seen_dry_at_centre={hidden}"));
        }
    }

    private static float Bilinear(float[] a, float wx, float wz)
    {
        float px = wx / Cell - 0.5f, pz = wz / Cell - 0.5f;
        int x = (int)px, z = (int)pz; float fx = px - x, fz = pz - z;
        return Mathf.Lerp(Mathf.Lerp(a[z * N + x], a[z * N + x + 1], fx), Mathf.Lerp(a[(z + 1) * N + x], a[(z + 1) * N + x + 1], fx), fz);
    }
}
