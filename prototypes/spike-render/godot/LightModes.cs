// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

public static class LightModes
{
    private static (Valley v, T3dTerrain t, PlantField f, SunRotator sun) Scene(Rig rig, bool plants = true)
    {
        var v = Views.MakeValley(); var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        var roads = new Roads(v.SizeM, 50, 5); roads.Build(); roads.Bind(t, true);
        rig.Fog(true);
        PlantField f = plants ? new PlantField(rig, v, 100000, 64) : null!;
        var sun = new SunRotator();
        rig.Ticks.Clear(); rig.Ticks.Add(dt => sun.Tick(rig, dt));
        return (v, t, f, sun);
    }

    private static void Shadow(Rig rig, bool on, float dist = 400, int atlas = 4096, int splits = 4, float angular = 0, bool blend = false)
    {
        rig.Sun.ShadowEnabled = on; rig.Sun.DirectionalShadowMaxDistance = dist;
        rig.Sun.DirectionalShadowMode = splits == 4 ? DirectionalLight3D.ShadowMode.Parallel4Splits : splits == 2 ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Orthogonal;
        rig.Sun.LightAngularDistance = angular; rig.Sun.DirectionalShadowBlendSplits = blend;
        RS.DirectionalShadowAtlasSetSize(atlas, true);
    }

    // ---------- L1 + L2 + L4: shadow cost ----------
    public static async Task L1(Rig rig)
    {
        var (v, _, _, sun) = Scene(rig);
        foreach (string view in new[] { "cerca", "media" })
        {
            Views.Set(rig, v, view);
            sun.On = false; Shadow(rig, false); var off = await rig.Measure($"l1 view={view} shadows=off");
            foreach (float dist in new[] { 150f, 400f, 1000f })
            foreach (int atlas in new[] { 2048, 4096 })
            foreach (bool rot in new[] { false, true })
            {
                sun.On = rot; Shadow(rig, true, dist, atlas);
                var s = await rig.Measure($"l1 view={view} dist={dist} atlas={atlas} sun_rotating={rot}");
                U.Log($"RESULT l1 view={view} dist={dist} atlas={atlas} sun_rotating={rot} shadow_gpu_ms={U.F(s.GpuMed - off.GpuMed)} shadow_gpu_p99_total={U.F(s.GpuP99)} engine_cpu_extra={U.F(s.EngMed - off.EngMed)}");
            }
            sun.On = true;
            Shadow(rig, true, 400, 4096, 4, 0.5f); var pcss = await rig.Measure($"l4 view={view} pcss angular=0.5");
            Shadow(rig, true, 400, 4096, 4, 0f); var hard = await rig.Measure($"l4 view={view} hard");
            U.Log($"RESULT l4 view={view} pcss_extra_gpu_ms={U.F(pcss.GpuMed - hard.GpuMed)} hard_shadow_gpu_ms={U.F(hard.GpuMed - off.GpuMed)}");
            Shadow(rig, true, 400, 4096, 4, 0f, true); var blend = await rig.Measure($"l1 view={view} blend_splits");
            U.Log($"RESULT l1 view={view} blend_splits_extra_gpu_ms={U.F(blend.GpuMed - hard.GpuMed)}");
            Shadow(rig, true, 400, 2048, 2); var two = await rig.Measure($"l1 view={view} 2splits 2048");
            U.Log($"RESULT l1 view={view} two_splits_2048_gpu_ms={U.F(two.GpuMed - off.GpuMed)}");
        }
        Views.Set(rig, v, "media"); sun.On = false; Shadow(rig, true, 400, 4096); await rig.Capture("l1-sombras-media-400m.png");
    }

    // ---------- L3: cascade flicker ----------
    public static async Task L3(Rig rig)
    {
        var (v, _, f, sun) = Scene(rig);
        f.Solid.SetShaderParameter("wind", 0f); f.Imp.SetShaderParameter("wind", 0f);
        Views.Set(rig, v, "media");
        foreach (var (name, shadows, rot, blend, cam) in new[] {
            ("quieto-con-sombras", true, false, false, ""), ("sol-gira-sin-sombras", false, true, false, ""),
            ("sol-gira-con-sombras", true, true, false, ""), ("sol-gira-con-sombras-mezcla", true, true, true, ""),
            ("camara-se-mueve-con-sombras", true, false, false, "pan"), ("zum-con-sombras", true, false, false, "zoom") })
        {
            Shadow(rig, shadows, 400, 4096, 4, 0, blend); sun.On = rot; sun.Azimuth = 30;
            Views.Set(rig, v, "media"); await rig.Frames(20);
            var diffs = new List<double>(); var p999 = new List<double>(); Image? prev = null;
            for (int k = 0; k < 40; k++)
            {
                if (cam == "pan") rig.Cam.Position += rig.Cam.GlobalTransform.Basis.X * 0.4f;
                if (cam == "zoom") rig.Cam.Position += -rig.Cam.GlobalTransform.Basis.Z * 3f;
                await rig.Host.ToSignal(rig.Host.GetTree(), SceneTree.SignalName.ProcessFrame);
                await rig.PostDraw();
                var img = rig.Grab(); img.Resize(640, 360, Image.Interpolation.Nearest);
                if (prev != null) { var (m, p) = LumDiff(prev, img); diffs.Add(m); p999.Add(p); }
                if (k >= 20 && k < 24) rig.Save(img, $"l3-{name}-{k - 20}.png");
                prev = img;
            }
            U.Log($"RESULT l3 case={name} mean_abs_lum_diff_between_frames_med={U.F(U.Med(diffs))} max={U.F(diffs.Max())} p99.9_pixel_diff_med={U.F(U.Med(p999), "0.0")} (0-255; 640x360 downscale)");
        }
    }

