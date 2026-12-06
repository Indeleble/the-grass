// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Diagnostics;
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

/// <summary>1080p SubViewport with its own world, the camera of the camera spec (vertical FOV 50°), light, environment and the meter.</summary>
public sealed class Rig
{
    public readonly Node Host;
    public readonly SubViewport Vp;
    public readonly Camera3D Cam;
    public readonly DirectionalLight3D Sun;
    public readonly WorldEnvironment WEnv;
    public Godot.Environment Env => WEnv.Environment;
    public Rid VpRid => Vp.GetViewportRid();
    public Rid Scenario => Vp.FindWorld3D().Scenario;
    /// <summary>Per-frame own work (what Game/Presentation would do); its duration is measured as "own CPU".</summary>
    public readonly List<Action<double>> Ticks = new();
    public double LastOwnMs;

    public Rig(Node host)
    {
        Host = host;
        Vp = new SubViewport { Size = new Vector2I(U.I("w", 1920), U.I("h", 1080)), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Disabled };
        host.AddChild(Vp);
        RS.ViewportSetMeasureRenderTime(VpRid, true);
        // Own timestamps around the whole frame draw (particles, compute and every viewport), read back by RdSpanMs.
        RS.Singleton.Connect(RS.SignalName.FramePreDraw, Callable.From(() => RS.GetRenderingDevice()?.CaptureTimestamp("sp8_frame_begin")));

        Cam = new Camera3D { Fov = 50, Near = 0.5f, Far = 20000, Current = true };
        Vp.AddChild(Cam);
        Sun = new DirectionalLight3D { ShadowEnabled = false, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 400, LightEnergy = 1.0f };
        Sun.RotationDegrees = new Vector3(-45, 35, 0);
        Vp.AddChild(Sun);
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.62f, 0.72f, 0.85f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.8f, 0.9f), AmbientLightEnergy = 0.45f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Linear, GlowEnabled = false,
        };
        WEnv = new WorldEnvironment { Environment = env };
        Vp.AddChild(WEnv);
    }

    public void Fog(bool on)
    {
        Env.FogEnabled = on; Env.FogMode = Godot.Environment.FogModeEnum.Depth;
        Env.FogLightColor = new Color(0.7f, 0.76f, 0.85f); Env.FogDensity = 1f;
        Env.FogDepthBegin = 6000; Env.FogDepthEnd = 20000; Env.FogDepthCurve = 1; Env.FogSkyAffect = 0;
    }

    /// <summary>Camera of the spec: pivot, effective distance, inclination over the horizontal, yaw. Near plane proportional to distance (ADR-0017 D6).</summary>
    public void Pose(Vector3 pivot, float dist, float pitchDeg, float yawDeg = 30)
    {
        float p = Mathf.DegToRad(pitchDeg), y = Mathf.DegToRad(yawDeg);
        var dir = new Vector3(Mathf.Cos(p) * Mathf.Sin(y), Mathf.Sin(p), Mathf.Cos(p) * Mathf.Cos(y));
        Cam.Near = Mathf.Clamp(dist * 0.01f, 0.1f, 40f); Cam.Far = 20000;
        Cam.Position = pivot + dir * dist;
        Cam.LookAt(pivot, pitchDeg > 89 ? Vector3.Forward : Vector3.Up);
    }

    public void RunTicks(double delta)
    {
        RS.GetRenderingDevice()?.CaptureTimestamp("sp8_process");
        if (Ticks.Count == 0) { LastOwnMs = 0; return; }
        var sw = Stopwatch.StartNew();
        foreach (var t in Ticks) t(delta);
        LastOwnMs = sw.Elapsed.TotalMilliseconds;
    }

    public async Task Frames(int n) { for (int i = 0; i < n; i++) await Host.ToSignal(Host.GetTree(), SceneTree.SignalName.ProcessFrame); }
    public async Task PostDraw() => await Host.ToSignal(RS.Singleton, RS.SignalName.FramePostDraw);

    public async Task<Summary> Measure(string label, int frames = -1, int passes = -1, int warm = -1)
    {
        frames = frames < 0 ? U.I("frames", 300) : frames; passes = passes < 0 ? U.I("passes", 3) : passes; warm = warm < 0 ? U.I("warm", 120) : warm;
        var sum = new Summary { Label = label };
        await Frames(warm);
        for (int p = 0; p < passes; p++)
        {
            var w = new Window(); var sw = Stopwatch.StartNew();
            for (int f = 0; f < frames; f++)
            {
                await Host.ToSignal(Host.GetTree(), SceneTree.SignalName.ProcessFrame);
                w.Wall.Add(sw.Elapsed.TotalMilliseconds); sw.Restart();
                w.Gpu.Add(RS.ViewportGetMeasuredRenderTimeGpu(VpRid));
                w.EngCpu.Add(RS.ViewportGetMeasuredRenderTimeCpu(VpRid) + RS.GetFrameSetupTimeCpu());
                w.Own.Add(LastOwnMs);
                w.FrameGpu.Add(RdSpanMs());
            }
            w.Prims = RS.ViewportGetRenderInfo(VpRid, RS.ViewportRenderInfoType.Visible, RS.ViewportRenderInfo.PrimitivesInFrame)
                    + RS.ViewportGetRenderInfo(VpRid, RS.ViewportRenderInfoType.Shadow, RS.ViewportRenderInfo.PrimitivesInFrame);
            w.Draws = RS.ViewportGetRenderInfo(VpRid, RS.ViewportRenderInfoType.Visible, RS.ViewportRenderInfo.DrawCallsInFrame)
                    + RS.ViewportGetRenderInfo(VpRid, RS.ViewportRenderInfoType.Shadow, RS.ViewportRenderInfo.DrawCallsInFrame);
            w.Objects = RS.ViewportGetRenderInfo(VpRid, RS.ViewportRenderInfoType.Visible, RS.ViewportRenderInfo.ObjectsInFrame);
            sum.Passes.Add(w);
            U.Log($"  {label} pass={p} gpu_med={U.F(U.Med(w.Gpu))} gpu_p99={U.F(U.P99(w.Gpu))} eng_cpu_med={U.F(U.Med(w.EngCpu))} eng_cpu_p99={U.F(U.P99(w.EngCpu))} own_med={U.F(U.Med(w.Own))} own_p99={U.F(U.P99(w.Own))} frame_gpu_med={U.F(U.Med(w.FrameGpu))} wall_med={U.F(U.Med(w.Wall))} prims={w.Prims:0} draws={w.Draws:0} objects={w.Objects:0}");
        }
        U.Log($"RESULT {label} gpu_med={U.F(sum.GpuMed)} gpu_p99={U.F(sum.GpuP99)} gpu_med_range={sum.GpuRange} eng_cpu_med={U.F(sum.EngMed)} eng_cpu_p99={U.F(sum.EngP99)} own_med={U.F(sum.OwnMed)} own_p99={U.F(sum.OwnP99)} frame_gpu_med={U.F(sum.FrameGpuMed)} frame_gpu_p99={U.F(sum.FrameGpuP99)} wall_med={U.F(sum.WallMed)} prims={sum.Passes[^1].Prims:0} draws={sum.Passes[^1].Draws:0}");
        return sum;
    }

    /// <summary>GPU span of the whole frame from the timestamps the RenderingDevice captured (first to last), in ms. TimestampUnitMs is checked in mode probe.</summary>
    public static double TimestampUnitMs = U.D("ts-unit-ms", 1e-6);
    public static double RdSpanMs()
    {
        var rd = RS.GetRenderingDevice(); if (rd == null) return double.NaN;
        uint n = rd.GetCapturedTimestampsCount(); if (n < 2) return double.NaN;
        // From the first own mark of the frame (start of _process, or frame_pre_draw) to the end of the viewport: includes particles and compute recorded in the frame.
        long b = -1, e = -1;
        for (uint i = 0; i < n; i++) { string nm = rd.GetCapturedTimestampName(i); if ((nm == "sp8_process" || nm == "sp8_frame_begin") && b < 0) b = i; else if (nm.StartsWith("vp_end")) e = i; }
        if (b < 0 || e < 0) return double.NaN;
        return ((double)rd.GetCapturedTimestampGpuTime((uint)e) - rd.GetCapturedTimestampGpuTime((uint)b)) * TimestampUnitMs;
    }
    public static string RdNames()
    {
        var rd = RS.GetRenderingDevice(); uint n = rd.GetCapturedTimestampsCount(); var sb = new System.Text.StringBuilder();
        ulong t0 = n > 0 ? rd.GetCapturedTimestampGpuTime(0) : 0;
        for (uint i = 0; i < n; i++) sb.Append($"[{i}] {rd.GetCapturedTimestampName(i)} gpu={rd.GetCapturedTimestampGpuTime(i) - t0} cpu={rd.GetCapturedTimestampCpuTime(i)}; ");
        return sb.ToString();
    }

    public Image Grab() => Vp.GetTexture().GetImage();

    public void Save(Image img, string name)
    {
        string dir = U.S("capdir", ProjectSettings.GlobalizePath("res://") + "../capturas");
        Directory.CreateDirectory(dir);
        img.SavePng(Path.Combine(dir, name));
        U.Log($"capture {name}");
    }

    public async Task Capture(string name, int settle = 6) { await Frames(settle); Save(Grab(), name); }
}
