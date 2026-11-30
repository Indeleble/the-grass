// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿TOML o JSON con esquema para data/? (SP-5) / Fecha: 2026-11-30
// Validación: JSON Schema (opciones A y C), modelo tipado de la BCL (opción B), reglas comunes y convención _mundo.
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Json.Schema;

namespace SpikeFormatoDatos;

public sealed record Carga<T>(T? Modelo, JsonNode? Arbol, List<ErrorDatos> Errores);

public sealed class Esquema(JsonSchema esquema, JsonNode texto, string archivo)
{
    public JsonNode Texto { get; } = texto;
    public string Archivo { get; } = archivo;

    public static Esquema Cargar(string ruta)
    {
        var t = File.ReadAllText(ruta);
        return new Esquema(JsonSchema.FromText(t), JsonNode.Parse(t)!, Path.GetFileName(ruta));
    }

    public List<ErrorDatos> Validar(JsonNode arbol, Documento doc)
    {
        var r = esquema.Evaluate(arbol, new EvaluationOptions { OutputFormat = OutputFormat.Hierarchical });
        if (r.IsValid) return [];
        return Fallos(r).SelectMany(d => d.Errors!.Select(e => doc.Error(d.InstanceLocation.ToString(), $"{e.Key}: {e.Value}")))
            .DistinctBy(e => e.ToString()).ToList();
    }

    // Solo los nodos que hacen fallar a su padre: que no cumpla el `if` de un if/then no es un error.
    static IEnumerable<EvaluationResults> Fallos(EvaluationResults n)
    {
        if (n.IsValid || n.EvaluationPath.ToString().EndsWith("/if", StringComparison.Ordinal)) yield break;
        if (n.Errors is { Count: > 0 }) yield return n;
        foreach (var hijo in n.Details ?? []) foreach (var f in Fallos(hijo)) yield return f;
    }
}

public static class Reglas
{
    // Lo que JSON Schema no expresa: referencias dentro del archivo e IDs únicos (comunes a A, B y C).
    public static List<ErrorDatos> Recursos(JsonNode arbol, Documento doc)
    {
        var errores = new List<ErrorDatos>();
        var etiquetas = (arbol["etiquetas"] as JsonArray ?? []).Select(Texto).ToHashSet();
        var vistos = new HashSet<string>();
        var recursos = arbol["recursos"] as JsonArray ?? [];
        for (var i = 0; i < recursos.Count; i++)
        {
            var id = Texto(recursos[i]?["id"]);
            if (id is not null && !vistos.Add(id)) errores.Add(doc.Error($"/recursos/{i}/id", $"ID duplicado «{id}»"));
            var propias = recursos[i]?["etiquetas"] as JsonArray ?? [];
            for (var j = 0; j < propias.Count; j++)
                if (Texto(propias[j]) is { } e && !etiquetas.Contains(e))
                    errores.Add(doc.Error($"/recursos/{i}/etiquetas/{j}", $"etiqueta no declarada «{e}»"));
        }
        return errores;
    }

    // Opción B: lo que en A y C hace el esquema, aquí en código.
    static readonly HashSet<string> Unidades = ["m3", "kg", "l", "pieza"];
    static readonly Regex IdValido = new("^[a-z][a-z0-9_]*$");

    public static List<ErrorDatos> RecursosTipados(ArchivoRecursos m, Documento doc)
    {
        var errores = new List<ErrorDatos>();
        for (var i = 0; i < m.Recursos.Count; i++)
        {
            var r = m.Recursos[i];
            if (!IdValido.IsMatch(r.Id)) errores.Add(doc.Error($"/recursos/{i}/id", $"ID no válido «{r.Id}» (ASCII en minúsculas)"));
            if (!Unidades.Contains(r.Unidad)) errores.Add(doc.Error($"/recursos/{i}/unidad", $"unidad fuera del conjunto cerrado «{r.Unidad}»"));
            if (r.MasaPorUnidadKg <= 0) errores.Add(doc.Error($"/recursos/{i}/masa_por_unidad_kg", "masa por unidad ≤ 0"));
            else if (r.Unidad == "kg" && r.MasaPorUnidadKg != 1) errores.Add(doc.Error($"/recursos/{i}/masa_por_unidad_kg", "en kg la masa por unidad es 1"));
        }
        return errores;
    }

    static string? Texto(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}

public static class Cargador
{
    // Opciones A (JSONC) y C (TOML): lector -> migración -> esquema -> reglas -> modelo tipado.
    public static Carga<T> ConEsquema<T>(ILector lector, string ruta, Esquema esquema,
        Func<JsonNode, Documento, List<ErrorDatos>>? reglas = null, bool migrar = true)
    {
        var doc = lector.Leer(ruta);
        if (doc.ErroresSintaxis.Count > 0) return new(default, null, doc.ErroresSintaxis);
        var arbol = migrar ? Migraciones.Migrar(doc.Raiz!) : doc.Raiz!;
        var errores = esquema.Validar(arbol, doc);
        if (reglas is not null) errores.AddRange(reglas(arbol, doc));
        return errores.Count > 0 ? new(default, arbol, errores) : new(arbol.Deserialize<T>(Json.Opciones), arbol, errores);
    }

