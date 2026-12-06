// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Diagnostics;
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

public static class InstanceModes
{
    private static (Valley v, T3dTerrain t) Scene(Rig rig)
    {
        var v = Views.MakeValley(); var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        rig.Fog(true); rig.Sun.ShadowEnabled = false;
        return (v, t);
    }

    // ---------- I1: plants per block ----------
    public static async Task I1(Rig rig)
    {
        var (v, _) = Scene(rig);
        var baseGpu = new Dictionary<string, Summary>();
        foreach (string view in Views.All) { Views.Set(rig, v, view); baseGpu[view] = await rig.Measure($"i1 base (terrain only) view={view}"); }
        int[] counts = U.S("counts", "100000,1000000").Split(',').Select(int.Parse).ToArray();
        float[] blocks = U.S("blocks", "32,64,128").Split(',').Select(float.Parse).ToArray();
        foreach (int n in counts) foreach (float b in blocks)
        {
            var f = new PlantField(rig, v, n, b);
            foreach (string view in Views.All)
            {
                Views.Set(rig, v, view);
                var s = await rig.Measure($"i1 plants={n} block={b} view={view}");
                U.Log($"RESULT i1 plants={n} block_m={b} view={view} plants_gpu_ms={U.F(s.GpuMed - baseGpu[view].GpuMed)} plants_gpu_p99_total={U.F(s.GpuP99)} engine_cpu_ms={U.F(s.EngMed)} engine_cpu_extra_ms={U.F(s.EngMed - baseGpu[view].EngMed)} engine_cpu_p99={U.F(s.EngP99)} draws={s.Passes[^1].Draws:0} prims={s.Passes[^1].Prims:0} create_ms={U.F(f.CreateMs, "0")}");
                if (n == 100000 && b == 64) await rig.Capture($"i1-1e5-64m-{view}.png");
            }
            f.Free(); await rig.Frames(5);
        }
    }

    // ---------- I2: rebuild one block ----------
    public static async Task I2(Rig rig)
    {
        var (v, _) = Scene(rig);
        foreach (int n in new[] { 100000, 1000000 })
        {
            var f = new PlantField(rig, v, n, 64);
            Views.Set(rig, v, "media"); await rig.Frames(30);
            var times = new List<double>(); var sw = new Stopwatch();
            for (int rep = 0; rep < 3; rep++)
                for (int b = 0; b < f.Blocks; b += 7) { sw.Restart(); f.RebuildBlock(b); times.Add(sw.Elapsed.TotalMilliseconds * 1000); }
            double med = U.Med(times), p99 = U.P99(times);
            U.Log($"RESULT i2 plants={n} block_m=64 plants_per_block_mean={U.F(n / (double)f.Blocks, "0")} rebuild_us_med={U.F(med, "0.0")} rebuild_us_p99={U.F(p99, "0.0")} blocks_per_ms_med={U.F(1000 / med, "0.0")} blocks_per_ms_p99={U.F(1000 / p99, "0.0")} samples={times.Count}");
            // the same inside frames: 2 blocks per frame (provisional cap)
            int next = 0; rig.Ticks.Clear(); rig.Ticks.Add(_ => { for (int k = 0; k < 2; k++) { f.RebuildBlock(next); next = (next + 13) % f.Blocks; } });
            await rig.Measure($"i2 plants={n} 2-blocks-per-frame", frames: 200, warm: 30);
            rig.Ticks.Clear(); f.Free(); await rig.Frames(5);
        }
    }

    // ---------- I3: nodes vs RenderingServer ----------
    public static async Task I3(Rig rig)
    {
        var (v, _) = Scene(rig);
        foreach (int n in new[] { 100000, 1000000 })
        foreach (bool nodes in new[] { false, true })
        {
            var sw = Stopwatch.StartNew();
            var f = new PlantField(rig, v, n, 64, nodes);
            double build = sw.Elapsed.TotalMilliseconds;
            foreach (string view in new[] { "media", "lejos" })
            {
                Views.Set(rig, v, view);
                var s = await rig.Measure($"i3 plants={n} nodes={nodes} view={view}");
                U.Log($"RESULT i3 plants={n} nodes={nodes} view={view} build_ms={U.F(build, "0")} gpu={U.F(s.GpuMed)} engine_cpu_med={U.F(s.EngMed)} engine_cpu_p99={U.F(s.EngP99)} wall_med={U.F(s.WallMed)}");
            }
            f.Free(); await rig.Frames(10);
        }
    }

