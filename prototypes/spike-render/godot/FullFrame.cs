// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Diagnostics;
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

/// <summary>The whole scene of D11: terrain + roads, 10^5 plants, 1,000 settlers, shadows, sky, fog, rain, water surface, icons, contour and ghost.</summary>
public sealed class FullScene
{
    public Valley V = null!; public T3dTerrain T = null!; public Roads Roads = null!; public PlantField Plants = null!; public Colonists Col = null!;
    public WaterFx Water = null!; public RainFx Rain = null!; public Icons Icons = null!; public Overlay Ov = null!; public Ghost Ghost = null!; public SunRotator Sun = new();
    public int RainAmount = 20000; public bool Overcast; public int Level;
    private Rig _rig = null!;

    public static FullScene Build(Rig rig)
    {
        var s = new FullScene { _rig = rig };
        s.V = Views.MakeValley(); s.T = new T3dTerrain(rig.Vp, s.V, rig.Cam);
        s.Roads = new Roads(s.V.SizeM, 50, 5); s.Roads.Build(); s.Roads.Bind(s.T, true);
        s.Plants = new PlantField(rig, s.V, 100000, 64);
        s.Col = new Colonists(rig, s.V, 1000, s.V.Centre, 400);
        s.Water = new WaterFx(rig, s.V);
        s.Rain = new RainFx(rig, 20000);
        s.Icons = new Icons(rig, s.V, 5000, 77, new Color(1, 0.8f, 0.1f));
        s.Ov = new Overlay(rig, s.V); var (isl, chunks) = s.Ov.Island(s.V.Centre); s.Ov.SetIndex(isl, s.V.N, 1, false); s.Ov.Show(chunks, 16);
        s.Ghost = new Ghost(rig.Vp, s.V);
        SkyFx.Set(rig, "shader"); rig.Fog(true);
        s.Sun.On = true;
        rig.Ticks.Clear();
        rig.Ticks.Add(dt => s.Sun.Tick(rig, dt));
        rig.Ticks.Add(dt => s.Col.Update(dt));
        rig.Ticks.Add(_ => s.Rain.Tick());
        rig.Ticks.Add(_ => s.Ghost.Rebuild(Engine.GetProcessFrames()));
        s.ApplyLevel(0);
        return s;
    }

    public void Weather(bool rain, bool storm)
    {
        Overcast = storm; RainAmount = storm ? 40000 : rain ? 20000 : 0;
        _rig.Sun.LightEnergy = storm ? 0f : 1f; _rig.Env.AmbientLightEnergy = storm ? 0.75f : 0.45f;
        float wet = rain || storm ? 1f : 0f; T.Param("wetness", wet); Plants.Solid.SetShaderParameter("wetness", wet);
        ApplyLevel(Level);
    }

    /// <summary>The single ladder of ADR-0019 D6: level n applies steps 1..n. With the light off (overcast) steps 2-7 change nothing.</summary>
    public void ApplyLevel(int n)
    {
        Level = n;
        Rain.SetAmount(n >= 1 ? RainAmount / 2 : RainAmount);
        bool shadows = !Overcast && n < 7;
        _rig.Sun.ShadowEnabled = shadows;
        _rig.Sun.DirectionalShadowMaxDistance = n >= 3 ? 200 : 400;
        _rig.Sun.DirectionalShadowMode = n >= 4 ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits;
        RS.DirectionalShadowAtlasSetSize(n >= 4 ? 2048 : 4096, true);
        if (n >= 5) { Plants.SetShadows(false); Col.SetShadow(false); }
        else if (n >= 2) { Plants.SetShadowsWithin(_rig.Cam.GlobalPosition, 75); Col.SetShadow(false); }
        else { Plants.SetShadows(true); Col.SetShadow(true); }
        float scale = n >= 8 ? 0.8f : 1f; Plants.SetRangeScale(scale); Col.RangeScale = scale;
        T.T.MeshSize = n >= 9 ? 32 : 48; T.Param("road_detail_dist", n >= 9 ? 300f : 600f);
    }
}