    private static (double mean, double p999) LumDiff(Image a, Image b)
    {
        var da = a.GetData(); var db = b.GetData(); int bpp = da.Length / (a.GetWidth() * a.GetHeight());
        var d = new List<double>(a.GetWidth() * a.GetHeight()); double s = 0;
        for (int i = 0; i + 2 < da.Length; i += bpp)
        {
            double la = 0.2126 * da[i] + 0.7152 * da[i + 1] + 0.0722 * da[i + 2], lb = 0.2126 * db[i] + 0.7152 * db[i + 1] + 0.0722 * db[i + 2];
            double x = Math.Abs(la - lb); d.Add(x); s += x;
        }
        d.Sort(); return (s / d.Count, d[(int)(d.Count * 0.999)]);
    }

    // ---------- L5: sky ----------
    public static async Task L5(Rig rig)
    {
        var (v, _, _, sun) = Scene(rig, plants: false);
        var water = new WaterFx(rig, v);
        Views.Set(rig, v, "media", water.RiverPoint(v, v.SizeM * 0.5f));
        sun.On = true; Shadow(rig, false);
        rig.Fog(false); rig.Env.TonemapMode = Godot.Environment.ToneMapper.Linear; SkyFx.Set(rig, "color");
        var b = await rig.Measure("l5 base color-bg no-fog linear");
        foreach (var (sky, fog, tm) in new[] { ("color", true, "linear"), ("shader", false, "linear"), ("shader", true, "linear"), ("shader", true, "filmic"), ("shader-radiance", true, "linear"), ("procedural", true, "linear") })
        {
            SkyFx.Set(rig, sky); rig.Fog(fog);
            rig.Env.TonemapMode = tm == "filmic" ? Godot.Environment.ToneMapper.Filmic : Godot.Environment.ToneMapper.Linear;
            var s = await rig.Measure($"l5 sky={sky} fog={fog} tonemap={tm}");
            U.Log($"RESULT l5 sky={sky} fog={fog} tonemap={tm} extra_gpu_ms={U.F(s.GpuMed - b.GpuMed)} total_gpu={U.F(s.GpuMed)}");
        }
        // night capture of the analytic water reflection
        SkyFx.Set(rig, "shader"); rig.Fog(true); rig.Env.TonemapMode = Godot.Environment.ToneMapper.Linear; sun.On = false;
        rig.Sun.LightEnergy = 0f; rig.Env.AmbientLightEnergy = 0.12f; rig.Env.AmbientLightColor = new Color(0.35f, 0.4f, 0.6f);
        SkyFx.ShaderSky!.SetShaderParameter("sky_top", new Color(0.03f, 0.04f, 0.09f)); SkyFx.ShaderSky.SetShaderParameter("sky_horizon", new Color(0.1f, 0.12f, 0.2f));
        water.Mat.SetShaderParameter("sky_colour", new Color(0.1f, 0.12f, 0.2f)); water.Mat.SetShaderParameter("direct_energy", 0f);
        rig.Pose(water.RiverPoint(v, v.SizeM * 0.5f), 250, 18);
        await rig.Capture("l5-noche-reflejo-agua.png", 10);
    }

