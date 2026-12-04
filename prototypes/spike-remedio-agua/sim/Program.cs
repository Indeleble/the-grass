// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) canales de cara y obras hidráulicas en el solver / Fecha: 2026-12-03
// Usage: dotnet Canales.dll <linea|conducto|compuerta|fuentes|pozos|det> [--out file] [--threads n]
namespace Canales;

public static class Program
{
    public static int Main(string[] argv)
    {
        string cmd = argv.Length > 0 ? argv[0] : "help";
        string? Opt(string k) { int i = Array.IndexOf(argv, "--" + k); return i >= 0 && i + 1 < argv.Length ? argv[i + 1] : null; }
        var c = Cfg.Load(Opt("config") ?? Path.Combine(AppContext.BaseDirectory, "canales.params.json"));
        int th = int.Parse(Opt("threads") ?? "16");
        if (Opt("unit") is string un) c.agua.unidad_agua_l = float.Parse(un, System.Globalization.CultureInfo.InvariantCulture); // S-7f: water unit (L)
        CanalWater.Rem = Remedies.Parse(Opt("rem")); Gates.BoostR = c.agua.retardo_r; // S-7f
        using var log = new Log(Opt("out"));
        log.Line($"# canales {cmd} threads={th} dotnet={Environment.Version} cpus={Environment.ProcessorCount} os={Environment.OSVersion} rem=[{CanalWater.Rem}] unit_l={c.agua.unidad_agua_l}");
        switch (cmd)
        {
            case "linea": Escenarios.SinRef = argv.Contains("--sin-ref"); if (Opt("opts") is string o) Escenarios.Opts = o.Split(','); Escenarios.RunLinea(c, log, th); break;
            case "coste": CosteCpu.RunCoste(c, log, th); break;
            case "detcoste": CosteCpu.RunDet(c, log); break;
            case "conducto": Escenarios.RunConducto(c, log, th); break;
            case "compuerta": Escenarios.RunCompuerta(c, log, th); break;
            case "fuentes": Fuentes.RunAll(c, log); break;
            case "pozos": Fuentes.RunPozos(c, log); break;
            case "det": Escenarios.RunDet(c, log); break;
            // S-7c: libre --which rectas|arcos|ca39|det|recalculo [--opts S,U,EM,EMf]
            case "libre":
                {
                    string w = Opt("which") ?? "rectas"; var opts = (Opt("opts") ?? "S,U,EM,EMf").Split(',');
                    if (w == "ca39") Libre.Ca39(c, log);
                    else if (w == "det") Libre.RunDet(c, log);
                    else if (w == "recalculo") Libre.RunRecalculo(c, log);
                    else Libre.RunBatch(c, log, th, w, opts);
                    break;
                }
            // S-7e: gate --which s1|s2|sk|det
            case "gate":
                {
                    string w = Opt("which") ?? "s1";
                    if (w == "s1") Gates.RunS1(c, log, th); else if (w == "s2") Gates.RunS2(c, log, th); else if (w == "sk") Gates.RunSK(c, log, th); else if (w == "debug") Gates.Debug(c, log); else Gates.RunDet(c, log);
                    break;
                }
            // S-7f: estab --which iso|set|det|one [--name DA --alpha 0.85]
            case "estab":
                {
                    string w = Opt("which") ?? "iso"; Estabilidad.Trace = argv.Contains("--trace");
                    if (w == "replica")
                    {
                        var ic = System.Globalization.CultureInfo.InvariantCulture;
                        Estabilidad.Replica(c, log, int.Parse(Opt("nx") ?? "20"), int.Parse(Opt("ny") ?? "20"), float.Parse(Opt("alpha") ?? "0.85", ic), argv.Contains("--int"), double.Parse(Opt("theta") ?? "1", ic), int.Parse(Opt("min") ?? "240"));
                    }
                    else if (w == "iso") Estabilidad.RunIso(c, log, th); else if (w == "set") Estabilidad.RunSet(c, log, th); else if (w == "det") Estabilidad.RunDet(c, log);
                    else Estabilidad.RunOne(c, log, Opt("name") ?? "DA", float.Parse(Opt("alpha") ?? "0.85", System.Globalization.CultureInfo.InvariantCulture), th);
                    break;
                }
            default: log.Line("commands: linea conducto compuerta fuentes pozos det gate"); break;
        }
        return 0;
    }
}
