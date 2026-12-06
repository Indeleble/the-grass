// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Diagnostics;
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

public static class Meshes
{
    /// <summary>Merges primitive meshes (with an offset/scale) into one ArrayMesh surface. Optionally writes the vertex id into UV2.x.</summary>
    public static ArrayMesh Merge(IEnumerable<(PrimitiveMesh m, Transform3D t)> parts, bool vertexIdInUv2 = false)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
        foreach (var (m, t) in parts)
        {
            var a = m.GetMeshArrays(); int b = v.Count;
            foreach (Vector3 p in (Vector3[])a[(int)Mesh.ArrayType.Vertex]) v.Add(t * p);
            foreach (Vector3 p in (Vector3[])a[(int)Mesh.ArrayType.Normal]) n.Add((t.Basis * p).Normalized());
            foreach (Vector2 p in (Vector2[])a[(int)Mesh.ArrayType.TexUV]) uv.Add(p);
            foreach (int i in (int[])a[(int)Mesh.ArrayType.Index]) idx.Add(b + i);
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = n.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        if (vertexIdInUv2) arr[(int)Mesh.ArrayType.TexUV2] = Enumerable.Range(0, v.Count).Select(i => new Vector2(i, 0)).ToArray();
        arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return mesh;
    }
    public static Transform3D At(float x, float y, float z, float sx = 1, float sy = 1, float sz = 1) => new(Basis.Identity.Scaled(new Vector3(sx, sy, sz)), new Vector3(x, y, z));
    public static ArrayMesh Crossed(float w, float h) => Merge(new (PrimitiveMesh, Transform3D)[]
    {
        (new QuadMesh { Size = new Vector2(w, h) }, new Transform3D(Basis.Identity, new Vector3(0, h / 2, 0))),
        (new QuadMesh { Size = new Vector2(w, h) }, new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), new Vector3(0, h / 2, 0))),
    });
    public static int Tris(Mesh m) { int t = 0; for (int s = 0; s < m.GetSurfaceCount(); s++) { var a = m.SurfaceGetArrays(s); t += ((int[])a[(int)Mesh.ArrayType.Index]).Length / 3; } return t; }
}

/// <summary>Aspect: three levels (near, mid, impostor), height, shadows per level (ADR-0018 D2, D10).</summary>
public sealed class Aspect
{
    public string Name = ""; public float Height; public Mesh[] Levels = new Mesh[3]; public bool[] Shadow = { true, false, false };
    public static Aspect Tree(Material solid, Material imp)
    {
        var a = new Aspect { Name = "tree", Height = 5f };
        a.Levels[0] = Meshes.Merge(new (PrimitiveMesh, Transform3D)[] { (new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.18f, Height = 2.2f, RadialSegments = 8, Rings = 1 }, Meshes.At(0, 1.1f, 0)), (new SphereMesh { Radius = 1.4f, Height = 2.8f, RadialSegments = 12, Rings = 6 }, Meshes.At(0, 3.4f, 0)) });
        a.Levels[1] = Meshes.Merge(new (PrimitiveMesh, Transform3D)[] { (new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.15f, Height = 2.2f, RadialSegments = 4, Rings = 0 }, Meshes.At(0, 1.1f, 0)), (new CylinderMesh { TopRadius = 0f, BottomRadius = 1.4f, Height = 3.2f, RadialSegments = 6, Rings = 0 }, Meshes.At(0, 3.4f, 0)) });
        a.Levels[2] = Meshes.Crossed(2.8f, 5f);
        a.Levels[0].SurfaceSetMaterial(0, solid); a.Levels[1].SurfaceSetMaterial(0, solid); a.Levels[2].SurfaceSetMaterial(0, imp);
        return a;
    }
    public static Aspect Shrub(Material solid, Material imp)
    {
        var a = new Aspect { Name = "shrub", Height = 1.5f };
        a.Levels[0] = Meshes.Merge(new (PrimitiveMesh, Transform3D)[] { (new SphereMesh { Radius = 0.8f, Height = 1.4f, RadialSegments = 10, Rings = 5 }, Meshes.At(0, 0.75f, 0)) });
        a.Levels[1] = Meshes.Merge(new (PrimitiveMesh, Transform3D)[] { (new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.8f, Height = 1.4f, RadialSegments = 5, Rings = 0 }, Meshes.At(0, 0.7f, 0)) });
        a.Levels[2] = Meshes.Crossed(1.6f, 1.5f);
        a.Levels[0].SurfaceSetMaterial(0, solid); a.Levels[1].SurfaceSetMaterial(0, solid); a.Levels[2].SurfaceSetMaterial(0, imp);
        return a;
    }
}

