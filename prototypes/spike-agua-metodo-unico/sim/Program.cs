// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
using System.Diagnostics;
using System.Globalization;

namespace SpikeAgua;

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
        string outPath = a.Str("out", "");
        if (outPath.Length > 0) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!); _out = new StreamWriter(outPath, false); }
        int threads = a.Int("threads", p.presupuesto.hilos_referencia);
        if (a.Flag("unit")) p.agua.unidad_agua_l = (float)a.Dbl("unit", p.agua.unidad_agua_l);
        if (a.Flag("tol")) p.implicito.tolerancia_cg = (float)a.Dbl("tol", p.implicito.tolerancia_cg);
        if (a.Flag("picard")) p.implicito.iteraciones_picard = a.Int("picard", p.implicito.iteraciones_picard);
        if (a.Flag("maxcg")) p.implicito.max_iteraciones_cg = a.Int("maxcg", p.implicito.max_iteraciones_cg);
        ApplyAffinity(p, threads);
        Log($"# SpikeAgua {a.Command} {string.Join(' ', argv.Skip(1))}");
        Log($"# {DateTime.Now:yyyy-MM-dd HH:mm} logical_processors={Environment.ProcessorCount} threads_used={threads} affinity=0x{Process.GetCurrentProcess().ProcessorAffinity.ToInt64():X} runtime={Environment.Version} server_gc={System.Runtime.GCSettings.IsServerGC}");
        switch (a.Command)
        {
            case "fid": Scenarios.Fidelity(a, p, threads); break;
            case "charca": Scenarios.Charca(a, p, threads); break;
            case "embalse": Scenarios.Embalse(a, p, threads); break;
            case "cost": Scenarios.Cost(a, p, threads); break;
            case "settle": Settle.Run(a, p, threads); break;
            case "int": IntegerScenarios.Run(a, p, threads); break;
            case "storm": StormScenarios.Run(a, p, threads); break;
            default: Log("commands: fid charca embalse cost settle int storm"); break;
        }
        _out?.Dispose();
        return 0;
    }

    private static void ApplyAffinity(Params p, int threads)
    {
        // Reference machine = 8 cores / 16 threads: the process is limited to the 16 logical processors of the performance cores.
        try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)p.presupuesto.mascara_afinidad; } catch { }
    }

    public static double MedianOf(List<double> v) { var s = v.OrderBy(x => x).ToList(); return s.Count == 0 ? 0 : s[s.Count / 2]; }
    public static string F(double v, string fmt = "0.###") => v.ToString(fmt, CultureInfo.InvariantCulture);
}
