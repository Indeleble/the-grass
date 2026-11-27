// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
using System.Text.Json;

namespace SpikeAgua;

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
    public float pendiente_drenaje_min_grados { get; set; }
    public float sinuosidad_amplitud_m { get; set; }
    public float sinuosidad_longitud_onda_m { get; set; }
    public float ruido_amplitud_m { get; set; }
    public float ruido_escala_m { get; set; }
    public float jitter_centro_m { get; set; }

    public ValleParams With(float? ruido = null, float? jitter = null)
    {
        var c = (ValleParams)MemberwiseClone();
        if (ruido.HasValue) c.ruido_amplitud_m = ruido.Value;
        if (jitter.HasValue) c.jitter_centro_m = jitter.Value;
        return c;
    }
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
    public float dias_por_estacion { get; set; }
    public float dias_naturales_por_anio { get; set; }
    public float estaciones_por_anio { get; set; }
    public float lamina_tormenta_mm { get; set; }
    public float profundidad_visible_min_m { get; set; }
    public float unidad_agua_l { get; set; }
    public float[] k_infiltracion_mm_dia { get; set; } = Array.Empty<float>();

    public float FactorCalendario => dias_naturales_por_anio / (estaciones_por_anio * dias_por_estacion);
    public float QEstiaje => caudal_verano_m3s * FactorCalendario;
    public float QPrimavera => caudal_primavera_m3s * FactorCalendario;
    public float QPico => caudal_primavera_m3s * FactorCalendario + caudal_primavera_m3s * factor_pico_crecida;

    public AguaParams WithPaso(float paso) { var c = (AguaParams)MemberwiseClone(); c.paso_mundo_s = paso; return c; }
}

public sealed class TiempoParams
{
    public float duracion_dia_real_s { get; set; }
    public int[] velocidades { get; set; } = Array.Empty<int>();
    public float[] pasos_mundo_s_barrido { get; set; } = Array.Empty<float>();
    /// <summary>World steps per real second at speed v.</summary>
    public double PasosPorSegundo(float pasoMundoS, double v) => 86400.0 / pasoMundoS / duracion_dia_real_s * v;
}

public sealed class PresupuestoParams
{
    public float fraccion_cpu_max { get; set; }
    public int hilos_referencia { get; set; }
    public long mascara_afinidad { get; set; }
    public double MsPorSegundoMax => fraccion_cpu_max * 1000.0;
}

public sealed class ImplicitoParams
{
    public int iteraciones_picard { get; set; }
    public float tolerancia_cg { get; set; }
    public int max_iteraciones_cg { get; set; }
    public float pendiente_min { get; set; }
}

public sealed class AcopladoParams
{
    public float[] umbrales_activacion_2d_m { get; set; } = Array.Empty<float>();
    public int buffer_secciones { get; set; }
    public int zancada_columnas { get; set; }
    public float banda_2d_m { get; set; }
    public float histeresis_m { get; set; }
    public float paso_tabla_m { get; set; }
    public float altura_max_tabla_m { get; set; }
    public float paso_perfil_m { get; set; }
    public float alcance_perfil_m { get; set; }
}

public sealed class FidelidadParams
{
    public float lado_m { get; set; }
    public float celda_ref_m { get; set; }
    public float celda_cand_m { get; set; }
    public float ruido_amplitud_m { get; set; }
    public float jitter_centro_m { get; set; }
    public float[] puntos_control_x_m { get; set; } = Array.Empty<float>();
    public float horas_calentamiento { get; set; }
    public float horas_subida { get; set; }
    public float horas_meseta { get; set; }
    public float horas_bajada { get; set; }
    public float horas_final { get; set; }
    public float margen_borde_m { get; set; }
    public float banda_inundacion_m { get; set; }
}

public sealed class CharcaParams
{
    public float x_m { get; set; }
    public float dy_m { get; set; }
    public float radio_m { get; set; }
    public float profundidad_m { get; set; }
    public float nivel_inicial_m { get; set; }
    public float horas { get; set; }
}

public sealed class EmbalseParams
{
    public float x_m { get; set; }
    public float ancho_m { get; set; }
    public float altura_sobre_lecho_m { get; set; }
    public float horas { get; set; }
    public float zona_2d_x0_m { get; set; }
    public float zona_2d_x1_m { get; set; }
    public float punto_nivel_x_m { get; set; }
}

public sealed class CosteParams
{
    public float lado_m { get; set; }
    public float celda_m { get; set; }
    public float horas_calentamiento { get; set; }
    public int pasos_medidos { get; set; }
}

public sealed class TormentaParams
{
    public float[] fracciones_escorrentia { get; set; } = Array.Empty<float>();
    public int[] repartos_pasos { get; set; } = Array.Empty<int>();
    public float escala_parche_m { get; set; }
}

public sealed class Params
{
    public ValleParams valle { get; set; } = new();
    public AguaParams agua { get; set; } = new();
    public TiempoParams tiempo { get; set; } = new();
    public PresupuestoParams presupuesto { get; set; } = new();
    public ImplicitoParams implicito { get; set; } = new();
    public AcopladoParams acoplado { get; set; } = new();
    public FidelidadParams fidelidad { get; set; } = new();
    public CharcaParams charca { get; set; } = new();
    public EmbalseParams embalse { get; set; } = new();
    public CosteParams coste { get; set; } = new();
    public TormentaParams tormenta { get; set; } = new();

    public Params WithValle(ValleParams v) { var c = (Params)MemberwiseClone(); c.valle = v; return c; }
    public Params WithAgua(AguaParams a) { var c = (Params)MemberwiseClone(); c.agua = a; return c; }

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
