// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Entry point: one `case` per measurement of the closed list (M1–M10 of the ficha).
using System.Diagnostics;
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
        log.Line($"# params: size={p.tamano_mapa_m} radio_curva_min={p.tec_radio_curva_min_m} factor_caida={p.tec_factor_caida_terraza} cauce_modo={p.tec_cauce_modo} lambda={p.tec_cauce_lambda_min_m}-{p.tec_cauce_lambda_max_m} nopalera={p.tec_nopalera_modo} drenaje={p.tec_drenaje_modo} set={a.Str("set", "")} hw_intrinsics={Environment.GetEnvironmentVariable("DOTNET_EnableHWIntrinsic") ?? "default"}");
        switch (a.Command)
        {
            case "gen": Experiments.Gen(a, p, log); break;
            case "tiempo": Experiments.Tiempo(a, p, log); break;
            case "det": Experiments.Det(a, p, log); break;
            case "trozo": Experiments.Trozo(a, p, log); break;
            case "garantias": Experiments.Garantias(a, p, log); break;
            case "ca05g": Experiments.Ca05g(a, p, log); break;
            case "nopalera": Experiments.Nopalera(a, p, log); break;
            case "info": break;
            default: log.Line("commands: gen tiempo det trozo garantias ca05g info"); break;
        }
        return 0;
    }

    static void Override(P p, Args a)
    {
        if (a.Flag("size")) p.tamano_mapa_m = a.Dbl("size", p.tamano_mapa_m);
        if (a.Flag("radio")) p.tec_radio_curva_min_m = a.Dbl("radio", p.tec_radio_curva_min_m);
        if (a.Flag("factor")) p.tec_factor_caida_terraza = a.Dbl("factor", p.tec_factor_caida_terraza);
        // SP-1b: --set key=value,key=value (any property of P)
        foreach (var kv in a.Str("set", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = kv.Split('='); var prop = typeof(P).GetProperty(parts[0]) ?? throw new ArgumentException("unknown param " + parts[0]);
            prop.SetValue(p, Convert.ChangeType(parts[1], prop.PropertyType, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