public static partial class FullFrame
{
    // ---------- T8 (whole frame against D11) + L8 (ladder) ----------
    public static async Task Run(Rig rig)
    {
        var s = FullScene.Build(rig);
        foreach (string view in U.S("views", "media,lejos,cerca").Split(','))
        {
            Views.Set(rig, s.V, view);
            foreach (var (weather, rain, storm, level) in new[] { ("seco", false, false, 0), ("lluvia", true, false, 0), ("tormenta", false, true, 0), ("tormenta-degradada", false, true, 9) })
            {
                s.Weather(rain, storm); s.ApplyLevel(level); await rig.Frames(60);
                var full = await rig.Measure($"t8 view={view} weather={weather} level={level} full");
                U.Log($"RESULT t8 view={view} weather={weather} level={level} frame_gpu={U.F(full.FrameGpuMed)} frame_gpu_p99={U.F(full.FrameGpuP99)} viewport_gpu={U.F(full.GpuMed)} own_cpu_med={U.F(full.OwnMed)} own_cpu_p99={U.F(full.OwnP99)} engine_cpu_med={U.F(full.EngMed)} engine_cpu_p99={U.F(full.EngP99)} wall_med={U.F(full.WallMed)}");
                if (weather == "lluvia") await rig.Capture($"t8-{view}-lluvia.png");
                if (weather == "seco" || view != "media") continue;
                // parts by removal (media view, rain and storm)
                async Task Part(string name, Action off, Action on)
                {
                    off(); await rig.Frames(20);
                    var w = await rig.Measure($"t8 view={view} weather={weather} without={name}", passes: 2);
                    on(); await rig.Frames(10);
                    U.Log($"RESULT t8part view={view} weather={weather} level={level} part={name} gpu_ms={U.F(full.FrameGpuMed - w.FrameGpuMed)} own_cpu_ms={U.F(full.OwnMed - w.OwnMed)} engine_cpu_ms={U.F(full.EngMed - w.EngMed)}");
                }
                await Part("terreno+caminos", () => s.T.T.Visible = false, () => s.T.T.Visible = true);
                await Part("caminos", () => s.T.Param("road_enabled", false), () => s.T.Param("road_enabled", true));
                await Part("plantas", () => s.Plants.SetVisible(false), () => s.Plants.SetVisible(true));
                await Part("colonos", () => s.Col.SetVisible(false), () => s.Col.SetVisible(true));
                await Part("sombras", () => rig.Sun.ShadowEnabled = false, () => s.ApplyLevel(s.Level));
                await Part("cielo", () => SkyFx.Set(rig, "color"), () => SkyFx.Set(rig, "shader"));
                await Part("niebla", () => rig.Env.FogEnabled = false, () => rig.Env.FogEnabled = true);
                await Part("lluvia", () => s.Rain.SetAmount(0), () => s.ApplyLevel(s.Level));
                await Part("superficie-agua", () => s.Water.Node.Visible = false, () => s.Water.Node.Visible = true);
                await Part("interfaz(iconos+contorno+fantasma)", () => { s.Icons.SetVisible(false); s.Ov.SetVisible(false); s.Ghost.Visible(false); }, () => { s.Icons.SetVisible(true); s.Ov.SetVisible(true); s.Ghost.Visible(true); });
            }
        }
        // L8: the ladder, media view, rain (sun up)
        Views.Set(rig, s.V, "media"); s.Weather(true, false);
        double prev = 0;
        for (int n = 0; n <= 9; n++)
        {
            s.ApplyLevel(n); await rig.Frames(30);
            var m = await rig.Measure($"l8 level={n}");
            U.Log($"RESULT l8 level={n} frame_gpu={U.F(m.FrameGpuMed)} saving_vs_previous={U.F(n == 0 ? 0 : prev - m.FrameGpuMed)} engine_cpu={U.F(m.EngMed)}");
            prev = m.FrameGpuMed;
            if (n is 0 or 9) await rig.Capture($"l8-media-nivel{n}.png");
        }
        s.Weather(false, true);
        foreach (int n in new[] { 0, 1, 8, 9 }) { s.ApplyLevel(n); await rig.Frames(30); var m = await rig.Measure($"l8 storm level={n}"); U.Log($"RESULT l8 storm level={n} frame_gpu={U.F(m.FrameGpuMed)}"); }
    }

