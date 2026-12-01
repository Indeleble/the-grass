// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using System.Globalization;
using Godot;

namespace SpikeGodot;

/// <summary>
/// Scene root: builds a heightfield terrain, a light and an orbit camera. User args after "--" are key=value:
///   size=512 cell=2 seed=1 amp=30 capture=path.png frames=4 out=log.txt
/// With capture= it saves one image and quits (needs a window; the headless renderer produces no image).
/// Without capture and with --quit-after N the same scene runs headless as a smoke test.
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
        Log($"# godot={Engine.GetVersionInfo()["string"]} driver={RenderingServer.GetCurrentRenderingDriverName()} dotnet={System.Environment.Version} args={string.Join(' ', Args.Select(kv => kv.Key + '=' + kv.Value))}");

        if (Arg("bench", "") == "humedad")
        {
            // SP-7: GPU bench of the moisture kernel, then quit
            try { HumedadBench.Run(Log); } catch (Exception e) { Log("ERROR " + e); }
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
