// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Diagnostics;
using Godot;
using Spike;
using TokisanGames;
using static SpikeGodot.Bench;

namespace SpikeGodot;

public readonly record struct Patch(int X, int Y, int W, int H);

/// <summary>Read-only view of the terrain heights kept by the simulation; the render side is behind this interface (ITerrainView in the ADR).</summary>
public interface ITerrainView
{
    string Name { get; }
    /// <summary>The simulation already changed Z; push the patches to render (data, mesh, collision). Adds stage times (ms) to the accumulators.</summary>
    int Apply(List<Patch> patches, double[] stageMs);
    string[] StageNames { get; }
}

public static class EditBench
{
    public static async Task Run(Node3D host)
    {
        var p = Params.Load(Arg("config", ProjectSettings.GlobalizePath("res://") + "../config/params.json"));
        float sizeM = (float)ArgD("size-km", 8) * 1000f, cell = (float)ArgD("cell", 1.5);
        string sys = Arg("system", "own");
        int patchCells = (int)ArgD("patch", 8), framesPer = (int)ArgD("frames", 60);
        int[] editsList = Arg("edits", "0,1,4,16,64").Split(',').Select(int.Parse).ToArray();
        var sw = Stopwatch.StartNew();
        var t = new Terrain(sizeM, cell, 1, p.valle, 0);
        Log($"edit terrain cells={(long)t.Nx * t.Ny:N0} gen_ms={F(sw.Elapsed.TotalMilliseconds, "0")} system={sys}");

        var cam = new Camera3D { Current = true, Far = 6000 }; host.AddChild(cam);
        host.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0) });
        int cx0 = t.Nx / 2, cy0 = (int)(t.CentreY[t.Nx / 2] / cell);
        Vector3 focus = new(cx0 * cell, t.Z[(long)cy0 * t.Nx + cx0], cy0 * cell);
        cam.Position = focus + new Vector3(0, 220, 260); cam.LookAt(focus);

        ITerrainView view = sys == "t3d" ? new T3dView(host, t, cam, cell) : new OwnView(host, t, cell, (int)ArgD("window", 15), cx0, cy0);
        Log($"edit view={view.Name} built_ms={F(sw.Elapsed.TotalMilliseconds, "0")}");
        await Frames(host, 20);

        var rng = new Rng(7);
        int winCells = (int)ArgD("window", 15) * 64;
        foreach (int edits in editsList)
        {
            var frameMs = new List<double>(); var stages = new double[view.StageNames.Length]; var perFrameView = new List<double>();
            int dirtyTotal = 0;
            for (int f = 0; f < framesPer; f++)
            {
                var fsw = Stopwatch.StartNew();
                var patches = new List<Patch>();
                for (int e = 0; e < edits; e++)
                {
                    int x = cx0 - winCells / 2 + 64 + (int)(rng.NextFloat() * (winCells - 128)), y = cy0 - winCells / 2 + 64 + (int)(rng.NextFloat() * (winCells - 128));
                    patches.Add(new Patch(x, y, patchCells, patchCells));
                    for (int yy = y; yy < y + patchCells; yy++) for (int xx = x; xx < x + patchCells; xx++) t.Z[(long)yy * t.Nx + xx] -= 0.05f; // simulation-side edit
                }
                var vsw = Stopwatch.StartNew();
                if (edits > 0) dirtyTotal += view.Apply(patches, stages);
                perFrameView.Add(vsw.Elapsed.TotalMilliseconds);
                await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
                frameMs.Add(fsw.Elapsed.TotalMilliseconds);
            }
            var s = frameMs.Skip(5).OrderBy(v => v).ToList();
            var pv = perFrameView.Skip(5).OrderBy(v => v).ToList();
            Log($"edit {view.Name} edits_per_frame={edits} patch={patchCells}x{patchCells}cells frame_ms_median={F(s[s.Count / 2], "0.00")} frame_ms_p95={F(s[(int)(s.Count * 0.95)], "0.00")} frame_ms_max={F(s[^1], "0.00")} apply_ms_median={F(pv[pv.Count / 2], "0.00")} apply_ms_max={F(pv[^1], "0.00")} dirty_chunks_per_frame={F(dirtyTotal / (double)framesPer, "0.0")} " + string.Join(' ', view.StageNames.Select((n, i) => $"{n}_ms_per_frame={F(stages[i] / framesPer, "0.000")}")));
            Array.Clear(stages);
            dirtyTotal = 0;
        }
        Log($"edit fps_monitor={Engine.GetFramesPerSecond()} objects_in_frame={Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame)} verts_in_frame={Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} static_mem_mb={Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576:0}");
        if (view is T3dView tv) { await Frames(host, 5); await tv.Verify(host); }
        (view as IDisposable)?.Dispose();
    }

    private static async Task Frames(Node host, int n) { for (int i = 0; i < n; i++) await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame); }
}