/// <summary>Plants in lots per view block (ADR-0018 D1): one MultiMesh per (aspect, level) per block, ranges per lot from pixel thresholds.</summary>
public sealed class PlantField
{
    public static readonly float[] LevelPx = { 40f, 10f, 2f }; // [PREGUNTA: aplicada la recomendada — umbrales en píxeles provisionales]
    public const float PxK = 1158f; // (1080 / 2) / tan(50° / 2): pixels of 1 m at 1 m with the spec camera
    private readonly Valley _v; private readonly Rid _scenario; private readonly Node? _nodeParent;
    public readonly Aspect[] Aspects; public readonly int Count; public readonly float BlockM; public readonly int BlocksPerSide;
    private readonly List<int>[][] _byBlock; // [block][aspect] -> plant ids
    private readonly float[] _px, _pz; private readonly byte[] _asp;
    private readonly List<(Rid mm, Rid inst, int block, int aspect, int level)> _lots = new();
    private readonly List<MultiMeshInstance3D> _nodes = new();
    public float RangeScale = 1f; public bool UseNodes; public bool Shadows = true;
    public double CreateMs;
    public ShaderMaterial Solid, Imp;

    public PlantField(Rig rig, Valley v, int count, float blockM, bool useNodes = false, float rangeScale = 1f)
    {
        _v = v; _scenario = rig.Scenario; _nodeParent = rig.Vp; Count = count; BlockM = blockM; UseNodes = useNodes; RangeScale = rangeScale;
        var sh = GD.Load<Shader>("res://shaders/plant.gdshader");
        Solid = new ShaderMaterial { Shader = sh }; Imp = new ShaderMaterial { Shader = sh }; Imp.SetShaderParameter("impostor", true);
        Aspects = new[] { Aspect.Tree(Solid, Imp), Aspect.Shrub(Solid, Imp) };
        foreach (var asp in Aspects) foreach (var m in asp.Levels) U.Keep(m);
        U.Keep(Solid); U.Keep(Imp);
        BlocksPerSide = (int)Math.Ceiling(v.SizeM / blockM);
        _byBlock = new List<int>[BlocksPerSide * BlocksPerSide][];
        for (int b = 0; b < _byBlock.Length; b++) _byBlock[b] = new[] { new List<int>(), new List<int>() };
        _px = new float[count]; _pz = new float[count]; _asp = new byte[count];
        for (int i = 0; i < count; i++)
        {
            _px[i] = U.Hf((ulong)i, 1) * (v.SizeM - 1); _pz[i] = U.Hf((ulong)i, 2) * (v.SizeM - 1); _asp[i] = (byte)(U.Hf((ulong)i, 3) < 0.4f ? 0 : 1);
            int b = (int)(_pz[i] / blockM) * BlocksPerSide + (int)(_px[i] / blockM);
            _byBlock[b][_asp[i]].Add(i);
        }
        var sw = Stopwatch.StartNew();
        for (int b = 0; b < _byBlock.Length; b++) for (int a = 0; a < 2; a++) if (_byBlock[b][a].Count > 0) for (int l = 0; l < 3; l++) CreateLot(b, a, l);
        CreateMs = sw.Elapsed.TotalMilliseconds;
        for (int b = 0; b < _byBlock.Length; b++) RebuildBlock(b);
        U.Log($"plants count={count} block_m={blockM} blocks={_byBlock.Length} lots={(UseNodes ? _nodes.Count : _lots.Count)} nodes={UseNodes} create_ms={U.F(CreateMs, "0")} tris_levels_tree={string.Join('/', Aspects[0].Levels.Select(Meshes.Tris))} shrub={string.Join('/', Aspects[1].Levels.Select(Meshes.Tris))}");
    }

    private Vector3 BlockOrigin(int b) => new((b % BlocksPerSide) * BlockM + BlockM / 2, 0, (b / BlocksPerSide) * BlockM + BlockM / 2);

