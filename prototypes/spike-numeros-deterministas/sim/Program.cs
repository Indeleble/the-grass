// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-4 ¿qué tipo real y qué funciones son deterministas y a qué coste? / Fecha: 2026-11-30
// Based on the base v1.1 entry point template.
namespace Base;

public static class Program
{
    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        // Must run before any System.Math call so the CRT never picks its FMA3 path in the "no FMA" run.
        string crt = Crt.Apply(a.Int("crt-fma", -1));
        using var log = new Registro(a, a.Command);
        log.Line($"# {crt} {Crt.Jit()}");
        var p = NumParams.Load(Path.Combine(AppContext.BaseDirectory, "params.json"));
        switch (a.Command)
        {
            case "det": Experiments.Det(p, a, log); break;
            case "coste": Experiments.Cost(p, log); break;
            case "cant": Experiments.Quantities(p, a, log); break;
            case "info": break;
            default: log.Line("commands: info det coste cant"); break;
        }
        return 0;
    }
}
