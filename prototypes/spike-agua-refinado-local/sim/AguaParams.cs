// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
using Base.Valle;

namespace Base;

public sealed class AguaP
{
    public float g { get; set; }
    public float manning_n { get; set; }
    public float alfa_cfl { get; set; }
    public float dt_min_s { get; set; }
    public float dt_max_s { get; set; }
    public float profundidad_min_flujo_m { get; set; }
    public float profundidad_activa_m { get; set; }
    public int tamano_trozo { get; set; }
    public int activacion_cada_subpasos { get; set; }
    public float margen_cfl_relativo { get; set; }
    public float margen_cfl_m { get; set; }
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

    public float FactorCalendario => dias_naturales_por_anio / (estaciones_por_anio * dias_por_estacion);
    public float QEstiaje => caudal_verano_m3s * FactorCalendario;
    public float QPrimavera => caudal_primavera_m3s * FactorCalendario;
    public float QPico => caudal_primavera_m3s * FactorCalendario + caudal_primavera_m3s * factor_pico_crecida;
    public double UnitM3 => unidad_agua_l * 1e-3;

    /// <summary>Substeps for one world step: CFL with the deepest water of the previous step plus a margin (deterministic: state in, count out).</summary>
    public int Substeps(float worldDt, float dx, float maxDepthPrev)
    {
        float h = MathF.Max(maxDepthPrev * (1f + margen_cfl_relativo) + margen_cfl_m, 0.02f);
        float dt = Math.Clamp(alfa_cfl * dx / MathF.Sqrt(g * h), dt_min_s, dt_max_s);
        return Math.Max(1, (int)MathF.Ceiling(worldDt / dt));
    }

    public float Flow(string name) => name switch
    {
        "estiaje" => QEstiaje,
        "primavera" => QPrimavera,
        "pico" => QPico,
        _ => float.Parse(name, System.Globalization.CultureInfo.InvariantCulture)
    };
}

/// <summary>Candidate B (spike-agua-subrejilla-embalses): level-pool nodes detected from the state. Technical thresholds of the spike.</summary>
public sealed class LagosP
{
    /// <summary>A cell joins a node only if its deepest point is at least this deep (shallow water barely limits the CFL).</summary>
    public float profundidad_min_m { get; set; }
    /// <summary>Quiet: the fastest face of the cell is below this speed.</summary>
    public float velocidad_max_ms { get; set; }
    /// <summary>Flat: neighbouring members differ in level by less than this.</summary>
    public float desnivel_cara_max_m { get; set; }
    /// <summary>Flat: the whole node spans less than this in level.</summary>
    public float desnivel_total_max_m { get; set; }
    public float area_min_m2 { get; set; }
    /// <summary>Friction head loss of the through-flow across the node: below this it forms, above perdida_rotura_m it breaks.</summary>
    public float perdida_formacion_m { get; set; }
    public float perdida_rotura_m { get; set; }
    /// <summary>World steps a broken node's cells wait before they can join a node again (hysteresis).</summary>
    public int pasos_enfriamiento { get; set; }
}

/// <summary>Scenario data of spike-agua-subrejilla-embalses (meander, spread storm, edits).</summary>
public sealed class SubrejillaP
{
    public float meandro_amplitud_m { get; set; }
    public float meandro_longitud_onda_m { get; set; }
    public uint[] meandro_semillas { get; set; } = Array.Empty<uint>();
    public float meandro_jitter_m { get; set; }
    public float horas_reparto_tormenta { get; set; }
    public int pasos_coste_reparto { get; set; }
    public float edificio_lado_m { get; set; }
    public float edificio_altura_m { get; set; }
    public int[] edificios_por_paso { get; set; } = Array.Empty<int>();
    public float[] terraformacion_lado_m { get; set; } = Array.Empty<float>();
    public float terraformacion_desnivel_m { get; set; }
    public int obstaculos_n { get; set; }
    public float obstaculos_banda_m { get; set; }
    public float flujo_horas { get; set; }
    public float muro_x_m { get; set; }
    public float muro_altura_m { get; set; }
    public float[] bancal_x_m { get; set; } = Array.Empty<float>();
    public float[] bancal_s_m { get; set; } = Array.Empty<float>();
    public float bancal_ancho_m { get; set; }
    public float bancal_escalon_m { get; set; }
    public float bancal_pretil_m { get; set; }
    public float bancal_horas { get; set; }
    public float casa_lado_m { get; set; }
    public int casas_n { get; set; }
    public float casas_banda_m { get; set; }
    public float fila_x_m { get; set; }
    public float fila_grueso_m { get; set; }
    public float fila_hueco_m { get; set; }
    public float fila_alcance_m { get; set; }
}

/// <summary>spike-agua-refinado-local (2026-11-28): local refinement thresholds (technical) and the synthetic colony (scenario data).</summary>
public sealed class RefinadoP
{
    public float umbral_barrera_m { get; set; }
    public float umbral_escalon_m { get; set; }
    public float[] umbrales_barrera_detectar { get; set; } = Array.Empty<float>();
    public float[] colonia_x_m { get; set; } = Array.Empty<float>();
    public float colonia_distancia_cauce_m { get; set; }
    public int[] colonia_edificios { get; set; } = Array.Empty<int>();
    public float[] colonia_edificio_lado_m { get; set; } = Array.Empty<float>();
    public float colonia_edificio_altura_m { get; set; }
    public int[] colonia_fila_n { get; set; } = Array.Empty<int>();
    public float colonia_fila_hueco_m { get; set; }
    public float[] colonia_muros_km { get; set; } = Array.Empty<float>();
    public float[] colonia_muro_tramo_m { get; set; } = Array.Empty<float>();
    public float colonia_muro_altura_m { get; set; }
    public float[] colonia_acequias_km { get; set; } = Array.Empty<float>();
    public float[] colonia_acequia_tramo_m { get; set; } = Array.Empty<float>();
    public float colonia_acequia_profundidad_m { get; set; }
    public float colonia_caballon_m { get; set; }
    public float[] colonia_bancales_ha { get; set; } = Array.Empty<float>();
    public float colonia_bancal_lado_m { get; set; }
    public float[] colonia_bancal_s_m { get; set; } = Array.Empty<float>();
    public int[] editar_celdas { get; set; } = Array.Empty<int>();
}

