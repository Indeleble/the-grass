// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// Part 5: data layers (base, then each data mod) with add / replace / patch (RFC 7396), validated with JsonSchema.Net.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;

namespace SpikeModHost;

public static class Datos
{
    static readonly JsonDocumentOptions Jsonc = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    sealed record Entrada(JsonObject Valor, string Origen);

    public static void Ejecutar(string dirDatos, string dirMods, Informe inf)
    {
        try
        {
            var esquemaEntrada = JsonSchema.FromText(File.ReadAllText(Path.Combine(dirDatos, "esquemas", "recurso.schema.json")));
            var esquemaMod = JsonSchema.FromText(File.ReadAllText(Path.Combine(dirDatos, "esquemas", "recursos-mod.schema.json")));
            inf.Anotar("M11.jsonschema", $"{typeof(JsonSchema).Assembly.GetName().Version} ctx={Cargador.Ctx(typeof(JsonSchema).Assembly)}");

            foreach (var mods in new[] { new[] { "datos_ok" }, new[] { "datos_malo" } })
            {
                var errores = new List<string>();
                var registro = Componer(dirDatos, dirMods, mods, esquemaEntrada, esquemaMod, errores);
                var etiqueta = string.Join("+", mods);
                foreach (var (id, e) in registro)
                    inf.Anotar($"M11.{etiqueta}.{id}", $"origen={e.Origen}; {e.Valor.ToJsonString()}");
                inf.Anotar($"M11.{etiqueta}.errores", errores.Count == 0 ? "ninguno" : string.Join(" | ", errores));
                inf.Anotar($"M11.{etiqueta}.hash", errores.Count == 0 ? Hash(registro) : "-");
            }
        }
        catch (Exception e) { inf.Anotar("M11.error", Informe.Breve(e)); }
    }

    static List<(string Id, Entrada E)> Componer(string dirDatos, string dirMods, string[] mods,
        JsonSchema esquemaEntrada, JsonSchema esquemaMod, List<string> errores)
    {
        var registro = new List<(string Id, Entrada E)>();
        int Indice(string id) => registro.FindIndex(x => x.Id == id);

        var baseArchivo = "data/recursos.jsonc";
        var raiz = JsonNode.Parse(File.ReadAllText(Path.Combine(dirDatos, "recursos.jsonc")), null, Jsonc)!;
        foreach (var r in raiz["recursos"]!.AsArray().OfType<JsonObject>())
        {
            Validar(esquemaEntrada, r, baseArchivo, errores);
            registro.Add((r["id"]!.GetValue<string>(), new Entrada((JsonObject)r.DeepClone(), "base")));
        }

        foreach (var mod in mods)
        {
            var archivo = $"mods/{mod}/datos/recursos.jsonc";
            var doc = JsonNode.Parse(File.ReadAllText(Path.Combine(dirMods, mod, "datos", "recursos.jsonc")), null, Jsonc)!;
            if (!Validar(esquemaMod, doc, archivo, errores)) continue;
            var ops = doc["operaciones"]!.AsArray();
            for (var i = 0; i < ops.Count; i++)
            {
                var op = ops[i]!.AsObject();
                var clave = $"{archivo}:/operaciones/{i}";
                switch (op["op"]!.GetValue<string>())
                {
                    case "anadir":
                    {
                        var e = (JsonObject)op["entrada"]!.DeepClone();
                        var id = e["id"]!.GetValue<string>();
                        if (Indice(id) >= 0) { errores.Add($"{clave}: anadir con ID existente «{id}»"); break; }
                        if (Validar(esquemaEntrada, e, clave, errores)) registro.Add((id, new Entrada(e, mod)));
                        break;
                    }
                    case "sustituir":
                    {
                        var e = (JsonObject)op["entrada"]!.DeepClone();
                        var id = e["id"]!.GetValue<string>();
                        var idx = Indice(id);
                        if (idx < 0) { errores.Add($"{clave}: sustituir un ID que no existe «{id}»"); break; }
                        if (Validar(esquemaEntrada, e, clave, errores)) registro[idx] = (id, new Entrada(e, mod));
                        break;
                    }
                    default:
                    {
                        var id = op["id"]!.GetValue<string>();
                        var idx = Indice(id);
                        if (idx < 0) { errores.Add($"{clave}: parchear un ID que no existe «{id}»"); break; }
                        var e = (JsonObject)MergePatch(registro[idx].E.Valor, op["parche"])!;
                        if (Validar(esquemaEntrada, e, clave, errores)) registro[idx] = (id, new Entrada(e, mod));
                        break;
                    }
                }
            }
        }
        return registro;
    }

    // RFC 7396: objects merge recursively, null removes, anything else (lists included) replaces whole.
    static JsonNode? MergePatch(JsonNode? destino, JsonNode? parche)
    {
        if (parche is not JsonObject p) return parche?.DeepClone();
        var resultado = destino is JsonObject d ? (JsonObject)d.DeepClone() : new JsonObject();
        foreach (var (k, v) in p)
        {
            if (v is null) resultado.Remove(k);
            else resultado[k] = MergePatch(resultado[k], v);
        }
        return resultado;
    }

    static bool Validar(JsonSchema esquema, JsonNode nodo, string archivo, List<string> errores)
    {
        var r = esquema.Evaluate(nodo, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (r.IsValid) return true;
        foreach (var d in r.Details.Where(d => d.Errors is { Count: > 0 }))
            foreach (var (k, v) in d.Errors!)
                errores.Add($"{archivo}{d.InstanceLocation}: {k}: {v}");
        return false;
    }

    static string Hash(List<(string Id, Entrada E)> registro)
    {
        var texto = string.Join("\n", registro.Select(x => x.E.Valor.ToJsonString()));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)))[..16];
    }
}
