// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1 (casos de SP-2 y SP-3 añadidos el 2026-11-30)
namespace Base;

public static class Program
{
    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        using var log = new Registro(a, a.Str("tag", a.Command));
        switch (a.Command)
        {
            case "partida": Experiments.Partida(a, log); break;
            case "continuidad": Experiments.Continuidad(a, log); break;
            case "micro": Micro.Run(a, log); break;
            case "viajes": Experiments.Viajes(a, log); break;
            case "dbg":
                foreach (string o in new[] { "S", "A" })
                {
                    var sim = new Sim(Experiments.LoadParams(a), o, 50, 60, 1, false, false);
                    sim.Populate(50, 2000);
                    for (int s = 0; s < a.Int("pasos", 0); s++) sim.Step();
                    var b = sim.ExportBytes();
                    log.Line($"{o} len={b.Length} " + string.Join(' ', Enumerable.Range(0, 12).Select(k => XxHash.Hash(b.AsSpan(k * b.Length / 12, b.Length / 12), 0).ToString("x4")[..4])));
                }
                break;
            case "info": log.Line($"xxh64_selftest={XxHash.SelfTest()}"); break;
            default: log.Line("commands: info partida continuidad micro viajes"); break;
        }
        return 0;
    }
}