public sealed class TiempoP
{
    public float duracion_dia_real_s { get; set; }
    public int[] velocidades { get; set; } = Array.Empty<int>();
    public int velocidad_objetivo { get; set; }
    /// <summary>World steps per real second at speed v.</summary>
    public double PasosPorSegundo(float pasoMundoS, double v) => 86400.0 / pasoMundoS / duracion_dia_real_s * v;
}

public sealed class PresupuestoP
{
    public float fraccion_cpu_max { get; set; }
    public int hilos_referencia { get; set; }
    public long mascara_afinidad { get; set; }
    public float gpu_ms_por_fotograma { get; set; }
    public float fps { get; set; }
    /// <summary>CPU: wall ms of water per real second (25 % of the reference CPU, as in the second spike).</summary>
    public double CpuMsPorSegundo => fraccion_cpu_max * 1000.0;
    /// <summary>GPU: ms of water per real second (4 ms per frame at 60 fps).</summary>
    public double GpuMsPorSegundo => gpu_ms_por_fotograma * fps;
}

public sealed class FidelidadP
{
    public float lado_m { get; set; }
    public float celda_ref_m { get; set; }
    public float celda_cand_m { get; set; }
    public float ruido_amplitud_m { get; set; }
    public float jitter_centro_m { get; set; }
    public float[] caras_control_x_m { get; set; } = Array.Empty<float>();
    public float horas_calentamiento { get; set; }
    public float horas_subida { get; set; }
    public float horas_meseta { get; set; }
    public float horas_bajada { get; set; }
    public float horas_final { get; set; }
    public float margen_borde_m { get; set; }
    public float iou_min { get; set; }
    public float error_pico_max { get; set; }
}

public sealed class CosteP
{
    public float lado_m { get; set; }
    public float celda_m { get; set; }
    public float horas_calentamiento { get; set; }
    public int pasos_medidos { get; set; }
    public int repeticiones { get; set; }
}

public sealed class TormentaP
{
    public float[] fracciones_escorrentia { get; set; } = Array.Empty<float>();
    public float escala_parche_m { get; set; }
    public int pasos_coste { get; set; }
    public float lado_fidelidad_m { get; set; }
    public float horas_fidelidad { get; set; }
    public float fraccion_fidelidad { get; set; }
}

public sealed class DepresionesP
{
    public float lado_m { get; set; }
    public float celda_m { get; set; }
    public float[] radio_charcas_m { get; set; } = Array.Empty<float>();
    public float[] profundidad_charcas_m { get; set; } = Array.Empty<float>();
    public float[] dy_charcas_m { get; set; } = Array.Empty<float>();
    public float[] x_charcas_m { get; set; } = Array.Empty<float>();
    public float[] lluvias_mm { get; set; } = Array.Empty<float>();
    public float horas_drenaje { get; set; }
}

public sealed class Cfg
{
    public AguaP agua { get; set; } = new();
    public LagosP lagos { get; set; } = new();
    public SubrejillaP subrejilla { get; set; } = new();
    public RefinadoP refinado { get; set; } = new();
    public TiempoP tiempo { get; set; } = new();
    public PresupuestoP presupuesto { get; set; } = new();
    public FidelidadP fidelidad { get; set; } = new();
    public CosteP coste { get; set; } = new();
    public TormentaP tormenta { get; set; } = new();
    public DepresionesP depresiones { get; set; } = new();
    public ValleParams valle { get; set; } = new();

    public static Cfg Load(Args a)
    {
        var c = Json.Load<Cfg>(Json.Path_(a, "config", "agua.params.json"));
        c.valle = Json.Load<ValleParams>(Json.Path_(a, "valle", "valle.params.json"));
        if (a.Flag("unit")) c.agua.unidad_agua_l = (float)a.Dbl("unit", c.agua.unidad_agua_l);
        if (a.Flag("tile")) c.agua.tamano_trozo = a.Int("tile", c.agua.tamano_trozo);
        if (a.Flag("act-every")) c.agua.activacion_cada_subpasos = a.Int("act-every", c.agua.activacion_cada_subpasos);
        // sensitivity of the lake thresholds (technical, not balance)
        if (a.Flag("lag-hmin")) c.lagos.profundidad_min_m = (float)a.Dbl("lag-hmin", c.lagos.profundidad_min_m);
        if (a.Flag("barrier")) c.refinado.umbral_barrera_m = (float)a.Dbl("barrier", c.refinado.umbral_barrera_m);
        if (a.Flag("step")) c.refinado.umbral_escalon_m = (float)a.Dbl("step", c.refinado.umbral_escalon_m);
        if (a.Flag("lag-umax")) c.lagos.velocidad_max_ms = (float)a.Dbl("lag-umax", c.lagos.velocidad_max_ms);
        return c;
    }
}