    private void CreateLot(int b, int a, int l)
    {
        var o = BlockOrigin(b); o.Y = _v.Sample(o.X, o.Z);
        int n = _byBlock[b][a].Count;
        var (min, max) = Range(a, l);
        var aabb = new Aabb(new Vector3(-BlockM / 2 - 2, -60, -BlockM / 2 - 2), new Vector3(BlockM + 4, 120, BlockM + 4));
        if (UseNodes)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = Aspects[a].Levels[l], InstanceCount = n };
            var node = new MultiMeshInstance3D { Multimesh = mm, Position = o, VisibilityRangeBegin = min, VisibilityRangeEnd = max, VisibilityRangeBeginMargin = min * 0.1f, VisibilityRangeEndMargin = max * 0.1f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self, CustomAabb = aabb, CastShadow = Aspects[a].Shadow[l] && Shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
            node.SetMeta("lot", new Vector3I(b, a, l));
            _nodeParent!.AddChild(node); _nodes.Add(node);
            return;
        }
        var rmm = RS.MultimeshCreate();
        RS.MultimeshAllocateData(rmm, n, RS.MultimeshTransformFormat.Transform3D, false, true);
        RS.MultimeshSetMesh(rmm, Aspects[a].Levels[l].GetRid());
        var inst = RS.InstanceCreate2(rmm, _scenario);
        RS.InstanceSetTransform(inst, new Transform3D(Basis.Identity, o));
        RS.InstanceSetCustomAabb(inst, aabb);
        RS.InstanceGeometrySetVisibilityRange(inst, min, max, min * 0.1f, max * 0.1f, RS.VisibilityRangeFadeMode.Self);
        RS.InstanceGeometrySetCastShadowsSetting(inst, Aspects[a].Shadow[l] && Shadows ? RS.ShadowCastingSetting.On : RS.ShadowCastingSetting.Off);
        _lots.Add((rmm, inst, b, a, l));
    }

    public (float min, float max) Range(int a, int l)
    {
        float h = Aspects[a].Height;
        float min = l == 0 ? 0 : h * PxK / LevelPx[l - 1] * RangeScale, max = h * PxK / LevelPx[l] * RangeScale;
        return (min, max);
    }

    private float[] _buf = new float[16 * 4096];
    /// <summary>Rebuilds the instance list of a block (positions from the replica sampler, rotation/scale/variation from the id hash) and uploads every lot of it.</summary>
    public void RebuildBlock(int b)
    {
        var o = BlockOrigin(b); o.Y = _v.Sample(o.X, o.Z);
        for (int a = 0; a < 2; a++)
        {
            var ids = _byBlock[b][a]; if (ids.Count == 0) continue;
            if (_buf.Length < ids.Count * 16) _buf = new float[ids.Count * 16];
            for (int k = 0; k < ids.Count; k++)
            {
                int i = ids[k]; ulong id = (ulong)i;
                float rot = U.Hf(id, 5) * Mathf.Tau, s = 0.7f + 0.6f * U.Hf(id, 6), cs = Mathf.Cos(rot) * s, sn = Mathf.Sin(rot) * s;
                float x = _px[i] - o.X, z = _pz[i] - o.Z, y = _v.Sample(_px[i], _pz[i]) - o.Y;
                int q = k * 16;
                _buf[q] = cs; _buf[q + 1] = 0; _buf[q + 2] = sn; _buf[q + 3] = x;
                _buf[q + 4] = 0; _buf[q + 5] = s; _buf[q + 6] = 0; _buf[q + 7] = y;
                _buf[q + 8] = -sn; _buf[q + 9] = 0; _buf[q + 10] = cs; _buf[q + 11] = z;
                _buf[q + 12] = U.Hf(id, 7) < 0.2f ? 0.7f : 0.05f; _buf[q + 13] = 1; _buf[q + 14] = U.Hf(id, 8) < 0.3f ? 1 : 0; _buf[q + 15] = U.Hf(id, 9);
            }
            var span = new ReadOnlySpan<float>(_buf, 0, ids.Count * 16);
            if (UseNodes) { foreach (var nd in _nodes) { var m = (Vector3I)nd.GetMeta("lot"); if (m.X == b && m.Y == a) nd.Multimesh.Buffer = span.ToArray(); } }
            else for (int l = 0; l < 3; l++) RS.MultimeshSetBuffer(LotOf(b, a, l), span);
        }
    }

    private Dictionary<(int, int, int), Rid>? _lotIndex;
    private Rid LotOf(int b, int a, int l)
    {
        if (_lotIndex == null) { _lotIndex = new(); foreach (var x in _lots) _lotIndex[(x.block, x.aspect, x.level)] = x.mm; }
        return _lotIndex.TryGetValue((b, a, l), out var r) ? r : default;
    }

    /// <summary>Degradation step 8 (ADR-0018 D12): only changes ranges, rebuilds nothing.</summary>
    public void SetRangeScale(float s)
    {
        RangeScale = s;
        foreach (var x in _lots) { var (min, max) = Range(x.aspect, x.level); RS.InstanceGeometrySetVisibilityRange(x.inst, min, max, min * 0.1f, max * 0.1f, RS.VisibilityRangeFadeMode.Self); }
        foreach (var nd in _nodes) { var m = (Vector3I)nd.GetMeta("lot"); var (min, max) = Range(m.Y, m.Z); nd.VisibilityRangeBegin = min; nd.VisibilityRangeEnd = max; nd.VisibilityRangeBeginMargin = min * 0.1f; nd.VisibilityRangeEndMargin = max * 0.1f; }
    }

    public void SetShadows(bool nearOn)
    {
        foreach (var x in _lots) RS.InstanceGeometrySetCastShadowsSetting(x.inst, nearOn && Aspects[x.aspect].Shadow[x.level] ? RS.ShadowCastingSetting.On : RS.ShadowCastingSetting.Off);
    }
    /// <summary>Step 2 of ADR-0019 D6: no plant shadows beyond a distance from the camera (per block).</summary>
    public void SetShadowsWithin(Vector3 cam, float dist)
    {
        foreach (var x in _lots)
        {
            bool on = Aspects[x.aspect].Shadow[x.level] && BlockOrigin(x.block).DistanceTo(new Vector3(cam.X, 0, cam.Z)) < dist;
            RS.InstanceGeometrySetCastShadowsSetting(x.inst, on ? RS.ShadowCastingSetting.On : RS.ShadowCastingSetting.Off);
        }
    }

    public void SetVisible(bool on) { foreach (var x in _lots) RS.InstanceSetVisible(x.inst, on); foreach (var nd in _nodes) nd.Visible = on; }
    public int Blocks => _byBlock.Length;
    public int PlantsInBlock(int b) => _byBlock[b][0].Count + _byBlock[b][1].Count;

    public void Free()
    {
        foreach (var x in _lots) { RS.FreeRid(x.inst); RS.FreeRid(x.mm); }
        _lots.Clear(); _lotIndex = null;
        foreach (var nd in _nodes) nd.QueueFree();
        _nodes.Clear();
    }
}

