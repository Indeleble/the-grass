// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1, ampliada por spike-agua-gpu-multirresolucion (2026-11-27)
// SP-7b (2026-12-01): añade los experimentos de humedad (tablas, p8b, ladera, golpe) y los de SP-7 (p8, cpu).
using System.Diagnostics;

namespace Base;

public static class Program
{
    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        string name = a.Str("name", a.Command);
        using var log = new Registro(a, name);
        switch (a.Command)
        {
            // SP-7b, no water config
            case "tablas": ExperimentosB.TablasError(a, log); return 0;
            case "p8b": ExperimentosB.P8b(a, log); return 0;
            case "ladera": Ladera.Run(a, log); return 0;
            case "p8": Experimentos.P8(a, log); return 0;
            case "cpu": Experimentos.Cpu(a, log); return 0;
        }
        if (a.Command is "info" or "help" or "valle") { if (a.Command == "valle") Ejemplo.Valle(a, log); else log.Line("commands: tablas p8b ladera golpe p8 cpu coste fid tormenta tormenta-fid det dep valle"); return 0; }
        var c = Cfg.Load(a);
        int th = a.Int("threads", c.presupuesto.hilos_referencia);
        // Reference machine = 8 cores / 16 threads: the process is limited to the 16 logical processors of the performance cores.
        try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)c.presupuesto.mascara_afinidad; } catch { }
        log.Line($"# threads_used={th} affinity=0x{Process.GetCurrentProcess().ProcessorAffinity.ToInt64():X} unit_l={c.agua.unidad_agua_l} tile={c.agua.tamano_trozo} act_every={c.agua.activacion_cada_subpasos}");
        switch (a.Command)
        {
            case "golpe": Golpe.Run(a, c, log, th); break; // SP-7b G1
            case "coste": Escenarios.Coste(a, c, log, th); break;
            case "fid": Escenarios.Fidelidad(a, c, log, th); break;
            case "tormenta": Escenarios.TormentaCoste(a, c, log, th); break;
            case "det": Escenarios.Determinismo(a, c, log, th); break;
            default: log.Line("commands: tablas p8b ladera golpe p8 cpu coste fid tormenta det"); break;
        }
        return 0;
    }
}