    // ---------- I4: automatic mesh LOD inside a MultiMesh ----------
    public static async Task I4(Rig rig)
    {
        var (v, _) = Scene(rig);
        var sphere = new SphereMesh { Radius = 2, Height = 4, RadialSegments = 96, Rings = 48 };
        var im = new ImporterMesh();
        im.AddSurface(Mesh.PrimitiveType.Triangles, sphere.GetMeshArrays());
        im.GenerateLods(25, 60, new Godot.Collections.Array());
        var lodMesh = im.GetMesh();
        lodMesh.SurfaceSetMaterial(0, new StandardMaterial3D { AlbedoColor = new Color(0.6f, 0.3f, 0.3f) });
        U.Log($"i4 sphere_tris={Meshes.Tris(sphere)} lods={im.GetSurfaceLodCount(0)}");
        var c = v.Centre + new Vector3(0, 10, 0);
        // single MeshInstance3D
        var mi = new MeshInstance3D { Mesh = lodMesh, Position = c }; rig.Vp.AddChild(mi);
        foreach (float d in new[] { 15f, 300f, 2000f }) { rig.Pose(c, d, 20); var s = await rig.Measure($"i4 single dist={d}", frames: 60, passes: 1, warm: 20); U.Log($"RESULT i4 single dist={d} prims={s.Passes[^1].Prims:0}"); }
        mi.Visible = false;
        // MultiMesh of 400 instances in a 20 m patch
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = lodMesh, InstanceCount = 400 };
        for (int i = 0; i < 400; i++) mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3((i % 20) * 1.0f - 10, 0, (i / 20) * 1.0f - 10)));
        var mmi = new MultiMeshInstance3D { Multimesh = mm, Position = c }; rig.Vp.AddChild(mmi);
        foreach (float d in new[] { 15f, 300f, 2000f }) { rig.Pose(c, d, 20); var s = await rig.Measure($"i4 multimesh dist={d}", frames: 60, passes: 1, warm: 20); U.Log($"RESULT i4 multimesh400 dist={d} prims={s.Passes[^1].Prims:0} prims_per_instance={s.Passes[^1].Prims / 400:0}"); }
    }

    // ---------- I5: 5,000 icons and the contour of a 1 km² island ----------
    public static async Task I5(Rig rig)
    {
        var (v, _) = Scene(rig);
        var icons = new Icons(rig, v, 5000, 77, new Color(1, 0.8f, 0.1f));
        var ov = new Overlay(rig, v);
        var (isl, chunks) = ov.Island(v.Centre);
        ov.SetIndex(isl, v.N, 1, false);
        foreach (string view in new[] { "media", "lejos" })
        {
            Views.Set(rig, v, view);
            int q = view == "lejos" ? 4 : 16; ov.Show(chunks, q);
            icons.SetVisible(false); ov.SetVisible(false); var b = await rig.Measure($"i5 base view={view}");
            icons.SetVisible(true); var i = await rig.Measure($"i5 icons view={view}");
            icons.SetVisible(false); ov.SetVisible(true); var o = await rig.Measure($"i5 contour view={view} chunks={ov.Chunks} grid={q}");
            icons.SetVisible(true); var both = await rig.Measure($"i5 both view={view}");
            await rig.Capture($"i5-iconos-contorno-{view}.png");
            U.Log($"RESULT i5 view={view} icons_gpu_ms={U.F(i.GpuMed - b.GpuMed)} contour_gpu_ms={U.F(o.GpuMed - b.GpuMed)} both_gpu_ms={U.F(both.GpuMed - b.GpuMed)} contour_chunks={ov.Chunks} grid={q}");
        }
    }

    // ---------- I6: layer fill on the whole map, change of grouping level ----------
    public static async Task I6(Rig rig)
    {
        var (v, _) = Scene(rig);
        var ov = new Overlay(rig, v);
        var classes = ov.Classes();
        int[] order = { 2, 1, 0, 3, 4, 5, 6, 7 };
        Views.Set(rig, v, "lejos");
        ov.Show(Overlay.AllChunks(v), 4);
        ov.SetIndex(classes, v.N, 1, true);
        ov.SetVisible(false); var b = await rig.Measure("i6 base lejos");
        foreach (int k in new[] { 1, 2, 4, 8 })
        {
            var sw = Stopwatch.StartNew();
            var g = k == 1 ? classes : Overlay.GroupMode(classes, v.N, k, order);
            double f2 = sw.Elapsed.TotalMilliseconds; sw.Restart();
            ov.SetIndex(g, v.N / k, k, true);
            double up = sw.Elapsed.TotalMilliseconds;
            ov.SetVisible(true);
            var s = await rig.Measure($"i6 fill lejos k={k}");
            U.Log($"RESULT i6 k={k} f2_cpu_ms={U.F(f2)} upload_ms={U.F(up)} change_total_ms={U.F(f2 + up)} fill_gpu_ms={U.F(s.GpuMed - b.GpuMed)} chunks={ov.Chunks}");
            if (k is 1 or 8) await rig.Capture($"i6-capa-k{k}-lejos.png");
        }
        // Repeat the k changes 5 times for the spread of the CPU cost
        var t = new List<double>();
        for (int r = 0; r < 5; r++) foreach (int k in new[] { 2, 4, 8 }) { var sw = Stopwatch.StartNew(); var g = Overlay.GroupMode(classes, v.N, k, order); ov.SetIndex(g, v.N / k, k, true); t.Add(sw.Elapsed.TotalMilliseconds); }
        U.Log($"RESULT i6 change_k_total_ms_med={U.F(U.Med(t))} max={U.F(t.Max())} (k in 2,4,8; F2 + upload)");
    }

    // ---------- I7: captures of the jump between levels ----------
    public static async Task I7(Rig rig)
    {
        var (v, _) = Scene(rig);
        var f = new PlantField(rig, v, 100000, 64);
        int i = 0;
        foreach (float d in new[] { 900f, 650f, 480f, 350f, 250f, 180f, 130f, 90f })
        {
            rig.Pose(v.Centre, d, 12);
            await rig.Capture($"i7-acercamiento-{i++}-{d:0}m.png", 12);
        }
        // a slow dolly across the near/mid threshold of trees (145 m): 6 consecutive frames 2 m apart
        for (int k = 0; k < 6; k++) { rig.Pose(v.Centre, 150 - k * 2, 12); await rig.Capture($"i7-umbral-arbol-{k}.png", 2); }
    }

    // ---------- I8: 1,000 animated settlers ----------
    public static async Task I8(Rig rig)
    {
        var (v, _) = Scene(rig);
        var col = new Colonists(rig, v, U.I("colonists", 1000), v.Centre, 400);
        rig.Ticks.Clear(); rig.Ticks.Add(dt => col.Update(dt));
        rig.Sun.DirectionalShadowMaxDistance = 400;
        foreach (string view in new[] { "cerca", "media" })
        {
            Views.Set(rig, v, view);
            foreach (bool shadow in new[] { false, true })
            {
                rig.Sun.ShadowEnabled = shadow;
                col.SetVisible(false); var b = await rig.Measure($"i8 base view={view} sun_shadow={shadow}");
                col.SetVisible(true); col.SetShadow(true); var s = await rig.Measure($"i8 colonists view={view} sun_shadow={shadow}");
                U.Log($"RESULT i8 view={view} sun_shadow={shadow} colonists_gpu_ms={U.F(s.GpuMed - b.GpuMed)} own_cpu_med={U.F(s.OwnMed)} own_cpu_p99={U.F(s.OwnP99)} per_level={string.Join('/', col.CountPerLevel)}");
            }
        }
        rig.Sun.ShadowEnabled = true;
        rig.Pose(v.Centre + new Vector3(0, 0, 0), 22, 15);
        for (int k = 0; k < 4; k++) await rig.Capture($"i8-colonos-cerca-{k}.png", 8);
    }

    // ---------- I9: degradation of instances ----------
    public static async Task I9(Rig rig)
    {
        var (v, _) = Scene(rig);
        var f = new PlantField(rig, v, 100000, 64);
        foreach (string view in new[] { "cerca", "media", "lejos" })
        {
            Views.Set(rig, v, view);
            f.SetRangeScale(1f); var a = await rig.Measure($"i9 view={view} scale=1");
            if (view == "media") await rig.Capture("i9-media-normal.png");
            f.SetRangeScale(0.8f); var b = await rig.Measure($"i9 view={view} scale=0.8");
            if (view == "media") await rig.Capture("i9-media-degradado.png");
            f.SetRangeScale(0.6f); var c = await rig.Measure($"i9 view={view} scale=0.6");
            U.Log($"RESULT i9 view={view} gpu_scale1={U.F(a.GpuMed)} saving_0.8_ms={U.F(a.GpuMed - b.GpuMed)} saving_0.6_ms={U.F(a.GpuMed - c.GpuMed)}");
        }
    }
}
