// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1, ampliada por spike-agua-gpu-multirresolucion (2026-11-27)
// Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)?
using System.Globalization;
using Godot;

namespace SpikeGodot;

/// <summary>
/// Scene root. User args after "--" are key=value. With bench=gpu it runs GpuBench (mode=cost|storm|equiv|det) and quits; otherwise
/// the base template scene (terrain, light, orbit camera, optional capture).
/// </summary>
public partial class Main : Node3D
{
    private static readonly Dictionary<string, string> Args = new();
    private static StreamWriter? _out;

    public static string Arg(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;
    public static double ArgD(string k, double d) => Args.TryGetValue(k, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : d;

    public static void Log(string s) { GD.Print(s); _out?.WriteLine(s); _out?.Flush(); }

    public override async void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string outPath = Arg("out", "");
        if (outPath.Length > 0) _out = new StreamWriter(outPath, false);
        Log($"# godot={Engine.GetVersionInfo()["string"]} driver={RenderingServer.GetCurrentRenderingDriverName()} video_adapter='{RenderingServer.GetVideoAdapterName()}' dotnet={System.Environment.Version} args={string.Join(' ', Args.Select(kv => kv.Key + '=' + kv.Value))}");

        string bench = Arg("bench", "");
        if (bench == "humedad")
        {
            // SP-7b: local-device bench of the moisture kernels (N3, N4, T3), then quit
            try { HumedadBench.Run(Log); } catch (Exception e) { Log("ERROR " + e); }
            _out?.Dispose();
            GetTree().Quit();
            return;
        }
        if (bench is "gpu" or "render")
        {
            var argv = new List<string> { bench };
            foreach (var kv in Args) { argv.Add("--" + kv.Key); argv.Add(kv.Value); }
            if (!Args.ContainsKey("config")) { argv.Add("--config"); argv.Add(ProjectSettings.GlobalizePath("res://../sim/agua.params.json")); }
            if (!Args.ContainsKey("valle")) { argv.Add("--valle"); argv.Add(ProjectSettings.GlobalizePath("res://../sim/valle/valle.params.json")); }
            var ba = new Base.Args(argv.ToArray());
            if (bench == "render")
            {
                try { RenderBench.Start(this, ba, Base.Cfg.Load(ba), Log); }
                catch (Exception e) { Log("ERROR " + e); _out?.Dispose(); GetTree().Quit(); }
                return;
            }
            try { GpuBench.Run(ba, Base.Cfg.Load(ba), Log); }
            catch (Exception e) { Log("ERROR " + e); }
            _out?.Dispose();
            GetTree().Quit();
            return;
        }

        int n = (int)ArgD("size", 512), seed = (int)ArgD("seed", 1);
        float cell = (float)ArgD("cell", 2), amp = (float)ArgD("amp", 30);
        var heights = TerrainView.MakeHeights(n, cell, seed, amp);
        var terrain = new TerrainView();
        AddChild(terrain);
        terrain.Build(heights, n, cell);

        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0), ShadowEnabled = true });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.75f, 0.82f, 0.9f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.4f } });
        var cam = new OrbitCamera { Target = new Vector3(n * cell * 0.5f, amp * 0.3f, n * cell * 0.5f), Distance = n * cell * 0.9f };
        AddChild(cam);

        string capture = Arg("capture", "");
        if (capture.Length > 0)
        {
            await Capture.SaveAfterFrames(this, capture, (int)ArgD("frames", 4));
            Log($"captured {capture}");
            _out?.Dispose();
            GetTree().Quit();
        }
        else Log($"scene ready vertices={n * n} (headless smoke test: pass --quit-after N)");
    }
}
