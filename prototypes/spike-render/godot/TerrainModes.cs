// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Diagnostics;
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

public static class Views
{
    public static readonly string[] All = { "cerca", "media", "lejos" };
    /// <summary>Views fixed before measuring: near 60 m / 20°, mid 1000 m / 15°, far distancia_max_m / 30° (F7). distancia_max_m = 6369 m per 4 km.</summary>
    public static void Set(Rig rig, Valley v, string view, Vector3? pivot = null)
    {
        var p = pivot ?? v.Centre;
        switch (view)
        {
            case "cerca": rig.Pose(p, 60, 20); break;
            case "media": rig.Pose(p, 1000, 15); break;
            case "lejos": rig.Pose(p, 6369f * v.SizeM / 4000f, 30); break;
            default: throw new ArgumentException(view);
        }
    }
    public static Valley MakeValley() { var sw = Stopwatch.StartNew(); var v = new Valley((float)U.D("size-km", 4) * 1000f, U.I("seed", 1)); U.Log($"valley size_m={v.SizeM} cells={(long)v.N * v.N} gen_ms={U.F(sw.Elapsed.TotalMilliseconds, "0")}"); return v; }
}

public static class TerrainModes
{
    // ---------- T1: edit visible in the frame of the upload ----------
    public static async Task T1(Rig rig)
    {
        var v = Views.MakeValley();
        var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        int cx = v.N / 2 / 16, cy = v.N / 2 / 16;
        var pivot = new Vector3((cx * 16 + 8) * Valley.Cell, v.At(cx * 16 + 8, cy * 16 + 8), (cy * 16 + 8) * Valley.Cell);
        rig.Pose(pivot, 150, 40);
        rig.Sun.ShadowEnabled = false;
        await rig.Frames(90);
        var rect = ScreenRect(rig, pivot, 16f);
        U.Log($"t1 chunk=({cx},{cy}) screen_rect={rect}");
        foreach (string route in new[] { "control", "blit", "api-sin-marcar", "api" })
        {
            int ccx = route == "api" ? cx + 6 : route == "api-sin-marcar" ? cx + 3 : cx, ccy = cy; // each route edits its own chunk
            if (route.StartsWith("api")) { pivot = new Vector3((ccx * 16 + 8) * Valley.Cell, v.At(ccx * 16 + 8, ccy * 16 + 8), (ccy * 16 + 8) * Valley.Cell); rig.Pose(pivot, 150, 40); await rig.Frames(30); rect = ScreenRect(rig, pivot, 16f); }
            await rig.PostDraw();
            var before = rig.Grab();
            await rig.Host.ToSignal(rig.Host.GetTree(), SceneTree.SignalName.ProcessFrame);
            ulong frameOfUpload = Engine.GetProcessFrames();
            if (route != "control")
            {
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) v.H[(ccy * 16 + y) * v.N + ccx * 16 + x] -= 100000; // -10 m
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) v.Surface[(ccy * 16 + y) * v.N + ccx * 16 + x] = 3;
                t.MarkEditedAfterApi = route == "api";
                if (route == "blit") t.UploadChunkBlit(ccx, ccy); else t.UploadChunkApi(ccx, ccy);
                t.Commit();
            }
            var diffs = new List<string>();
            int firstFrame = -1;
            for (int k = 0; k < 4; k++)
            {
                await rig.PostDraw();
                var img = rig.Grab();
                double d = MeanDiff(before, img, rect);
                diffs.Add(U.F(d, "0.0"));
                if (firstFrame < 0 && d > 8) firstFrame = k;
                if (k == 0) { rig.Save(before, $"t1-{route}-antes.png"); rig.Save(img, $"t1-{route}-fotograma-de-la-subida.png"); }
                if (k < 3) await rig.Host.ToSignal(rig.Host.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            U.Log($"RESULT t1 route={route} upload_process_frame={frameOfUpload} mean_abs_diff_in_rect_per_frame=[{string.Join(',', diffs)}] first_changed_frame_offset={firstFrame} (0 = the frame of the upload; -1 = never; threshold 8/255)");
            await rig.Frames(10);
        }
    }

