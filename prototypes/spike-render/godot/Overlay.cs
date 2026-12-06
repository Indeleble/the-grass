// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Diagnostics;
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

/// <summary>Overlay mesh per view chunk (ADR-0017 D10), contour by index texture (ADR-0018 D6), layer fill (D8) and F2 grouping on the CPU.</summary>
public sealed class Overlay
{
    private readonly Valley _v; private readonly Rid _scenario;
    public readonly ImageTexture Heights;
    public ImageTexture Index;
    public readonly ShaderMaterial Mat;
    private Rid _mm, _inst; private ArrayMesh? _mesh;
    public int Chunks;

    public Overlay(Rig rig, Valley v)
    {
        _v = v; _scenario = rig.Scenario;
        var hb = new byte[v.N * v.N * 4];
        Parallel.For(0, v.N, y => { for (int x = 0; x < v.N; x++) BitConverter.TryWriteBytes(hb.AsSpan((y * v.N + x) * 4, 4), v.H[y * v.N + x] * 1e-4f); });
        Heights = ImageTexture.CreateFromImage(Image.CreateFromData(v.N, v.N, false, Image.Format.Rf, hb));
        Index = ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.R8, new byte[1]));
        Mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/overlay.gdshader"), RenderPriority = 9 };
        Mat.SetShaderParameter("heights", Heights);
        var pal = Image.CreateEmpty(8, 1, false, Image.Format.Rgba8);
        Color[] cols = { new(0.9f, 0.9f, 0.3f), new(0.3f, 0.7f, 0.9f), new(0.2f, 0.4f, 0.9f), new(0.9f, 0.5f, 0.2f), new(0.6f, 0.3f, 0.8f), new(0.3f, 0.8f, 0.4f), new(0.8f, 0.2f, 0.3f), new(0.5f, 0.5f, 0.5f) };
        for (int i = 0; i < 8; i++) pal.SetPixel(i, 0, cols[i]);
        Mat.SetShaderParameter("palette", ImageTexture.CreateFromImage(pal));
    }

    public static ArrayMesh Grid(int q)
    {
        var verts = new List<Vector3>(); var idx = new List<int>(); float step = 32f / q;
        for (int y = 0; y <= q; y++) for (int x = 0; x <= q; x++) verts.Add(new Vector3(x * step, 0, y * step));
        for (int y = 0; y < q; y++) for (int x = 0; x < q; x++) { int a = y * (q + 1) + x, b = a + 1, c = a + q + 1, d = c + 1; idx.AddRange(new[] { a, c, b, b, c, d }); }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = verts.ToArray(); arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }

    /// <summary>One MultiMesh of chunk grids over the given chunks (grid resolution q: 16 near, 4 far).</summary>
    public void Show(IEnumerable<Vector2I> chunks, int q)
    {
        Hide();
        var list = chunks.ToList(); Chunks = list.Count;
        _mesh = U.Keep(Grid(q)); _mesh.SurfaceSetMaterial(0, Mat);
        _mm = RS.MultimeshCreate();
        RS.MultimeshAllocateData(_mm, list.Count, RS.MultimeshTransformFormat.Transform3D);
        RS.MultimeshSetMesh(_mm, _mesh.GetRid());
        var buf = new float[list.Count * 12];
        for (int i = 0; i < list.Count; i++) { int o = i * 12; buf[o] = 1; buf[o + 3] = list[i].X * 32f; buf[o + 5] = 1; buf[o + 10] = 1; buf[o + 11] = list[i].Y * 32f; }
        RS.MultimeshSetBuffer(_mm, buf);
        _inst = RS.InstanceCreate2(_mm, _scenario);
        RS.InstanceSetCustomAabb(_inst, new Aabb(new Vector3(0, -100, 0), new Vector3(_v.SizeM, 400, _v.SizeM)));
        RS.InstanceGeometrySetCastShadowsSetting(_inst, RS.ShadowCastingSetting.Off);
    }
    public void Hide() { if (_inst.IsValid) { RS.FreeRid(_inst); RS.FreeRid(_mm); _inst = default; } }
    public void SetVisible(bool on) { if (_inst.IsValid) RS.InstanceSetVisible(_inst, on); }

    public void SetIndex(byte[] data, int n, float k, bool fill)
    {
        var img = Image.CreateFromData(n, n, false, Image.Format.R8, data);
        if (Index.GetWidth() == n) Index.Update(img); else Index.SetImage(img);
        Mat.SetShaderParameter("index_tex", Index); Mat.SetShaderParameter("k", k); Mat.SetShaderParameter("fill", fill);
    }

    /// <summary>Island of about 1 km² (radius 564 m with a noisy edge) around a centre: index 1 inside.</summary>
    public (byte[] data, List<Vector2I> chunks) Island(Vector3 centre)
    {
        var d = new byte[_v.N * _v.N]; var chunks = new HashSet<Vector2I>();
        int cx = (int)(centre.X / 2), cz = (int)(centre.Z / 2), r = 282 + 40;
        for (int y = Math.Max(0, cz - r); y < Math.Min(_v.N, cz + r); y++) for (int x = Math.Max(0, cx - r); x < Math.Min(_v.N, cx + r); x++)
        {
            float dx = x - cx, dy = y - cz; float ang = Mathf.Atan2(dy, dx);
            float rr = 282 * (1 + 0.12f * Mathf.Sin(ang * 5) + 0.05f * Valley.Fbm(x / 30f, y / 30f, 11, 2));
            if (dx * dx + dy * dy < rr * rr) { d[y * _v.N + x] = 1; chunks.Add(new Vector2I(x / 16, y / 16)); }
        }
        // contour needs the neighbouring chunks too
        foreach (var c in chunks.ToList()) for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) chunks.Add(c + new Vector2I(i, j));
        return (d, chunks.Where(c => c.X >= 0 && c.Y >= 0 && c.X < _v.N / 16 && c.Y < _v.N / 16).ToList());
    }

    public byte[] Classes()
    {
        var d = new byte[_v.N * _v.N];
        Parallel.For(0, _v.N, y => { for (int x = 0; x < _v.N; x++) d[y * _v.N + x] = (byte)Math.Clamp((int)((Valley.Fbm(x / 90f, y / 90f, 21, 3) + 0.6f) * 6), 0, 7); });
        return d;
    }

    /// <summary>F2 on the CPU (ADR-0018 D8): k x k block, most frequent class, ties broken by a fixed order from data (here: lower class first).</summary>
    public static byte[] GroupMode(byte[] src, int n, int k, int[] tieOrder)
    {
        int m = n / k; var dst = new byte[m * m];
        Parallel.For(0, m, by =>
        {
            Span<int> cnt = stackalloc int[8];
            for (int bx = 0; bx < m; bx++)
            {
                cnt.Clear();
                for (int y = by * k; y < by * k + k; y++) { int row = y * n; for (int x = bx * k; x < bx * k + k; x++) cnt[src[row + x]]++; }
                int best = tieOrder[0];
                foreach (int c in tieOrder) if (cnt[c] > cnt[best]) best = c;
                dst[by * m + bx] = (byte)best;
            }
        });
        return dst;
    }

    public static List<Vector2I> AllChunks(Valley v) { var l = new List<Vector2I>(); for (int y = 0; y < v.N / 16; y++) for (int x = 0; x < v.N / 16; x++) l.Add(new Vector2I(x, y)); return l; }
}