    // ---------- L6: marks against water, rain, fog and post-processing ----------
    public static async Task L6(Rig rig)
    {
        var (v, _, _, sun) = Scene(rig, plants: false);
        var water = new WaterFx(rig, v);
        var rain = new RainFx(rig, 0); rig.Ticks.Add(_ => rain.Tick());
        SkyFx.Set(rig, "shader"); Shadow(rig, true, 400);
        var art = new Color(0.9f, 0.25f, 0.2f);
        var rp = water.RiverPoint(v, v.SizeM * 0.5f);
        rig.Pose(rp, 60, 25, 90);
        await rig.Frames(5);
        // normal marks: one 0.5 m above the water, one 0.3 m below the surface; critical mark behind an opaque box
        var right = rig.Cam.GlobalTransform.Basis.X;
        Vector3 pAbove = rp + new Vector3(0, 0.5f, 0) - right * 8, pBelow = rp + new Vector3(0, -0.3f, 0) + right * 8, pCrit = rp + new Vector3(0, 3f, 0) + right * 2 - rig.Cam.GlobalTransform.Basis.Z * 10;
        var iconShader = GD.Load<Shader>("res://shaders/icon.gdshader");
        var occShader = new Shader { Code = iconShader.Code.Replace("render_mode unshaded,", "render_mode depth_test_disabled, unshaded,") };
        MeshInstance3D Mark(Vector3 p, Shader sh, bool occ, int prio)
        {
            var m = new ShaderMaterial { Shader = sh, RenderPriority = prio }; m.SetShaderParameter("size_px", 40f); m.SetShaderParameter("colour", art); m.SetShaderParameter("occluded_pass", occ);
            var q = new QuadMesh { Size = Vector2.One }; q.SurfaceSetMaterial(0, m);
            var mi = new MeshInstance3D { Mesh = q, Position = p, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2 }; rig.Vp.AddChild(mi); return mi;
        }
        Mark(pAbove, iconShader, false, 12); Mark(pBelow, iconShader, false, 12);
        Mark(pCrit, iconShader, false, 12); Mark(pCrit, occShader, true, 13);
        var wall = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(8, 10, 1) }, Position = pCrit + rig.Cam.GlobalTransform.Basis.Z * 4 + new Vector3(0, -1, 0) };
        wall.LookAt(rig.Cam.GlobalPosition with { Y = wall.Position.Y }); rig.Vp.AddChild(wall);
        foreach (var (cond, night, rainOn, fogDense, tm, glow) in new[] {
            ("dia-lineal", false, false, false, "linear", false), ("noche-lineal", true, false, false, "linear", false),
            ("dia-lluvia", false, true, false, "linear", false), ("dia-niebla-densa", false, false, true, "linear", false),
            ("dia-filmic", false, false, false, "filmic", false), ("dia-aces", false, false, false, "aces", false), ("dia-glow", false, false, false, "linear", true) })
        {
            rig.Sun.LightEnergy = night ? 0 : 1; rig.Env.AmbientLightEnergy = night ? 0.1f : 0.45f;
            rig.Env.TonemapMode = tm == "filmic" ? Godot.Environment.ToneMapper.Filmic : tm == "aces" ? Godot.Environment.ToneMapper.Aces : Godot.Environment.ToneMapper.Linear;
            rig.Env.GlowEnabled = glow; rig.Env.GlowHdrThreshold = 1f;
            rain.SetAmount(rainOn ? 60000 : 0);
            rig.Fog(true); if (fogDense) { rig.Env.FogDepthBegin = 5; rig.Env.FogDepthEnd = 120; }
            await rig.Frames(30); await rig.PostDraw();
            var img = rig.Grab(); rig.Save(img, $"l6-marcas-{cond}.png");
            string Px(Vector3 p) { var s = rig.Cam.UnprojectPosition(p); var c = img.GetPixel((int)s.X, (int)s.Y); return $"{c.ToHtml(false)} d={Diff(c, art)}"; }
            var cs = rig.Cam.UnprojectPosition(pCrit); int hits = 0, tot = 0;
            for (int y = (int)cs.Y - 14; y <= (int)cs.Y + 14; y++) for (int x = (int)cs.X - 14; x <= (int)cs.X + 14; x++) { tot++; if (Diff(img.GetPixel(x, y), art) <= 12) hits++; }
            U.Log($"RESULT l6 cond={cond} mark_above_water={Px(pAbove)} mark_below_surface={Px(pBelow)} critical_behind_wall_art_pixels={hits}/{tot} (dashed: expected ~half of the disc)");
        }
    }
    private static int Diff(Color a, Color b) => (int)Math.Round(Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B))) * 255);

    // ---------- L7: rain anchored to the camera ----------
    public static async Task L7(Rig rig)
    {
        var (v, _, _, sun) = Scene(rig, plants: false);
        var rain = new RainFx(rig, 0); rig.Ticks.Add(_ => rain.Tick());
        foreach (string view in new[] { "cerca", "media" })
        {
            Views.Set(rig, v, view);
            rain.SetAmount(0); var b = await rig.Measure($"l7 view={view} rain=0");
            foreach (int a in new[] { 10000, 20000, 40000 })
            {
                rain.SetAmount(a); await rig.Frames(90);
                var s = await rig.Measure($"l7 view={view} rain={a}");
                U.Log($"RESULT l7 view={view} particles={a} rain_gpu_ms_viewport={U.F(s.GpuMed - b.GpuMed)} frame_gpu_total_ms={U.F(s.FrameGpuMed - b.FrameGpuMed)}");
            }
            if (view == "cerca") { rain.SetAmount(20000); await rig.Capture("l7-lluvia-cerca.png", 60); }
        }
    }
}
