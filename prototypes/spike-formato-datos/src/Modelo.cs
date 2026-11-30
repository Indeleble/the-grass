// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿TOML o JSON con esquema para data/? (SP-5) / Fecha: 2026-11-30
// Estructuras tipadas en las que acaba la carga (las tres opciones) y hash canónico del conjunto.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpikeFormatoDatos;

public static class Json
{
    public static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };
}

public sealed record ArchivoRecursos
{
    [JsonPropertyName("$schema")] public string? Esquema { get; init; }
    public required int VersionEsquema { get; init; }
    public required List<string> Etiquetas { get; init; }
    public required List<string> FormasDevolucion { get; init; }
    public required List<decimal> EscalonesMontonM3 { get; init; }
    public required List<RecursoDef> Recursos { get; init; }
}

public sealed record RecursoDef
{
    public required string Id { get; init; }
    public required string Nombre { get; init; }
    public required string Unidad { get; init; }
    public required decimal MasaPorUnidadKg { get; init; }
    public required List<string> Etiquetas { get; init; }
    public required List<AtributoDef> Atributos { get; init; }
}

public sealed record AtributoDef
{
    public required string Id { get; init; }
    public List<string>? Valores { get; init; }
    public string? Catalogo { get; init; }
}

public sealed record ParametrosCampamento
{
    [JsonPropertyName("$schema")] public string? Esquema { get; init; }
    public required int VersionEsquema { get; init; }
    public required decimal LenaInicialCampamentoM3 { get; init; }
    public required decimal LimiteLenaCampamentoM3Mundo { get; init; }
}

public static class HashDatos
{
    // Se calcula sobre el modelo tipado, no sobre el texto: el mismo contenido en JSONC o TOML da el mismo hash.
    public static string De(ArchivoRecursos r, ParametrosCampamento? c)
    {
        var sb = new StringBuilder();
        sb.AppendJoin(',', r.Etiquetas).Append('\n').AppendJoin(',', r.FormasDevolucion).Append('\n')
          .AppendJoin(',', r.EscalonesMontonM3.Select(Norm)).Append('\n');
        foreach (var x in r.Recursos.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            sb.Append(x.Id).Append('|').Append(x.Nombre).Append('|').Append(x.Unidad).Append('|')
              .Append(Norm(x.MasaPorUnidadKg)).Append('|').AppendJoin(',', x.Etiquetas).Append('|');
            foreach (var a in x.Atributos)
                sb.Append(a.Id).Append(':').Append(a.Catalogo).Append(':').AppendJoin(',', a.Valores ?? []).Append(';');
            sb.Append('\n');
        }
        if (c is not null)
            sb.Append(Norm(c.LenaInicialCampamentoM3)).Append('|').Append(Norm(c.LimiteLenaCampamentoM3Mundo)).Append('\n');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())))[..16];
    }

    // 1600 y 1600.0 son el mismo valor: se quitan los ceros de escala del decimal.
    static string Norm(decimal d) => (d / 1.000000000000000000000000000000000m).ToString(CultureInfo.InvariantCulture);
}
