// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Diagnostics;
using System.Globalization;

namespace Spike;

public static class Program
{
    private static StreamWriter? _out;

    public static void Log(string s)
    {
        Console.WriteLine(s);
        _out?.WriteLine(s);
        _out?.Flush();
    }

    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        string cfg = a.Str("config", Path.Combine(AppContext.BaseDirectory, "params.json"));
        var p = Params.Load(cfg);
        string? outPath = a.Str("out", "");
        if (outPath.Length > 0) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!); _out = new StreamWriter(outPath, false); }
        Log($"# SpikeSim {a.Command} {string.Join(' ', argv.Skip(1))}");
        Log($"# {DateTime.Now:yyyy-MM-dd HH:mm} threads={Environment.ProcessorCount} runtime={Environment.Version} server_gc={System.Runtime.GCSettings.IsServerGC}");
        switch (a.Command)
        {
            case "gen": Experiments.Gen(a, p); break;
            case "mem": Experiments.Mem(a, p); break;
            case "water": Experiments.WaterRun(a, p); break;
            case "det": Experiments.Determinism(a, p); break;
            case "mass": Experiments.MassAndStability(a, p); break;
            case "settle": Experiments.Settle(a, p); break;
            case "quant": Experiments.Quantization(a, p); break;
            case "net": Experiments.Network(a, p); break;
            case "roads": Roads.Run(a, p); break;
            case "chan": Experiments.Channel(a, p); break;
            default: Log("commands: gen mem water det mass settle quant net roads"); break;
        }
        _out?.Dispose();
        return 0;
    }

    public static double MedianOf(List<double> v) { var s = v.OrderBy(x => x).ToList(); return s.Count == 0 ? 0 : s[s.Count / 2]; }
    public static string F(double v, string fmt = "0.###") => v.ToString(fmt, CultureInfo.InvariantCulture);
}
