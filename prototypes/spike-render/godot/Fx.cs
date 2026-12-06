// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

public static class SkyFx
{
    public static ShaderMaterial? ShaderSky;
    /// <summary>color: background colour + ambient colour; shader: sky by shader, ambient colour, no reflections; procedural: ProceduralSkyMaterial with real-time radiance, ambient and reflections from the sky.</summary>
    public static void Set(Rig rig, string kind)
    {
        var e = rig.Env;
        switch (kind)
        {
            case "color":
                e.BackgroundMode = Godot.Environment.BGMode.Color; e.AmbientLightSource = Godot.Environment.AmbientSource.Color; e.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled; break;
            case "shader":
                ShaderSky ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sky.gdshader") };
                e.Sky = new Sky { SkyMaterial = ShaderSky, RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Automatic };
                e.BackgroundMode = Godot.Environment.BGMode.Sky; e.AmbientLightSource = Godot.Environment.AmbientSource.Color; e.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled; break;
            case "shader-radiance":
                ShaderSky ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sky.gdshader") };
                e.Sky = new Sky { SkyMaterial = ShaderSky, RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Realtime };
                e.BackgroundMode = Godot.Environment.BGMode.Sky; e.AmbientLightSource = Godot.Environment.AmbientSource.Sky; e.ReflectedLightSource = Godot.Environment.ReflectionSource.Sky; break;
            case "procedural":
                e.Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial(), RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Realtime };
                e.BackgroundMode = Godot.Environment.BGMode.Sky; e.AmbientLightSource = Godot.Environment.AmbientSource.Sky; e.ReflectedLightSource = Godot.Environment.ReflectionSource.Sky; break;
        }
    }
    public static void Feed(Rig rig)
    {
        if (ShaderSky == null) return;
        ShaderSky.SetShaderParameter("sun_dir", rig.Sun.GlobalTransform.Basis.Z);
        ShaderSky.SetShaderParameter("direct_energy", rig.Sun.LightEnergy);
    }
}

/// <summary>Sun turning around the vertical at a fixed elevation, in real time (10°/s is the cap of the light cycle).</summary>
public sealed class SunRotator
{
    public float DegPerS = 10f, Elevation = 40f, Azimuth = 30f; public bool On;
    public void Tick(Rig rig, double dt) { if (On) Azimuth += DegPerS * (float)dt; rig.Sun.RotationDegrees = new Vector3(-Elevation, Azimuth, 0); SkyFx.Feed(rig); }
}

/// <summary>Stand-in water surface: grid over the map, surface from a texture (river of the synthetic valley).</summary>
public sealed class WaterFx
{
    public readonly MeshInstance3D Node; public readonly ShaderMaterial Mat;
    public WaterFx(Rig rig, Valley v)
    {
        int n = v.N / 2; var data = new float[n * n * 2];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float wx = x * 4f, wz = y * 4f; float centre = v.SizeM * 0.5f + 250f * Mathf.Sin(wx / 800f);
            float bed = v.Sample(wx, centre); float level = bed + 1.5f; float h = v.Sample(wx, wz);
            int o = (y * n + x) * 2; data[o] = Mathf.Max(level, h); data[o + 1] = Mathf.Max(0, level - h);
        }
        var bytes = new byte[data.Length * 4]; Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
        Mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader"), RenderPriority = 0 };
        Mat.SetShaderParameter("surface", ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgf, bytes)));
        Mat.SetShaderParameter("size_m", v.SizeM);
        var mesh = new PlaneMesh { Size = new Vector2(v.SizeM, v.SizeM), SubdivideWidth = 511, SubdivideDepth = 511, CenterOffset = new Vector3(v.SizeM / 2, 0, v.SizeM / 2) };
        mesh.SurfaceSetMaterial(0, Mat);
        Node = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(0, -50, 0), new Vector3(v.SizeM, 300, v.SizeM)) };
        rig.Vp.AddChild(Node);
    }
    public Vector3 RiverPoint(Valley v, float x) { float c = v.SizeM * 0.5f + 250f * Mathf.Sin(x / 800f); return new Vector3(x, v.Sample(x, c) + 1.5f, c); }
}

/// <summary>Rain anchored to the camera (ADR-0019 D9): a box of GPU particles that follows the camera.</summary>
public sealed class RainFx
{
    public readonly GpuParticles3D P;
    private readonly Camera3D _cam;
    public RainFx(Rig rig, int amount)
    {
        _cam = rig.Cam;
        var pm = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(45, 20, 45),
            Direction = new Vector3(0.05f, -1, 0), Spread = 2, InitialVelocityMin = 9, InitialVelocityMax = 11, Gravity = new Vector3(0, -9.8f, 0),
        };
        var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.8f, 0.85f, 0.9f, 0.35f), BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, BillboardKeepScale = true, RenderPriority = 1, DisableReceiveShadows = true };
        var q = new QuadMesh { Size = new Vector2(0.025f, 0.7f) }; q.SurfaceSetMaterial(0, mat);
        P = new GpuParticles3D { Amount = Math.Max(1, amount), Lifetime = 1.4, ProcessMaterial = pm, DrawPass1 = q, LocalCoords = false, VisibilityAabb = new Aabb(new Vector3(-60, -60, -60), new Vector3(120, 120, 120)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Emitting = amount > 0, Visible = amount > 0 };
        rig.Vp.AddChild(P);
    }
    public void SetAmount(int a) { P.Visible = a > 0; P.Emitting = a > 0; if (a > 0) P.Amount = a; }
    public void Tick() { var c = _cam.GlobalPosition; P.GlobalPosition = c + new Vector3(0, 12, 0) - _cam.GlobalTransform.Basis.Z * 25f; }
}