    // Opción B (solo JSONC y BCL): System.Text.Json directo al modelo tipado y reglas en código.
    public static Carga<ArchivoRecursos> RecursosTipado(string ruta)
    {
        var doc = new LectorJsonc().Leer(ruta); // solo para traducir índices a IDs y dar líneas en las reglas
        try
        {
            var m = JsonSerializer.Deserialize<ArchivoRecursos>(File.ReadAllText(ruta), Json.Opciones)!;
            var errores = Reglas.RecursosTipados(m, doc);
            errores.AddRange(Reglas.Recursos(doc.Raiz!, doc));
            return new(errores.Count == 0 ? m : null, doc.Raiz, errores);
        }
        catch (JsonException e)
        {
            var puntero = Claves.PunteroDesdeRutaStj(e.Path);
            var clave = doc.Raiz is null ? e.Path ?? "" : Claves.Legible(doc.Raiz, puntero);
            return new(null, null, [new(doc.Archivo, clave, (int?)e.LineNumber + 1, e.Message)]);
        }
    }
}

public static class Migraciones
{
    public const int VersionRecursos = 2;

    // Pasos sobre el árbol genérico: no dependen del formato. Solo para el archivo de recursos.
    static readonly Dictionary<int, Action<JsonObject>> Pasos = new() { [1] = V1aV2 };

    public static JsonNode Migrar(JsonNode raiz)
    {
        if (raiz is not JsonObject o || o["recursos"] is null || o["version_esquema"] is not JsonValue v
            || !v.TryGetValue<int>(out var version)) return raiz;
        while (version < VersionRecursos && Pasos.TryGetValue(version, out var paso))
        {
            paso(o);
            o["version_esquema"] = ++version;
        }
        return o;
    }

    // v1 llamaba `masa_kg` a la masa por unidad.
    static void V1aV2(JsonObject o)
    {
        foreach (var r in o["recursos"]!.AsArray().OfType<JsonObject>())
            if (r.TryGetPropertyValue("masa_kg", out var masa))
            {
                r.Remove("masa_kg");
                r["masa_por_unidad_kg"] = masa;
            }
    }
}

public static class ConvencionMundo
{
    // N-A1 (a): todo campo numérico declara x-clase en el esquema; `_mundo` en el nombre ⇔ x-clase = mundo.
    public static List<ErrorDatos> Comprobar(Esquema esquema)
    {
        var errores = new List<ErrorDatos>();
        Recorrer(esquema.Texto, "");
        return errores;

        void Recorrer(JsonNode? n, string ruta)
        {
            if (n is JsonObject o)
            {
                if (o["properties"] is JsonObject props)
                    foreach (var (nombre, sub) in props) Campo(nombre, sub as JsonObject, $"{ruta}/properties/{nombre}");
                foreach (var (k, v) in o) Recorrer(v, $"{ruta}/{k}");
            }
            else if (n is JsonArray a)
                for (var i = 0; i < a.Count; i++) Recorrer(a[i], $"{ruta}/{i}");
        }

        void Campo(string nombre, JsonObject? sub, string ruta)
        {
            var mundo = nombre.EndsWith("_mundo", StringComparison.Ordinal);
            if (sub is null || !EsNumerico(sub))
            {
                if (mundo) errores.Add(new(esquema.Archivo, ruta, null, $"«{nombre}»: sufijo _mundo en un campo no numérico"));
                return;
            }
            var clase = sub["x-clase"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
            var flujo = sub["x-flujo"] is JsonValue f && f.TryGetValue<bool>(out var b) && b;
            if (clase is null) errores.Add(new(esquema.Archivo, ruta, null, $"«{nombre}»: campo numérico sin x-clase (natural | mundo)"));
            else if (clase is not ("natural" or "mundo")) errores.Add(new(esquema.Archivo, ruta, null, $"«{nombre}»: x-clase desconocida «{clase}»"));
            else if (clase == "mundo" && !mundo) errores.Add(new(esquema.Archivo, ruta, null, $"«{nombre}»: x-clase mundo sin sufijo _mundo"));
            else if (clase == "natural" && mundo) errores.Add(new(esquema.Archivo, ruta, null, $"«{nombre}»: sufijo _mundo con x-clase natural"));
            if (clase == "mundo" && flujo) errores.Add(new(esquema.Archivo, ruta, null, $"«{nombre}»: un campo de mundo no es un flujo (k no se aplica)"));
        }

        static bool EsNumerico(JsonObject s)
        {
            var tipo = s["type"] is JsonValue t && t.TryGetValue<string>(out var x) ? x : null;
            return tipo is "number" or "integer"
                || (tipo == "array" && s["items"] is JsonObject it && it["type"] is JsonValue ti
                    && ti.TryGetValue<string>(out var y) && y is "number" or "integer");
        }
    }
}