/// <summary>Own system: one ArrayMesh and one HeightMapShape3D per chunk of 64 cells; only the chunks of a window around the camera are instanced.</summary>
public sealed class OwnView : ITerrainView
{
    private const int CS = 64;
    private readonly Terrain _t; private readonly float _cell; private readonly Node3D _host;
    private readonly int _x0, _y0, _win; // window origin in chunks
    private readonly ArrayMesh?[] _meshes; private readonly HeightMapShape3D?[] _shapes;
    private readonly int[] _idx;
    public string Name => "own";
    public string[] StageNames => new[] { "mesh", "collision" };

    public OwnView(Node3D host, Terrain t, float cell, int window, int cx, int cy)
    {
        _t = t; _cell = cell; _host = host; _win = window;
        _x0 = cx / CS - window / 2; _y0 = cy / CS - window / 2;
        _meshes = new ArrayMesh?[window * window]; _shapes = new HeightMapShape3D?[window * window];
        var idx = new List<int>();
        for (int j = 0; j < CS; j++) for (int i = 0; i < CS; i++)
            { int a = j * (CS + 1) + i, b = a + 1, c = a + CS + 1, d = c + 1; idx.AddRange(new[] { a, c, b, b, c, d }); }
        _idx = idx.ToArray();
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.5f, 0.35f) };
        for (int wy = 0; wy < window; wy++) for (int wx = 0; wx < window; wx++)
        {
            int k = wy * window + wx;
            var mesh = new ArrayMesh(); _meshes[k] = mesh;
            var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = ChunkOrigin(wx, wy) };
            host.AddChild(mi);
            var body = new StaticBody3D { Position = ChunkOrigin(wx, wy) + new Vector3(CS * cell * 0.5f, 0, CS * cell * 0.5f), Scale = new Vector3(cell, 1, cell) };
            var shape = new HeightMapShape3D { MapWidth = CS + 1, MapDepth = CS + 1 }; _shapes[k] = shape;
            body.AddChild(new CollisionShape3D { Shape = shape }); host.AddChild(body);
            Rebuild(wx, wy, null);
        }
    }

    private Vector3 ChunkOrigin(int wx, int wy) => new((_x0 + wx) * CS * _cell, 0, (_y0 + wy) * CS * _cell);

    private float H(int x, int y) => _t.Z[(long)Math.Clamp(y, 0, _t.Ny - 1) * _t.Nx + Math.Clamp(x, 0, _t.Nx - 1)];

    private void Rebuild(int wx, int wy, double[]? stage)
    {
        int k = wy * _win + wx; int bx = (_x0 + wx) * CS, by = (_y0 + wy) * CS;
        var sw = Stopwatch.StartNew();
        var v = new Vector3[(CS + 1) * (CS + 1)]; var n = new Vector3[v.Length]; var hm = new float[v.Length];
        for (int j = 0; j <= CS; j++) for (int i = 0; i <= CS; i++)
        {
            int x = bx + i, y = by + j; float h = H(x, y); int q = j * (CS + 1) + i;
            v[q] = new Vector3(i * _cell, h, j * _cell); hm[q] = h;
            n[q] = new Vector3(H(x - 1, y) - H(x + 1, y), 2f * _cell, H(x, y - 1) - H(x, y + 1)).Normalized();
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Index] = _idx;
        var mesh = _meshes[k]!; mesh.ClearSurfaces(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        double tm = sw.Elapsed.TotalMilliseconds; sw.Restart();
        _shapes[k]!.MapData = hm;
        double tc = sw.Elapsed.TotalMilliseconds;
        if (stage != null) { stage[0] += tm; stage[1] += tc; }
    }

    public int Apply(List<Patch> patches, double[] stage)
    {
        var dirty = new HashSet<(int, int)>();
        foreach (var p in patches)
            for (int cy = (p.Y - 1) / CS; cy <= (p.Y + p.H + 1) / CS; cy++) for (int cx = (p.X - 1) / CS; cx <= (p.X + p.W + 1) / CS; cx++)
            { int wx = cx - _x0, wy = cy - _y0; if (wx >= 0 && wy >= 0 && wx < _win && wy < _win) dirty.Add((wx, wy)); }
        foreach (var (wx, wy) in dirty) Rebuild(wx, wy, stage);
        return dirty.Count;
    }
}

/// <summary>Terrain3D 1.1.0 behind the same interface: regions of 1024 px (the largest), SetHeight per pixel, UpdateMaps.</summary>
public sealed class T3dView : ITerrainView
{
    private readonly Terrain3D _t3d; private readonly Terrain _t; private readonly float _cell;
    public string Name => "t3d";
    public string[] StageNames => new[] { "set_height", "update_maps" };

