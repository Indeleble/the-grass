// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Globalization;
using Godot;

namespace SpikeGodot;

public static class U
{
    public static readonly Dictionary<string, string> Args = new();
    private static StreamWriter? _out;
    public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static void Init()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string o = S("out", "");
        if (o.Length > 0) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(o))!); _out = new StreamWriter(o, false); }
    }
    public static string S(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;
    public static double D(string k, double d) => Args.TryGetValue(k, out var v) ? double.Parse(v, Inv) : d;
    public static int I(string k, int d) => (int)D(k, d);
    public static string F(double v, string f = "0.000") => v.ToString(f, Inv);
    /// <summary>Resources only referenced by RenderingServer RIDs must stay alive: the C# GC would free them (finding of the smoke run).</summary>
    public static readonly List<GodotObject> KeepAlive = new();
    public static T Keep<T>(T o) where T : GodotObject { KeepAlive.Add(o); return o; }
    public static void Log(string s) { GD.Print(s); _out?.WriteLine(s); _out?.Flush(); }
    public static void Close() { _out?.Dispose(); _out = null; }

    /// <summary>Stable hash (splitmix64) of an id: every per-instance variation comes from here, never from a generator.</summary>
    public static ulong Hash(ulong x) { x += 0x9E3779B97F4A7C15; x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9; x = (x ^ (x >> 27)) * 0x94D049BB133111EB; return x ^ (x >> 31); }
    public static float Hf(ulong id, int salt) => (Hash(id * 0x100000001B3UL + (ulong)salt) >> 40) / (float)(1 << 24);

    public static double Pct(List<double> sorted, double p) => sorted.Count == 0 ? double.NaN : sorted[Math.Min(sorted.Count - 1, (int)Math.Ceiling(p * sorted.Count) - 1 < 0 ? 0 : (int)Math.Ceiling(p * sorted.Count) - 1)];
    public static double Med(List<double> v) { var s = v.OrderBy(x => x).ToList(); return s.Count == 0 ? double.NaN : s[s.Count / 2]; }
    public static double P99(List<double> v) { var s = v.OrderBy(x => x).ToList(); return Pct(s, 0.99); }
}

/// <summary>One measurement window: per-frame GPU of the SubViewport, engine CPU, own CPU work and wall time.</summary>
public sealed class Window
{
    public readonly List<double> Gpu = new(), EngCpu = new(), Own = new(), Wall = new(), FrameGpu = new();
    public double Prims, Draws, Objects;
}

public sealed class Summary
{
    public string Label = "";
    public List<Window> Passes = new();
    public double GpuMed => U.Med(Passes.Select(p => U.Med(p.Gpu)).ToList());
    public double GpuP99 => U.P99(Passes.SelectMany(p => p.Gpu).ToList());
    public double OwnMed => U.Med(Passes.Select(p => U.Med(p.Own)).ToList());
    public double OwnP99 => U.P99(Passes.SelectMany(p => p.Own).ToList());
    public double EngMed => U.Med(Passes.Select(p => U.Med(p.EngCpu)).ToList());
    public double EngP99 => U.P99(Passes.SelectMany(p => p.EngCpu).ToList());
    public double FrameGpuMed => U.Med(Passes.Select(p => U.Med(p.FrameGpu)).ToList());
    public double FrameGpuP99 => U.P99(Passes.SelectMany(p => p.FrameGpu).ToList());
    public double WallMed => U.Med(Passes.Select(p => U.Med(p.Wall)).ToList());
    public string GpuRange => $"{U.F(Passes.Min(p => U.Med(p.Gpu)))}-{U.F(Passes.Max(p => U.Med(p.Gpu)))}";
}
