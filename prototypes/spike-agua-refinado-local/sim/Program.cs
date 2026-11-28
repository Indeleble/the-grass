// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1, ampliada por spike-agua-gpu-multirresolucion y spike-agua-subrejilla-embalses (2026-11-27)
// Pregunta: ¿subrejilla (8/4 m sobre relieve de 2 m) y embalses de nivel horizontal automáticos? Sin medidas de reloj (otra sesión mide).
using System.Diagnostics;

namespace Base;

public static class Program
{
    private const string Commands = "commands: coste fid fid-flujo tormenta tormenta-fid det editar obst muro riesgo valle detectar colonia det-rl editar-rl";

    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        string name = a.Str("name", a.Command);
        using var log = new Registro(a, name);
        if (a.Command is "info" or "help" or "valle") { if (a.Command == "valle") Ejemplo.Valle(a, log); else log.Line(Commands); return 0; }
        var c = Cfg.Load(a);
        int th = a.Int("threads", c.presupuesto.hilos_referencia);
        try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)c.presupuesto.mascara_afinidad; } catch { }
        log.Line($"# threads_used={th} affinity=0x{Process.GetCurrentProcess().ProcessorAffinity.ToInt64():X} unit_l={c.agua.unidad_agua_l} tile={c.agua.tamano_trozo} act_every={c.agua.activacion_cada_subpasos} lagos={System.Text.Json.JsonSerializer.Serialize(c.lagos)}");
        switch (a.Command)
        {
            case "coste": Escenarios.Coste(a, c, log, th); break;
            case "fid": Escenarios.Fidelidad(a, c, log, th); break;
            case "fid-flujo": Escenarios.FidFlujo(a, c, log, th); break;
            case "tormenta": Escenarios.TormentaCoste(a, c, log, th); break;
            case "tormenta-fid": Escenarios.TormentaFidelidad(a, c, log, th); break;
            case "det": Escenarios.Determinismo(a, c, log, th); break;
            case "editar": Escenarios.Editar(a, c, log, th); break;
            case "obst": Escenarios.ObstFid(a, c, log, th); break;
            case "muro": Escenarios.Muro(a, c, log, th); break;
            case "riesgo": Escenarios.Riesgo(a, c, log, th); break;
            // spike-agua-refinado-local (2026-11-28)
            case "detectar": Refinado.Detectar(a, c, log, th); break;
            case "colonia": Refinado.Colonia(a, c, log, th); break;
            case "det-rl": Refinado.DetRl(a, c, log, th); break;
            case "editar-rl": Refinado.EditarRl(a, c, log, th); break;
            default: log.Line(Commands); break;
        }
        return 0;
    }
}