/// <summary>Settlers (ADR-0018 D11): one global lot per (aspect, level), buffer rewritten every frame, animation by vertex texture.</summary>
public sealed class Colonists
{
    public const int Frames = 32;
    private readonly Valley _v; private readonly Camera3D _cam;
    public readonly int N;
    private readonly float[] _cx, _cz, _r, _speed, _ph;
    private readonly Rid[] _mm = new Rid[3], _inst = new Rid[3];
    private readonly float[][] _buf = new float[3][];
    public readonly int[] CountPerLevel = new int[3];
    public double Time;
    public static readonly float[] LevelPx = { 40f, 10f };
    public bool Shadow = true;

    public Colonists(Rig rig, Valley v, int n, Vector3 centre, float spread)
    {
        _v = v; _cam = rig.Cam; N = n;
        _cx = new float[n]; _cz = new float[n]; _r = new float[n]; _speed = new float[n]; _ph = new float[n];
        for (int i = 0; i < n; i++) { ulong id = (ulong)(i + 1000000); _cx[i] = centre.X + (U.Hf(id, 1) - 0.5f) * spread; _cz[i] = centre.Z + (U.Hf(id, 2) - 0.5f) * spread; _r[i] = 10 + 60 * U.Hf(id, 3); _speed[i] = 1.1f + 0.4f * U.Hf(id, 4); _ph[i] = U.Hf(id, 5) * Mathf.Tau; }
        var (near, mid, vat) = BuildMeshes();
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/colonist.gdshader") };
        mat.SetShaderParameter("vat", vat); mat.SetShaderParameter("frames_per_clip", Frames);
        near.SurfaceSetMaterial(0, mat); mid.SurfaceSetMaterial(0, mat);
        var iconMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/icon.gdshader"), RenderPriority = 10 };
        iconMat.SetShaderParameter("size_px", 5f); iconMat.SetShaderParameter("colour", new Color(0.35f, 0.3f, 0.55f));
        var point = new QuadMesh { Size = Vector2.One }; point.SurfaceSetMaterial(0, iconMat);
        Mesh[] meshes = { near, mid, point };
        foreach (var m in meshes) U.Keep(m); U.Keep(mat); U.Keep(iconMat); U.Keep(vat);
        for (int l = 0; l < 3; l++)
        {
            _mm[l] = RS.MultimeshCreate();
            RS.MultimeshAllocateData(_mm[l], n, RS.MultimeshTransformFormat.Transform3D, false, true);
            RS.MultimeshSetMesh(_mm[l], meshes[l].GetRid());
            RS.MultimeshSetVisibleInstances(_mm[l], 0);
            _inst[l] = RS.InstanceCreate2(_mm[l], rig.Scenario);
            RS.InstanceSetCustomAabb(_inst[l], new Aabb(new Vector3(-1, -100, -1), new Vector3(v.SizeM + 2, 400, v.SizeM + 2))); // fixed box of the map size
            RS.InstanceGeometrySetCastShadowsSetting(_inst[l], l == 0 ? RS.ShadowCastingSetting.On : RS.ShadowCastingSetting.Off);
            _buf[l] = new float[n * 16];
        }
        U.Log($"colonists n={n} tris_near={Meshes.Tris(near)} tris_mid={Meshes.Tris(mid)} vat={vat.GetWidth()}x{vat.GetHeight()}");
    }

