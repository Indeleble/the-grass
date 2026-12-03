// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// Ordered "key = value" lines so the three run contexts (CON, ED, EXP) can be diffed line by line.
using System.Text.Json;

namespace SpikeModHost;

public sealed class Informe
{
    readonly List<string> lineas = [];

    public void Anotar(string clave, object? valor)
    {
        var linea = $"{clave} = {valor}";
        lineas.Add(linea);
        Console.WriteLine(linea);
    }

    public void Guardar(string ruta) => File.WriteAllLines(ruta, lineas);

    public static string Breve(Exception e)
    {
        var interna = e is System.Reflection.TargetInvocationException { InnerException: { } i } ? i : e;
        var msg = interna.Message.ReplaceLineEndings(" ");
        return $"{interna.GetType().Name}: {(msg.Length > 180 ? msg[..180] + "…" : msg)}";
    }
}

public sealed record Parametros(
    int Pasos, int Calentamiento, int LlamadasTiempo, int Pasadas,
    long PresupuestoOperaciones, int GcMaxPasadas, int JoinMs)
{
    public static Parametros Leer(string ruta) =>
        JsonSerializer.Deserialize<Parametros>(File.ReadAllText(ruta),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })!;
}