    public T3dView(Node3D host, Terrain t, Camera3D cam, float cell)
    {
        _t = t; _cell = cell;
        var sw = Stopwatch.StartNew();
        _t3d = Terrain3D.Instantiate();
        _t3d.VertexSpacing = cell;
        host.AddChild(_t3d);
        _t3d.RegionSize = Terrain3D.RegionSizeEnum.Size1024; // set after entering the tree: before it the value was ignored (stayed 256)
        _t3d.VertexSpacing = cell;
        _t3d.SetCamera(cam);
        _t3d.CollisionMode = Terrain3DCollision.CollisionMode.DynamicGame;
        var data = _t3d.Data;
        int rs = 1024; int regionsX = (t.Nx + rs - 1) / rs, regionsY = (t.Ny + rs - 1) / rs;
        for (int ry = 0; ry < regionsY; ry++) for (int rx = 0; rx < regionsX; rx++)
        {
            var img = Image.CreateEmpty(rs, rs, false, Image.Format.Rf);
            var bytes = new byte[rs * rs * 4]; var row = new float[rs];
            for (int y = 0; y < rs; y++)
            {
                for (int x = 0; x < rs; x++) { int gx = Math.Min(rx * rs + x, t.Nx - 1), gy = Math.Min(ry * rs + y, t.Ny - 1); row[x] = t.Z[(long)gy * t.Nx + gx]; }
                Buffer.BlockCopy(row, 0, bytes, y * rs * 4, rs * 4);
            }
            img.SetData(rs, rs, false, Image.Format.Rf, bytes);
            var region = Terrain3DRegion.Instantiate(); region.Location = new Vector2I(rx, ry); region.SetMap(Terrain3DRegion.MapType.Height, img);
            var err = data.AddRegion(region, rx == regionsX - 1 && ry == regionsY - 1);
            if (err != Error.Ok) Log($"t3d AddRegion({rx},{ry}) error={err}");
        }
        Log($"t3d region_size={_t3d.RegionSize} spacing={_t3d.VertexSpacing} regions_in_data={data.GetRegionCount()} has_region_at_870_1602={data.HasRegionp(new Vector3(870, 0, 1602))} map_loc_of_pos={data.GetRegionLocation(new Vector3(870, 0, 1602))}");
        Log($"t3d regions={regionsX * regionsY} setup_ms={F(sw.Elapsed.TotalMilliseconds, "0")} version=1.1.0-stable");
    }

    public int Apply(List<Patch> patches, double[] stage)
    {
        var data = _t3d.Data; var sw = Stopwatch.StartNew();
        foreach (var p in patches) for (int y = p.Y; y < p.Y + p.H; y++) for (int x = p.X; x < p.X + p.W; x++)
            data.SetHeight(new Vector3(x * _cell, 0, y * _cell), _t.Z[(long)y * _t.Nx + x]);
        stage[0] += sw.Elapsed.TotalMilliseconds; sw.Restart();
        data.UpdateMaps(Terrain3DRegion.MapType.Height, Arg("t3dall", "0") == "1", false);
        stage[1] += sw.Elapsed.TotalMilliseconds;
        _last = patches[^1];
        return patches.Count;
    }

    private Patch _last;

    /// <summary>Checks that the edit reached the data and the physics collision (what a ray sees must match the simulation height).</summary>
    public async Task Verify(Node3D host)
    {
        var data = _t3d.Data; var p = _last;
        var pos = new Vector3(p.X * _cell, 0, p.Y * _cell);
        // Dynamic collision only exists near its target: move the target onto the edited spot, wait, then edit again and look at the ray.
        var marker = new Node3D { Position = pos }; host.AddChild(marker); _t3d.CollisionTarget = marker;
        for (int i = 0; i < 20; i++) await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        double before = Ray(host, pos);
        for (int y = p.Y; y < p.Y + p.H; y++) for (int x = p.X; x < p.X + p.W; x++) { _t.Z[(long)y * _t.Nx + x] -= 1.0f; data.SetHeight(new Vector3(x * _cell, 0, y * _cell), _t.Z[(long)y * _t.Nx + x]); }
        var sw = Stopwatch.StartNew(); data.UpdateMaps(Terrain3DRegion.MapType.Height, false, false); double msUpd = sw.Elapsed.TotalMilliseconds;
        int framesToSee = -1; double expected = _t.Z[(long)p.Y * _t.Nx + p.X], after = before;
        for (int i = 1; i <= 30; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            after = Ray(host, pos); if (Math.Abs(after - expected) < 0.02) { framesToSee = i; break; }
        }
        double msCol = 0; double afterCol = after;
        if (framesToSee < 0)
        {
            var sc = Stopwatch.StartNew(); _t3d.Collision.Update(default, true); msCol = sc.Elapsed.TotalMilliseconds;
            for (int i = 1; i <= 10; i++) { await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame); afterCol = Ray(host, pos); if (Math.Abs(afterCol - expected) < 0.02) break; }
            Log($"t3d verify_after_collision_update(rebuild) ms={F(msCol, "0.00")} collision_ray={F(afterCol, "0.000")} ok={Math.Abs(afterCol - expected) < 0.02}");
        }
        Log($"t3d verify expected_z={F(expected, "0.000")} data_height={F(data.GetHeight(pos), "0.000")} collision_ray_before={F(before, "0.000")} collision_ray_after={F(after, "0.000")} physics_frames_until_collision_updated={framesToSee} (-1 = not updated within 30) update_maps_ms={F(msUpd, "0.00")}");
    }

    private static double Ray(Node3D host, Vector3 pos)
    {
        var hit = host.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(pos + Vector3.Up * 500f, pos + Vector3.Down * 500f));
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y : double.NaN;
    }
}