    public void SetShadow(bool on) { Shadow = on; RS.InstanceGeometrySetCastShadowsSetting(_inst[0], on ? RS.ShadowCastingSetting.On : RS.ShadowCastingSetting.Off); }
    public void SetVisible(bool on) { for (int l = 0; l < 3; l++) RS.InstanceSetVisible(_inst[l], on); }
    public float RangeScale = 1f;

    /// <summary>The per-frame work of Presentation + Game: interpolated position, level by pixels per settler, the three buffers.</summary>
    public void Update(double dt, bool frozen = false)
    {
        if (!frozen) Time += dt;
        var cam = _cam.GlobalPosition;
        float dNear = 1.7f * PlantField.PxK / LevelPx[0] * RangeScale, dMid = 1.7f * PlantField.PxK / LevelPx[1] * RangeScale;
        Array.Clear(CountPerLevel);
        for (int i = 0; i < N; i++)
        {
            float ang = _ph[i] + (float)Time * _speed[i] / _r[i];
            float x = _cx[i] + Mathf.Cos(ang) * _r[i], z = _cz[i] + Mathf.Sin(ang) * _r[i];
            float y = _v.Sample(x, z);
            float dx = x - cam.X, dy = y - cam.Y, dz = z - cam.Z; float d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            int l = d < dNear ? 0 : d < dMid ? 1 : 2;
            int q = CountPerLevel[l]++ * 16; var b = _buf[l];
            float hx = -Mathf.Sin(ang), hz = Mathf.Cos(ang); // heading along the circle
            b[q] = hz; b[q + 1] = 0; b[q + 2] = hx; b[q + 3] = x;
            b[q + 4] = 0; b[q + 5] = 1; b[q + 6] = 0; b[q + 7] = l == 2 ? y + 1f : y;
            b[q + 8] = -hx; b[q + 9] = 0; b[q + 10] = hz; b[q + 11] = z;
            float walked = (float)Time * _speed[i]; // phase from distance walked: 1 cycle per 1.4 m
            b[q + 12] = 0; b[q + 13] = walked / 1.4f; b[q + 14] = 1.7f; b[q + 15] = U.Hf((ulong)i, 11);
        }
        for (int l = 0; l < 3; l++)
        {
            RS.MultimeshSetBuffer(_mm[l], new ReadOnlySpan<float>(_buf[l], 0, N * 16));
            RS.MultimeshSetVisibleInstances(_mm[l], CountPerLevel[l]);
        }
    }

