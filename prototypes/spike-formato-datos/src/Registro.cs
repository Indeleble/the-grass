// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿TOML o JSON con esquema para data/? (SP-5) / Fecha: 2026-11-30
// Registro por ID en capas (base, luego cada mod): añadir, sustituir entera y parchear campos (TR-datos-006).
using System.Text.Json.Nodes;

namespace SpikeFormatoDatos;

public sealed class RegistroRecursos
{
    public sealed record Entrada(JsonObject Def, List<string> Origen);

    readonly JsonObject cabecera;
    readonly List<string> orden = [];
    readonly Dictionary<string, Entrada> entradas = [];

    public RegistroRecursos(JsonNode baseValidada)
    {
        cabecera = baseValidada.DeepClone().AsObject();
        cabecera.Remove("recursos");
        foreach (var r in baseValidada["recursos"]!.AsArray().OfType<JsonObject>())
            Poner(Id(r), r, "base");
    }

    public IReadOnlyDictionary<string, Entrada> Entradas => entradas;

    public List<string> AplicarMod(JsonNode mod)
    {
        var nombre = (string)mod["mod"]!;
        var errores = new List<string>();
        foreach (var r in Lista(mod, "anadir"))
            if (entradas.ContainsKey(Id(r))) errores.Add($"{nombre}: añadir «{Id(r)}», el ID ya existe (origen: {string.Join(", ", entradas[Id(r)].Origen)})");
            else Poner(Id(r), r, $"{nombre}:anadir");
        foreach (var r in Lista(mod, "sustituir"))
            if (!entradas.TryGetValue(Id(r), out var e)) errores.Add($"{nombre}: sustituir «{Id(r)}», el ID no existe");
            else entradas[Id(r)] = new((JsonObject)r.DeepClone(), [.. e.Origen, $"{nombre}:sustituir"]);
        foreach (var p in Lista(mod, "parchear"))
            if (!entradas.TryGetValue(Id(p), out var e)) errores.Add($"{nombre}: parchear «{Id(p)}», el ID no existe");
            else
            {
                // Parche de fusión (RFC 7396) por campo; un null quita el campo; las listas se sustituyen enteras.
                foreach (var (k, v) in p)
                    if (k == "id") continue;
                    else if (v is null) e.Def.Remove(k);
                    else e.Def[k] = v.DeepClone();
                e.Origen.Add($"{nombre}:parchear");
            }
        return errores;
    }

    // Resultado compuesto, que se vuelve a validar entero con el mismo esquema y las mismas reglas.
    public JsonNode Componer()
    {
        var o = cabecera.DeepClone().AsObject();
        o["recursos"] = new JsonArray(orden.Select(id => (JsonNode)entradas[id].Def.DeepClone()).ToArray());
        return o;
    }

    void Poner(string id, JsonObject def, string origen)
    {
        orden.Add(id);
        entradas[id] = new((JsonObject)def.DeepClone(), [origen]);
    }

    static string Id(JsonNode r) => (string)r["id"]!;
    static IEnumerable<JsonObject> Lista(JsonNode mod, string clave) => (mod[clave] as JsonArray ?? []).OfType<JsonObject>();
}
