// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿TOML o JSON con esquema para data/? (SP-5) / Fecha: 2026-11-30
// Lectores de JSONC y TOML a un árbol común (JsonNode) con un mapa puntero → línea.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tomlyn;
using Tomlyn.Model;
using Tomlyn.Syntax;

namespace SpikeFormatoDatos;

public sealed record ErrorDatos(string Archivo, string Clave, int? Linea, string Motivo)
{
    public override string ToString() => $"{Archivo}:{Linea?.ToString() ?? "?"} [{Clave}] {Motivo}";
}

public sealed class Documento(string archivo, JsonNode? raiz, Dictionary<string, int> lineas, List<ErrorDatos> erroresSintaxis)
{
    public string Archivo { get; } = archivo;
    public JsonNode? Raiz { get; set; } = raiz;
    public List<ErrorDatos> ErroresSintaxis { get; } = erroresSintaxis;

    public int? Linea(string puntero)
    {
        var p = puntero;
        while (true)
        {
            if (lineas.TryGetValue(p, out var l)) return l;
            if (p.Length == 0) return null;
            p = p[..p.LastIndexOf('/')];
        }
    }

    public ErrorDatos Error(string puntero, string motivo) =>
        new(Archivo, Raiz is null ? puntero : Claves.Legible(Raiz, puntero), Linea(puntero), motivo);
}

public static class Claves
{
    // "/recursos/2/masa" -> "recursos[lena].masa": el modder ve el ID, no el índice.
    public static string Legible(JsonNode raiz, string puntero)
    {
        var sb = new StringBuilder();
        JsonNode? actual = raiz;
        foreach (var seg in puntero.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (actual is JsonArray a && int.TryParse(seg, out var i))
            {
                var hijo = i < a.Count ? a[i] : null;
                var id = hijo is JsonObject o && o["id"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
                sb.Append('[').Append(id ?? seg).Append(']');
                actual = hijo;
            }
            else
            {
                if (sb.Length > 0) sb.Append('.');
                sb.Append(seg);
                actual = actual is JsonObject o ? o[seg] : null;
            }
        }
        return sb.ToString();
    }

    // Ruta de System.Text.Json ("$.recursos[1].masa") -> puntero ("/recursos/1/masa").
    public static string PunteroDesdeRutaStj(string? ruta) =>
        string.IsNullOrEmpty(ruta) ? "" :
        ruta.TrimStart('$').Replace("[", ".").Replace("]", "").Replace("'", "").Replace('.', '/');
}

public interface ILector
{
    string Formato { get; }
    Documento Leer(string ruta);
}

public sealed class LectorJsonc : ILector
{
    public static readonly JsonDocumentOptions Opciones = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    public string Formato => "JSONC";

    public Documento Leer(string ruta)
    {
        var texto = File.ReadAllText(ruta);
        var archivo = Path.GetFileName(ruta);
        try
        {
            var raiz = JsonNode.Parse(texto, documentOptions: Opciones);
            return new Documento(archivo, raiz, MapaLineas(texto), []);
        }
        catch (JsonException e)
        {
            return new Documento(archivo, null, [], [new(archivo, e.Path ?? "", (int?)e.LineNumber + 1, "sintaxis: " + e.Message)]);
        }
    }

    static Dictionary<string, int> MapaLineas(string texto)
    {
        var bytes = Encoding.UTF8.GetBytes(texto);
        var inicios = new List<int> { 0 };
        for (var i = 0; i < bytes.Length; i++) if (bytes[i] == '\n') inicios.Add(i + 1);
        int LineaDe(long pos) { var k = inicios.BinarySearch((int)pos); return (k >= 0 ? k : ~k - 1) + 1; }

        var mapa = new Dictionary<string, int>();
        var pila = new Stack<(string Ruta, bool EsArray, int Indice)>();
        string? propiedad = null;
        var lector = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        string RutaHijo()
        {
            if (pila.Count == 0) return "";
            var padre = pila.Pop();
            string ruta;
            if (padre.EsArray) { ruta = $"{padre.Ruta}/{padre.Indice}"; padre.Indice++; }
            else ruta = $"{padre.Ruta}/{propiedad}";
            pila.Push(padre);
            return ruta;
        }

        while (lector.Read())
        {
            var linea = LineaDe(lector.TokenStartIndex);
            switch (lector.TokenType)
            {
                case JsonTokenType.PropertyName:
                    propiedad = lector.GetString();
                    mapa[$"{pila.Peek().Ruta}/{propiedad}"] = linea;
                    break;
                case JsonTokenType.StartObject:
                case JsonTokenType.StartArray:
                    var ruta = RutaHijo();
                    mapa.TryAdd(ruta, linea);
                    pila.Push((ruta, lector.TokenType == JsonTokenType.StartArray, 0));
                    break;
                case JsonTokenType.EndObject:
                case JsonTokenType.EndArray:
                    pila.Pop();
                    break;
                default:
                    mapa.TryAdd(RutaHijo(), linea);
                    break;
            }
        }
        return mapa;
    }
}

public sealed class LectorToml : ILector
{
    public string Formato => "TOML";

