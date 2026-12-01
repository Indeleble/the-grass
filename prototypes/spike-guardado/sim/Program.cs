// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
// Entry point: one `case` per measurement of the closed list (G1–G6 of the ficha).
namespace Base;

public static class Program
{
    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        using var log = new Registro(a, a.Command + (a.Str("tag", "") is { Length: > 0 } t ? "-" + t : ""));
        switch (a.Command)
        {
            case "secciones": Experimentos.Secciones(a, log); break;
            case "guardar": Experimentos.Guardar(a, log); break;
            case "fondo": Experimentos.Fondo(a, log); break;
            case "det": Experimentos.Det(a, log); break;
            case "info": break;
            default: log.Line("commands: secciones guardar fondo det info"); break;
        }
        return 0;
    }
}