    public static Rect2I ScreenRect(Rig rig, Vector3 c, float half)
    {
        var pts = new[] { new Vector3(-half, 0, -half), new Vector3(half, 0, -half), new Vector3(-half, 0, half), new Vector3(half, 0, half), new Vector3(-half, -10, -half), new Vector3(half, -10, half) }
            .Select(o => rig.Cam.UnprojectPosition(c + o)).ToArray();
        int x0 = (int)pts.Min(p => p.X), x1 = (int)pts.Max(p => p.X), y0 = (int)pts.Min(p => p.Y), y1 = (int)pts.Max(p => p.Y);
        var sz = rig.Vp.Size; x0 = Math.Clamp(x0, 0, sz.X - 1); x1 = Math.Clamp(x1, 0, sz.X - 1); y0 = Math.Clamp(y0, 0, sz.Y - 1); y1 = Math.Clamp(y1, 0, sz.Y - 1);
        return new Rect2I(x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0));
    }

    public static double MeanDiff(Image a, Image b, Rect2I r)
    {
        double s = 0; long n = 0;
        for (int y = r.Position.Y; y < r.End.Y; y += 2) for (int x = r.Position.X; x < r.End.X; x += 2)
        {
            var p = a.GetPixel(x, y); var q = b.GetPixel(x, y);
            s += (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B)) / 3.0 * 255; n++;
        }
        return n == 0 ? 0 : s / n;
    }

    // ---------- T2: upload cost per chunk ----------
    public static async Task T2(Rig rig)
    {
        var v = Views.MakeValley();
        var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        Views.Set(rig, v, "media");
        await rig.Frames(60);
        int cN = v.N / 16; int half = 1024 / 16; // chunks per region side
        foreach (string route in new[] { "blit", "api" })
        foreach (string layout in new[] { "one-region", "four-regions" })
        foreach (int n in new[] { 1, 2, 4, 8, 16, 32 })
        {
            int frame = 0;
            rig.Ticks.Clear();
            rig.Ticks.Add(_ =>
            {
                frame++;
                for (int i = 0; i < n; i++)
                {
                    int k = frame * n + i;
                    int cx, cy;
                    if (layout == "one-region") { cx = 8 + (k * 7) % (half - 16); cy = 8 + (k * 13 / 7) % (half - 16); }
                    else { int reg = i % 4; cx = (reg % 2) * half + 8 + (k * 7) % (half - 16); cy = (reg / 2) * half + 8 + (k * 3) % (half - 16); }
                    int sgn = (frame & 1) == 0 ? 1 : -1;
                    for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) v.H[(cy * 16 + y) * v.N + cx * 16 + x] += sgn * 500;
                    if (route == "blit") t.UploadChunkBlit(cx, cy); else t.UploadChunkApi(cx, cy);
                }
                t.Commit();
            });
            await rig.Measure($"t2 route={route} layout={layout} chunks_per_frame={n}", frames: 200, warm: 30);
        }
        rig.Ticks.Clear();
        // Commit alone (no chunk written): fixed part of the cost.
        rig.Ticks.Add(_ => { foreach (var r in t.Regions.Take(1)) r.Edited = true; t.Commit(); });
        await rig.Measure("t2 commit-only one-region", frames: 200, warm: 30);
        rig.Ticks.Clear();
    }

    // ---------- T3: GPU of the terrain far away ----------
    public static async Task T3(Rig rig)
    {
        var v = Views.MakeValley();
        var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        var roads = new Roads(v.SizeM, U.D("road-km", 50) * v.SizeM / 4000f, 5); roads.Build(); roads.Bind(t, true);
        rig.Fog(true);
        string sz = $"{v.SizeM / 1000:0}km";
        foreach (string view in Views.All)
        {
            Views.Set(rig, v, view);
            t.T.Visible = true; var on = await rig.Measure($"t3 {sz} view={view} terrain=on");
            if (view == "lejos") await rig.Capture($"t3-{sz}-lejos-costuras.png");
            t.T.Visible = false; var off = await rig.Measure($"t3 {sz} view={view} terrain=off");
            U.Log($"RESULT t3 {sz} view={view} terrain_gpu_ms={U.F(on.GpuMed - off.GpuMed)} terrain_prims={on.Passes[^1].Prims - off.Passes[^1].Prims:0}");
        }
        // Seams close up at a LOD transition, grazing view.
        t.T.Visible = true;
        rig.Pose(v.Centre, 300, 8); await rig.Capture($"t3-{sz}-rasante-costuras.png");
        rig.Ticks.Clear();
    }

    // ---------- T4: Terrain3D shader reading our road distance field ----------
    public static async Task T4(Rig rig)
    {
        var v = Views.MakeValley();
        long texBefore = (long)RS.GetRenderingInfo(RS.RenderingInfo.TextureMemUsed);
        var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        await rig.Frames(10);
        long texTerrain = (long)RS.GetRenderingInfo(RS.RenderingInfo.TextureMemUsed);
        var roads = new Roads(v.SizeM, U.D("road-km", 50), 5);
        roads.Build();
        roads.Bind(t, true);
        await rig.Frames(10);
        long texRoads = (long)RS.GetRenderingInfo(RS.RenderingInfo.TextureMemUsed);
        var (naive, fast, mism) = roads.CompareTileGen(200);
        U.Log($"RESULT t4 tile_generation naive_ms_per_tile={U.F(naive)} optimised_ms_per_tile={U.F(fast)} texels_differing_by_more_than_1={mism} (200 tiles)");
        U.Log($"RESULT t4 memory terrain_texture_mb={U.F((texTerrain - texBefore) / 1048576.0, "0.0")} road_texture_mb={U.F((texRoads - texTerrain) / 1048576.0, "0.0")} (atlas with mips + index) tiles={roads.TileCount} ms_per_tile={U.F(roads.MsPerTile)}");
        // (a) functional check: top-down over a road mid-segment, centre pixel with roads on vs off.
        int seg = roads.Segs.Count / 3; var p2 = roads.SomePoint(seg);
        var pivot = new Vector3(p2.X, v.Sample(p2.X, p2.Y), p2.Y);
        rig.Pose(pivot, 40, 89.5f);
        await rig.Frames(20); await rig.PostDraw();
        var onImg = rig.Grab(); rig.Save(onImg, "t4-camino-cenital-con.png");
        t.Param("road_enabled", false); await rig.Frames(5); await rig.PostDraw();
        var offImg = rig.Grab(); rig.Save(offImg, "t4-camino-cenital-sin.png");
        t.Param("road_enabled", true);
        var c = new Vector2I(rig.Vp.Size.X / 2, rig.Vp.Size.Y / 2);
        Color a = onImg.GetPixelv(c), b = offImg.GetPixelv(c);
        U.Log($"RESULT t4 functional centre_pixel_on={a.ToHtml(false)} off={b.ToHtml(false)} differs={(Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B)) * 255 > 20}");
        rig.Pose(pivot, 120, 35); await rig.Capture("t4-camino-oblicuo.png");
        // (c) GPU cost: roads on vs off at the three views (near view over a road).
        rig.Fog(true);
        foreach (string view in Views.All)
        {
            Views.Set(rig, v, view, view == "cerca" ? pivot : null);
            t.Param("road_enabled", true); var on = await rig.Measure($"t4 view={view} roads=on");
            t.Param("road_enabled", false); var off = await rig.Measure($"t4 view={view} roads=off");
            U.Log($"RESULT t4 view={view} road_gpu_ms={U.F(on.GpuMed - off.GpuMed)} terrain_with_roads_gpu_ms={U.F(on.GpuMed)}");
        }
        t.Param("road_enabled", true);
        Views.Set(rig, v, "media"); await rig.Capture("t4-caminos-media.png");
    }

    // ---------- T5: ghost of the worst plan (1 km, 40 nodes) ----------
    public static async Task T5(Rig rig)
    {
        var v = Views.MakeValley();
        var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        var ghost = new Ghost(rig.Vp, v);
        var c = v.Centre;
        rig.Pose(c + new Vector3(500, 0, 0), 700, 35);
        await rig.Frames(30);
        foreach (string route in new[] { "rebuild", "update-region" })
        {
            ghost.Route = route;
            rig.Ticks.Clear(); rig.Ticks.Add(_ => ghost.Rebuild(Engine.GetProcessFrames()));
            var on = await rig.Measure($"t5 ghost route={route}");
            U.Log($"RESULT t5 route={route} cpu_own_med={U.F(on.OwnMed)} cpu_own_p99={U.F(on.OwnP99)} vertices={ghost.Vertices} triangles={ghost.Triangles}");
        }
        rig.Ticks.Clear();
        ghost.Visible(true); var g1 = await rig.Measure("t5 ghost visible");
        await rig.Capture("t5-fantasma.png");
        ghost.Visible(false); var g0 = await rig.Measure("t5 ghost hidden");
        U.Log($"RESULT t5 ghost_gpu_ms={U.F(g1.GpuMed - g0.GpuMed)}");
    }

    // ---------- T6 + T7: build from the full snapshot, memory ----------
    public static async Task T6(Rig rig)
    {
        double vidBefore = RS.GetRenderingInfo(RS.RenderingInfo.VideoMemUsed), texBefore = RS.GetRenderingInfo(RS.RenderingInfo.TextureMemUsed), statBefore = Performance.GetMonitor(Performance.Monitor.MemoryStatic);
        var v = Views.MakeValley();
        Views.Set(rig, v, "lejos");
        var sw = Stopwatch.StartNew();
        var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        await rig.PostDraw();
        double first = sw.Elapsed.TotalMilliseconds;
        await rig.Frames(30);
        double vid = RS.GetRenderingInfo(RS.RenderingInfo.VideoMemUsed), tex = RS.GetRenderingInfo(RS.RenderingInfo.TextureMemUsed), stat = Performance.GetMonitor(Performance.Monitor.MemoryStatic);
        U.Log($"RESULT t6 size_m={v.SizeM} build_to_first_frame_s={U.F(first / 1000)} convert_ms={U.F(t.ConvertMs, "0")} add_regions_and_update_ms={U.F(t.AddRegionsMs, "0")}");
        U.Log($"RESULT t7 size_m={v.SizeM} video_mem_mb={U.F((vid - vidBefore) / 1048576, "0")} texture_mem_mb={U.F((tex - texBefore) / 1048576, "0")} static_mem_mb={U.F((stat - statBefore) / 1048576, "0")} (static includes the replica arrays: {U.F((long)v.N * v.N * 6 / 1048576.0, "0")} MB)");
        await rig.Capture($"t6-{v.SizeM / 1000:0}km-lejos.png");
    }

    // ---------- T9: terrain degradation ----------
    public static async Task T9(Rig rig)
    {
        var v = Views.MakeValley();
        var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        var roads = new Roads(v.SizeM, 50, 5); roads.Build(); roads.Bind(t, true);
        rig.Fog(true);
        var configs = new (string name, int size, int lods, float roadDist)[] { ("normal", 48, 7, 600), ("size32", 32, 7, 600), ("size24", 24, 7, 300), ("size32-road300", 32, 7, 300), ("lods6-size32", 32, 6, 300) };
        foreach (string view in new[] { "media", "lejos" })
        {
            Views.Set(rig, v, view);
            double baseGpu = 0;
            foreach (var cfg in configs)
            {
                t.T.MeshSize = cfg.size; t.T.MeshLods = cfg.lods; t.Param("road_detail_dist", cfg.roadDist);
                await rig.Frames(5);
                var s = await rig.Measure($"t9 view={view} cfg={cfg.name} mesh_size_read={t.T.MeshSize} mesh_lods_read={t.T.MeshLods}");
                if (cfg.name == "normal") baseGpu = s.GpuMed;
                U.Log($"RESULT t9 view={view} cfg={cfg.name} gpu={U.F(s.GpuMed)} saving_ms={U.F(baseGpu - s.GpuMed)} prims={s.Passes[^1].Prims:0}");
                if (cfg.name is "normal" or "size24" or "size32-road300") await rig.Capture($"t9-{view}-{cfg.name}.png");
            }
        }
    }
}