/// <summary>A lot of icons of fixed size on screen (ADR-0018 D7).</summary>
public sealed class Icons
{
    private readonly Rid _mm, _inst; public readonly ShaderMaterial Mat; private readonly QuadMesh _q;
    public Icons(Rig rig, Valley v, int n, int seed, Color c, float sizePx = 16f)
    {
        Mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/icon.gdshader"), RenderPriority = 12 };
        Mat.SetShaderParameter("size_px", sizePx); Mat.SetShaderParameter("colour", c);
        _q = U.Keep(new QuadMesh { Size = Vector2.One }); _q.SurfaceSetMaterial(0, U.Keep(Mat));
        _mm = RS.MultimeshCreate(); RS.MultimeshAllocateData(_mm, n, RS.MultimeshTransformFormat.Transform3D); RS.MultimeshSetMesh(_mm, _q.GetRid());
        var buf = new float[n * 12];
        for (int i = 0; i < n; i++)
        {
            float x = U.Hf((ulong)(i + seed), 1) * v.SizeM, z = U.Hf((ulong)(i + seed), 2) * v.SizeM; int o = i * 12;
            buf[o] = 1; buf[o + 3] = x; buf[o + 5] = 1; buf[o + 7] = v.Sample(x, z) + 3; buf[o + 10] = 1; buf[o + 11] = z;
        }
        RS.MultimeshSetBuffer(_mm, buf);
        _inst = RS.InstanceCreate2(_mm, rig.Scenario);
        RS.InstanceSetCustomAabb(_inst, new Aabb(new Vector3(0, -100, 0), new Vector3(v.SizeM, 400, v.SizeM)));
        RS.InstanceGeometrySetCastShadowsSetting(_inst, RS.ShadowCastingSetting.Off);
    }
    public void SetVisible(bool on) => RS.InstanceSetVisible(_inst, on);
}
