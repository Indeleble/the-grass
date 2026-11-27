// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Text.Json;

namespace Spike;

public sealed class ValleParams
{
    public float altura_max_m { get; set; }
    public float ancho_cauce_m { get; set; }
    public float profundidad_cauce_m { get; set; }
    public float ancho_lecho_seco_m { get; set; }
    public float ancho_llanura_aluvial_m { get; set; }
    public float altura_llanura_sobre_cauce_m { get; set; }
    public int niveles_terraza { get; set; }
    public float altura_escalon_terraza_m { get; set; }
    public float ancho_terraza_m { get; set; }
    public float pendiente_escarpe_grados { get; set; }
    public float pendiente_ladera_grados { get; set; }
    public float pendiente_cauce { get; set; }
    public float sinuosidad_amplitud_m { get; set; }
    public float sinuosidad_longitud_onda_m { get; set; }
    public float ruido_amplitud_m { get; set; }
    public float ruido_escala_m { get; set; }
}

public sealed class AguaParams
{
    public float g { get; set; }
    public float manning_n { get; set; }
    public float alfa_cfl { get; set; }
    public float dt_min_s { get; set; }
    public float dt_max_s { get; set; }
    public float profundidad_min_flujo_m { get; set; }
    public float profundidad_activa_m { get; set; }
    public int tamano_trozo { get; set; }
    public float paso_mundo_s { get; set; }
    public float caudal_primavera_m3s { get; set; }
    public float caudal_verano_m3s { get; set; }
    public float factor_pico_crecida { get; set; }
    public float lamina_tormenta_mm { get; set; }
}

public sealed class Params
{
    public ValleParams valle { get; set; } = new();
    public AguaParams agua { get; set; } = new();

    public static Params Load(string path) =>
        JsonSerializer.Deserialize<Params>(File.ReadAllText(path)) ?? throw new InvalidDataException(path);
}

public sealed class Args
{
    private readonly Dictionary<string, string> _v = new();
    public string Command { get; }

    public Args(string[] a)
    {
        Command = a.Length > 0 ? a[0] : "help";
        for (int i = 1; i < a.Length; i++)
        {
            if (!a[i].StartsWith("--")) continue;
            string k = a[i][2..];
            string v = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : "true";
            _v[k] = v;
        }
    }

    public string Str(string k, string d) => _v.TryGetValue(k, out var s) ? s : d;
    public int Int(string k, int d) => _v.TryGetValue(k, out var s) ? int.Parse(s) : d;
    public double Dbl(string k, double d) =>
        _v.TryGetValue(k, out var s) ? double.Parse(s, System.Globalization.CultureInfo.InvariantCulture) : d;
    public bool Flag(string k) => _v.ContainsKey(k);
}