    /// <summary>Humanoid of boxes; vertex animation texture of a walk cycle and an idle clip (RGBAF: position per vertex per frame).</summary>
    private static (ArrayMesh near, ArrayMesh mid, ImageTexture vat) BuildMeshes()
    {
        var parts = new (PrimitiveMesh m, Transform3D t, int bone)[]
        {
            (new BoxMesh { Size = new Vector3(0.4f, 0.6f, 0.22f) }, Meshes.At(0, 1.25f, 0), 0),     // torso
            (new BoxMesh { Size = new Vector3(0.22f, 0.24f, 0.22f) }, Meshes.At(0, 1.7f, 0), 0),    // head
            (new BoxMesh { Size = new Vector3(0.15f, 0.9f, 0.15f) }, Meshes.At(-0.11f, 0.47f, 0), 1), // left leg
            (new BoxMesh { Size = new Vector3(0.15f, 0.9f, 0.15f) }, Meshes.At(0.11f, 0.47f, 0), 2),  // right leg
            (new BoxMesh { Size = new Vector3(0.1f, 0.6f, 0.1f) }, Meshes.At(-0.27f, 1.22f, 0), 3),  // left arm
            (new BoxMesh { Size = new Vector3(0.1f, 0.6f, 0.1f) }, Meshes.At(0.27f, 1.22f, 0), 4),   // right arm
        };
        var near = Meshes.Merge(parts.Select(p => (p.m, p.t)), true);
        var verts = (Vector3[])near.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex];
        var bone = new int[verts.Length]; int vi = 0;
        foreach (var p in parts) { int c = ((Vector3[])p.m.GetMeshArrays()[(int)Mesh.ArrayType.Vertex]).Length; for (int k = 0; k < c; k++) bone[vi++] = p.bone; }
        // mid: torso + head + legs, same vertex ids (indices into the same texture)
        var arrN = near.SurfaceGetArrays(0); var idxAll = (int[])arrN[(int)Mesh.ArrayType.Index];
        var idxMid = new List<int>(); for (int t = 0; t < idxAll.Length; t += 3) if (bone[idxAll[t]] <= 2) { idxMid.Add(idxAll[t]); idxMid.Add(idxAll[t + 1]); idxMid.Add(idxAll[t + 2]); }
        var arrM = arrN.Duplicate(); arrM[(int)Mesh.ArrayType.Index] = idxMid.ToArray();
        var mid = new ArrayMesh(); mid.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrM);
        int w = verts.Length, h = Frames * 2; var data = new float[w * h * 4];
        Vector3 hip = new(0, 0.92f, 0), shoulder = new(0, 1.5f, 0);
        for (int clip = 0; clip < 2; clip++) for (int f = 0; f < Frames; f++)
        {
            float ph = f / (float)Frames * Mathf.Tau; float sw = clip == 0 ? Mathf.Sin(ph) : 0.05f * Mathf.Sin(ph); float bob = clip == 0 ? 0.04f * Mathf.Abs(Mathf.Cos(ph)) : 0.01f * Mathf.Sin(ph);
            for (int i = 0; i < w; i++)
            {
                var p = verts[i];
                switch (bone[i])
                {
                    case 1: p = hip + new Basis(Vector3.Right, 0.5f * sw) * (p - hip); break;
                    case 2: p = hip + new Basis(Vector3.Right, -0.5f * sw) * (p - hip); break;
                    case 3: p = shoulder + new Basis(Vector3.Right, -0.45f * sw) * (p - shoulder); break;
                    case 4: p = shoulder + new Basis(Vector3.Right, 0.45f * sw) * (p - shoulder); break;
                }
                p.Y += bob;
                int o = ((clip * Frames + f) * w + i) * 4; data[o] = p.X; data[o + 1] = p.Y; data[o + 2] = p.Z; data[o + 3] = 1;
            }
        }
        var bytes = new byte[data.Length * 4]; Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
        var vat = ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgbaf, bytes));
        return (near, mid, vat);
    }
}