    // ---------- L9: GPU time from Game and the hysteresis of the ladder ----------
    public static async Task L9(Rig rig)
    {
        var s = FullScene.Build(rig);
        Views.Set(rig, s.V, "media"); s.Weather(true, false); await rig.Frames(120);
        // (a) cost of the call
        var sw = Stopwatch.StartNew(); double acc = 0; for (int i = 0; i < 10000; i++) acc += RS.ViewportGetMeasuredRenderTimeGpu(rig.VpRid);
        double callUs = sw.Elapsed.TotalMilliseconds * 1000 / 10000; sw.Restart();
        for (int i = 0; i < 1000; i++) acc += Rig.RdSpanMs();
        double rdUs = sw.Elapsed.TotalMilliseconds * 1000 / 1000;
        U.Log($"RESULT l9 api=RenderingServer.ViewportGetMeasuredRenderTimeGpu call_us={U.F(callUs)} own_frame_span_via_RenderingDevice_timestamps_us={U.F(rdUs)} (checksum {acc:0})");
        // (b) latency: switch on a heavy load at a known frame and watch the values
        s.ApplyLevel(7); await rig.Frames(60);
        var trace = new List<string>(); ulong f0 = 0;
        for (int k = 0; k < 12; k++)
        {
            await rig.Host.ToSignal(rig.Host.GetTree(), SceneTree.SignalName.ProcessFrame);
            if (k == 2) { s.ApplyLevel(0); rig.Sun.DirectionalShadowMaxDistance = 1500; f0 = Engine.GetProcessFrames(); }
            trace.Add($"{Engine.GetProcessFrames()}:{U.F(RS.ViewportGetMeasuredRenderTimeGpu(rig.VpRid), "0.00")}/{U.F(Rig.RdSpanMs(), "0.00")}");
        }
        U.Log($"RESULT l9 latency load_switched_at_process_frame={f0} frame:viewport_gpu/frame_gpu = {string.Join(' ', trace)}");
        s.ApplyLevel(0);
        // (c) compute work outside the viewport (stand-in for the water solver on the main RenderingDevice)
        var comp = new BusyCompute(); bool on = false;
        rig.Ticks.Add(_ => { if (on) comp.Dispatch(); });
        var a = await rig.Measure("l9 compute=off", passes: 1);
        on = true; var b = await rig.Measure("l9 compute=on", passes: 1); on = false;
        U.Log($"RESULT l9 compute_outside_viewport viewport_gpu_delta={U.F(b.GpuMed - a.GpuMed)} frame_gpu_delta={U.F(b.FrameGpuMed - a.FrameGpuMed)} (main RenderingDevice compute recorded in _process)");
        // (d) closed-loop hysteresis: plateaus rain -> storm -> rain, water solver cost added (5.6 / 10 ms), GPU scaled by a factor
        foreach (double factor in U.S("factors", "1,4,6").Split(',').Select(x => double.Parse(x, U.Inv)))
        {
            var pol = new DegradationPolicy();
            s.Weather(true, false); s.ApplyLevel(0); await rig.Frames(30);
            var log = new List<(double t, int level, double ms)>(); double t = 0; var real = Stopwatch.StartNew();
            foreach (var (name, storm, secs) in new[] { ("lluvia", false, 20.0), ("tormenta", true, 25.0), ("lluvia2", false, 25.0) })
            {
                s.Weather(!storm, storm); double end = t + secs;
                while (t < end)
                {
                    await rig.Host.ToSignal(rig.Host.GetTree(), SceneTree.SignalName.ProcessFrame);
                    double dt = real.Elapsed.TotalSeconds; real.Restart(); t += dt;
                    double g = Rig.RdSpanMs(); if (double.IsNaN(g)) continue;
                    double input = g * factor + (storm ? 10.0 : 5.6);
                    int lvl = pol.Step(input, dt, storm);
                    if (lvl != s.Level) { s.ApplyLevel(lvl); log.Add((t, lvl, input)); }
                }
                var last10 = log.Count(e => e.t > end - 10 && e.t <= end);
                U.Log($"RESULT l9 hysteresis factor={factor} plateau={name} end_level={s.Level} level_changes_in_last_10s={last10} smoothed_ms={U.F(pol.Smoothed)}");
            }
            U.Log($"l9 hysteresis factor={factor} changes: {string.Join(' ', log.Select(e => $"{U.F(e.t, "0.0")}s->L{e.level}({U.F(e.ms, "0.0")}ms)"))}");
        }
    }
}

