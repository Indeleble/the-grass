// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 ¿qué algoritmo, vecindad y caché sostienen las rutas de 1.000 colonos en 4 M y 16 M de celdas? / Fecha: 2026-12-03
// Entry point: generator commands of SP-1b plus one `case` per measurement of SP-6 (M1–M5; M6 is reported inside them).
using Gen;

namespace Base;

public static class Program
{
    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        using var log = new Registro(a, a.Command + (a.Str("tag", "") is { Length: > 0 } t ? "-" + t : ""));
        var p = Json.Load<P>(Json.Path_(a, "params", "params.json"));
        Override(p, a);
        log.Line($"# params: size={p.tamano_mapa_m} cauce_modo={p.tec_cauce_modo} lambda={p.tec_cauce_lambda_min_m}-{p.tec_cauce_lambda_max_m} set={a.Str("set", "")}");
        switch (a.Command)
        {
            case "gen": Experiments.Gen(a, p, log); break;
            case "rutas-micro": Rutas.Bench.Micro(a, p, log); break;
            case "rutas-campo": Rutas.Bench.Campo(a, p, log); break;
            case "rutas-conect": Rutas.Bench.Conect(a, p, log); break;
            case "rutas-jornada": Rutas.Bench.Jornada(a, p, log); break;
            case "rutas-hilos": Rutas.Bench.Hilos(a, p, log); break;
            case "rutasb-micro": Rutas.Bench2.Micro(a, p, log); break;
            case "rutasb-dia": Rutas.Bench2.Dia(a, p, log); break;
            case "rutasb-guardar": Rutas.Bench2.Guardar(a, p, log); break;
            case "rutasc-campos": Rutas.Bench2.Campos(a, p, log); break;   // SP-6c
            default: log.Line("commands: gen rutas-micro rutas-campo rutas-conect rutas-jornada rutas-hilos"); break;
        }
        return 0;
    }

    static void Override(P p, Args a)
    {
        if (a.Flag("size")) p.tamano_mapa_m = a.Dbl("size", p.tamano_mapa_m);
        foreach (var kv in a.Str("set", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = kv.Split('='); var prop = typeof(P).GetProperty(parts[0]) ?? throw new ArgumentException("unknown param " + parts[0]);
            prop.SetValue(p, Convert.ChangeType(parts[1], prop.PropertyType, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