    public Documento Leer(string ruta)
    {
        var texto = File.ReadAllText(ruta);
        var archivo = Path.GetFileName(ruta);
        var doc = Toml.Parse(texto, ruta);
        if (doc.HasErrors)
            return new Documento(archivo, null, [], doc.Diagnostics
                .Select(d => new ErrorDatos(archivo, "", d.Span.Start.Line + 1, "sintaxis: " + d.Message)).ToList());
        var modelo = doc.ToModel();
        // Ida y vuelta por texto JSON: todos los valores quedan como en el lector JSONC (los float de TOML
        // llegan como double y se escriben con el formato más corto que vuelve al mismo double).
        var raiz = JsonNode.Parse(AJson(modelo)!.ToJsonString());
        return new Documento(archivo, raiz, MapaLineas(doc), []);
    }

    static JsonNode? AJson(object? v) => v switch
    {
        TomlTable t => new JsonObject(t.Select(kv => KeyValuePair.Create(kv.Key, AJson(kv.Value)))),
        TomlTableArray ta => new JsonArray(ta.Select(x => AJson(x)).ToArray()),
        TomlArray a => new JsonArray(a.Select(AJson).ToArray()),
        string s => JsonValue.Create(s),
        long l => JsonValue.Create(l),
        double d => JsonValue.Create(d),
        bool b => JsonValue.Create(b),
        null => null,
        _ => JsonValue.Create(v.ToString()),
    };

    static Dictionary<string, int> MapaLineas(DocumentSyntax doc)
    {
        var mapa = new Dictionary<string, int>();
        var elementoActual = new Dictionary<string, string>(); // nombre con puntos -> puntero del elemento vigente
        var contadores = new Dictionary<string, int>();         // puntero de una tabla-array -> siguiente índice

        foreach (var kv in doc.KeyValues) RegistrarClave(mapa, "", kv);
        foreach (var tabla in doc.Tables)
        {
            var segmentos = Segmentos(tabla.Name!);
            var puntero = "";
            for (var i = 0; i < segmentos.Count; i++)
            {
                var nombre = string.Join('.', segmentos.Take(i + 1));
                var esUltimo = i == segmentos.Count - 1;
                if (!esUltimo && elementoActual.TryGetValue(nombre, out var p)) { puntero = p; continue; }
                puntero = $"{puntero}/{segmentos[i]}";
                if (esUltimo && tabla is TableArraySyntax)
                {
                    var n = contadores.GetValueOrDefault(puntero);
                    contadores[puntero] = n + 1;
                    puntero = $"{puntero}/{n}";
                }
                if (esUltimo) elementoActual[nombre] = puntero;
            }
            mapa[puntero] = tabla.Span.Start.Line + 1;
            foreach (var kv in tabla.Items) RegistrarClave(mapa, puntero, kv);
        }
        return mapa;
    }

    static void RegistrarClave(Dictionary<string, int> mapa, string tabla, KeyValueSyntax kv) =>
        mapa[$"{tabla}/{string.Join('/', Segmentos(kv.Key!))}"] = kv.Span.Start.Line + 1;

    static List<string> Segmentos(KeySyntax clave) =>
        clave.ToString().Split('.').Select(s => s.Trim().Trim('"', '[', ']', ' ')).ToList();
}