/// <summary>Dynamic ghost mesh (ADR-0017 D9): pieces in mm (long), converted to float relative to a local origin, height from the replica sampler.</summary>
public sealed class Ghost
{
    private readonly Valley _v; private readonly ArrayMesh _mesh = new(); private readonly MeshInstance3D _mi;
    private readonly long[] _nx = new long[40], _nz = new long[40];
    public string Route = "rebuild"; public int Vertices, Triangles;
    private readonly List<Vector3>[] _verts = Enumerable.Range(0, 4).Select(_ => new List<Vector3>()).ToArray();
    private readonly List<int>[] _idx = Enumerable.Range(0, 4).Select(_ => new List<int>()).ToArray();
    private bool _built;
    private readonly Vector3 _origin;

    public Ghost(Node parent, Valley v)
    {
        _v = v; var c = v.Centre; _origin = new Vector3(c.X, 0, c.Z);
        double hd = 0; double x = c.X * 1000, z = c.Z * 1000;
        for (int i = 0; i < 40; i++) { _nx[i] = (long)x; _nz[i] = (long)z; hd += (U.Hf((ulong)i, 9) - 0.5) * 0.6; x += Math.Cos(hd) * 25641; z += Math.Sin(hd) * 25641; } // 39 x 25.64 m = 1 km
        _mi = new MeshInstance3D { Mesh = _mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = _origin };
        parent.AddChild(_mi);
    }
    public void Visible(bool on) => _mi.Visible = on;

