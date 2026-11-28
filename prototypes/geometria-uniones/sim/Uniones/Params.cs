// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Parámetros del prototipo: viven en uniones.params.json, no en el código.
using System.Text.Json;

namespace Uniones;

public sealed class Params
{
    /// <summary>Celda de la simulación (huella y coste).</summary>
    public double CeldaM { get; set; }
    public double RadioEsquinaM { get; set; }
    public double TangenteMaxM { get; set; }
    public int SegmentosArco { get; set; }
    public double PasoAnilloM { get; set; }
    public double RampaM { get; set; }
    public double MargenAplanadoM { get; set; }
    public double TaludM { get; set; }
    public double OffsetMallaM { get; set; }
    public double SuavizadoM { get; set; }
    public double LargoRamaM { get; set; }
    public double MuestreoM { get; set; }
    public double TexturaM { get; set; }
    public double MarcoM { get; set; }
    public double RuidoBordeM { get; set; }
    public double AnguloRectoGrados { get; set; }
    public double TerrenoAmpM { get; set; }
    public double[] TerrenoOndasM { get; set; } = Array.Empty<double>();
    public int TerrenoSemilla { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("_nota")]
    public string? Nota { get; set; }

    public static Params Load(string path)
    {
        // Una clave desconocida es un error: así un nombre mal escrito no deja un parámetro en 0 sin avisar.
        var opt = new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow, PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        return JsonSerializer.Deserialize<Params>(File.ReadAllText(path), opt) ?? throw new InvalidDataException(path);
    }
}