/// <summary>Copy of the DegradationPolicy of ADR-0019 D6 with its provisional values: EMA, down threshold and hold, up threshold and hold, one step per decision; storm skips steps 2-7.</summary>
public sealed class DegradationPolicy
{
    public double SmoothingS = U.D("deg-smoothing-s", 0.5), DownMs = U.D("deg-down-ms", 16.0), DownHoldS = U.D("deg-down-hold-s", 0.5), UpMs = U.D("deg-up-ms", 13.5), UpHoldS = U.D("deg-up-hold-s", 3.0);
    public double Smoothed = double.NaN; private double _above, _below; public int Level;
    public int Step(double ms, double dt, bool lightOff)
    {
        Smoothed = double.IsNaN(Smoothed) ? ms : Smoothed + (ms - Smoothed) * (1 - Math.Exp(-dt / SmoothingS));
        if (Smoothed > DownMs) { _above += dt; _below = 0; } else if (Smoothed < UpMs) { _below += dt; _above = 0; } else { _above = 0; _below = 0; }
        if (_above >= DownHoldS && Level < 9) { Level = lightOff && Level is >= 1 and < 7 ? 8 : Level + 1; if (lightOff && Level == 2) Level = 8; _above = 0; }
        else if (_below >= UpHoldS && Level > 0) { Level = lightOff && Level == 8 ? 1 : Level - 1; _below = 0; }
        return Level;
    }
}

/// <summary>A compute shader dispatched on the main RenderingDevice (stand-in for GPU work outside the viewport).</summary>
public sealed class BusyCompute
{
    private readonly RenderingDevice _rd; private readonly Rid _pipe, _set; private const uint Groups = 2048;
    public BusyCompute()
    {
        _rd = RS.GetRenderingDevice();
        var src = new RDShaderSource { SourceCompute = "#version 450\nlayout(local_size_x = 64) in;\nlayout(set = 0, binding = 0, std430) buffer B { float d[]; };\nvoid main() { uint i = gl_GlobalInvocationID.x; float a = d[i]; for (int k = 0; k < 3000; k++) { a = a * 1.0001 + 0.5; } d[i] = a; }\n" };
        var spirv = _rd.ShaderCompileSpirVFromSource(src);
        if (spirv.CompileErrorCompute.Length > 0) U.Log("compute error " + spirv.CompileErrorCompute);
        var sh = _rd.ShaderCreateFromSpirV(spirv);
        var buf = _rd.StorageBufferCreate(Groups * 64 * 4);
        var u = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = 0 }; u.AddId(buf);
        _set = _rd.UniformSetCreate(new Godot.Collections.Array<RDUniform> { u }, sh, 0);
        _pipe = _rd.ComputePipelineCreate(sh);
    }
    public void Dispatch()
    {
        long l = _rd.ComputeListBegin();
        _rd.ComputeListBindComputePipeline(l, _pipe); _rd.ComputeListBindUniformSet(l, _set, 0); _rd.ComputeListDispatch(l, Groups, 1, 1);
        _rd.ComputeListEnd();
    }
}
