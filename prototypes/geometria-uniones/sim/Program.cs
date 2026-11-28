// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
// Plantilla de punto de entrada: añade un `case` por experimento. "valle" es el ejemplo mínimo que usa todas las piezas.
namespace Base;

public static class Program
{
    public static int Main(string[] argv)
    {
        var a = new Args(argv);
        using var log = new Registro(a, a.Command);
        switch (a.Command)
        {
#if VALLE
            case "valle": Ejemplo.Valle(a, log); break;
#endif
            case "info": break; // only the machine header
            case "casos": ExpUniones.Casos(a, log); break;
            case "barridos": ExpUniones.Barridos(a, log); break;
            case "fino": ExpUniones.Fino(a, log); break;
            default: log.Line("commands: info casos barridos"); break;
        }
        return 0;
    }

#if VALLE
    private const bool HasValle = true;
#else
    private const bool HasValle = false;
#endif
}