    public void Rebuild(ulong version)
    {
        long jitter = (long)(version % 7) * 10; // plan changes every frame (worst case)
        foreach (var l in _verts) l.Clear(); foreach (var l in _idx) l.Clear();
        float hw = 2f;
        for (int s = 0; s < 39; s++)
        {
            int cls = s % 4; var vs = _verts[cls]; var ix = _idx[cls];
            var a = new Vector2((float)((_nx[s] - (long)(_origin.X * 1000)) * 0.001), (float)((_nz[s] + jitter - (long)(_origin.Z * 1000)) * 0.001));
            var b = new Vector2((float)((_nx[s + 1] - (long)(_origin.X * 1000)) * 0.001), (float)((_nz[s + 1] + jitter - (long)(_origin.Z * 1000)) * 0.001));
            var dir = (b - a).Normalized(); var nrm = new Vector2(-dir.Y, dir.X);
            int steps = (int)Math.Ceiling((b - a).Length() / 2f);
            int baseV = vs.Count;
            for (int k = 0; k <= steps; k++)
            {
                var p = a.Lerp(b, k / (float)steps);
                for (int j = -1; j <= 1; j++) { var q = p + nrm * hw * j; vs.Add(new Vector3(q.X, _v.Sample(q.X + _origin.X, q.Y + _origin.Z) + 0.15f, q.Y)); }
            }
            for (int k = 0; k < steps; k++) for (int j = 0; j < 2; j++)
            {
                int i0 = baseV + k * 3 + j, i1 = i0 + 1, i2 = i0 + 3, i3 = i0 + 4;
                ix.Add(i0); ix.Add(i2); ix.Add(i1); ix.Add(i1); ix.Add(i2); ix.Add(i3);
            }
            // join: a fan of 8 triangles at node s+1
            int centre = vs.Count; vs.Add(new Vector3(b.X, _v.Sample(b.X + _origin.X, b.Y + _origin.Z) + 0.16f, b.Y));
            for (int k = 0; k < 8; k++) { float ang = k * Mathf.Tau / 8; var q = b + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * hw; vs.Add(new Vector3(q.X, _v.Sample(q.X + _origin.X, q.Y + _origin.Z) + 0.16f, q.Y)); }
            for (int k = 0; k < 8; k++) { ix.Add(centre); ix.Add(centre + 1 + (k + 1) % 8); ix.Add(centre + 1 + k); }
        }
        Vertices = _verts.Sum(l => l.Count); Triangles = _idx.Sum(l => l.Count) / 3;
        if (Route == "update-region" && _built)
        {
            for (int c = 0; c < 4; c++)
            {
                var arr = _verts[c].ToArray(); var bytes = new byte[arr.Length * 12];
                System.Runtime.InteropServices.MemoryMarshal.AsBytes(arr.AsSpan()).CopyTo(bytes);
                _mesh.SurfaceUpdateVertexRegion(c, 0, bytes);
            }
            return;
        }
        _mesh.ClearSurfaces();
        for (int c = 0; c < 4; c++)
        {
            var arrs = new Godot.Collections.Array(); arrs.Resize((int)Mesh.ArrayType.Max);
            arrs[(int)Mesh.ArrayType.Vertex] = _verts[c].ToArray(); arrs[(int)Mesh.ArrayType.Index] = _idx[c].ToArray();
            _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrs, null, null, Mesh.ArrayFormat.FlagUseDynamicUpdate);
            _mesh.SurfaceSetMaterial(c, Marks.Unshaded(new Color(c == 2 ? 0.9f : 0.2f, c == 0 ? 0.9f : 0.5f, c == 1 ? 0.9f : 0.3f, 0.7f), true));
        }
        _built = true;
    }
}
