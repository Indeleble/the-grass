// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1, ampliada por spike-agua-gpu-multirresolucion (2026-11-27)
// Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)?
using System.Diagnostics;

namespace Base;

public static class Program
{
    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        string name = a.Str("name", a.Command);
        using var log = new Registro(a, name);
        if (a.Command is "info" or "help" or "valle") { if (a.Command == "valle") Ejemplo.Valle(a, log); else log.Line("commands: coste fid tormenta tormenta-fid det dep valle"); return 0; }
        var c = Cfg.Load(a);
        int th = a.Int("threads", c.presupuesto.hilos_referencia);
        // Reference machine = 8 cores / 16 threads: the process is limited to the 16 logical processors of the performance cores.
        try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)c.presupuesto.mascara_afinidad; } catch { }
        log.Line($"# threads_used={th} affinity=0x{Process.GetCurrentProcess().ProcessorAffinity.ToInt64():X} unit_l={c.agua.unidad_agua_l} tile={c.agua.tamano_trozo} act_every={c.agua.activacion_cada_subpasos} multires={System.Text.Json.JsonSerializer.Serialize(c.multires)}");
        switch (a.Command)
        {
            case "coste": Escenarios.Coste(a, c, log, th); break;
            case "fid": Escenarios.Fidelidad(a, c, log, th); break;
            case "tormenta": Escenarios.TormentaCoste(a, c, log, th); break;
            case "tormenta-fid": Escenarios.TormentaFidelidad(a, c, log, th); break;
            case "det": Escenarios.Determinismo(a, c, log, th); break;
            case "dep": Depresiones.Run(a, c, log, th); break;
            case "acequia": AcequiaScenario.Run(a, c, log); break; // spike-agua-cfl-local-acequias (part 4)
            default: log.Line("commands: coste fid tormenta tormenta-fid det dep valle"); break;
        }
        return 0;
    }
}
