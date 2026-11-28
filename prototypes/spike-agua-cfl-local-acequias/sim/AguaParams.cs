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

public sealed class MultiresP
{
    public int factor { get; set; }
    public float profundidad_lamina_m { get; set; }
    public float rugosidad_cauce_m { get; set; }
    public int pasos_para_engrosar { get; set; }
    public float histeresis_engrosar { get; set; }
    public int max_subpasos_gruesos { get; set; }
    public int trozo_bloques { get; set; }
}

/// <summary>Local time stepping (S5 of spike-agua-render-paso-local).</summary>
public sealed class LtsP
{
    /// <summary>Lmax: a tile steps every 1, 2, …, 2^Lmax fine substeps; the activation window is 2^Lmax.</summary>
    public int niveles_max { get; set; }
    /// <summary>Substep lag of the GPU with asynchronous read-back (step k uses the summary of step k − lag).</summary>
    public int retardo_subpasos_gpu { get; set; }
    /// <summary>Absolute CFL margin for the tile levels in the sensitivity variant lts-m1 (the default uses margen_cfl_m).</summary>
    public float margen_nivel_sensibilidad_m { get; set; }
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

/// <summary>spike-agua-cfl-local-acequias: acequia scenario (part 4).</summary>
public sealed class AcequiaP
{
    public float largo_m { get; set; }
    public float ancho_m { get; set; }
    public float y_acequia_m { get; set; }
    public float pendiente_acequia { get; set; }
    public float pendiente_campo { get; set; }
    public float profundidad_zanja_m { get; set; }
    public float[] anchos_zanja_m { get; set; } = Array.Empty<float>();
    public float[] caudales_m3s { get; set; } = Array.Empty<float>();
    public float horas { get; set; }
    public float[] caras_control_x_m { get; set; } = Array.Empty<float>();
    public float umbral_mojado_m { get; set; }
    public float celda_ref_m { get; set; }
    public float celda_m { get; set; }
    public float diagonal_lado_m { get; set; }
    public float[] caras_control_diagonal_x_m { get; set; } = Array.Empty<float>();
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
    public MultiresP multires { get; set; } = new();
    public LtsP lts { get; set; } = new();
    public TiempoP tiempo { get; set; } = new();
    public PresupuestoP presupuesto { get; set; } = new();
    public FidelidadP fidelidad { get; set; } = new();
    public CosteP coste { get; set; } = new();
    public TormentaP tormenta { get; set; } = new();
    public DepresionesP depresiones { get; set; } = new();
    public AcequiaP acequia { get; set; } = new();
    public ValleParams valle { get; set; } = new();

    public static Cfg Load(Args a)
    {
        var c = Json.Load<Cfg>(Json.Path_(a, "config", "agua.params.json"));
        c.valle = Json.Load<ValleParams>(Json.Path_(a, "valle", "valle.params.json"));
        if (a.Flag("unit")) c.agua.unidad_agua_l = (float)a.Dbl("unit", c.agua.unidad_agua_l);
        if (a.Flag("tile")) c.agua.tamano_trozo = a.Int("tile", c.agua.tamano_trozo);
        if (a.Flag("act-every")) c.agua.activacion_cada_subpasos = a.Int("act-every", c.agua.activacion_cada_subpasos);
        if (a.Flag("alfa")) c.agua.alfa_cfl = (float)a.Dbl("alfa", c.agua.alfa_cfl); // part 3 in G (fully implicit friction, alpha 0.9)
        if (a.Flag("kmax")) c.multires.max_subpasos_gruesos = a.Int("kmax", c.multires.max_subpasos_gruesos);
        if (a.Flag("lamina")) c.multires.profundidad_lamina_m = (float)a.Dbl("lamina", c.multires.profundidad_lamina_m);
        if (a.Flag("lmax")) c.lts.niveles_max = a.Int("lmax", c.lts.niveles_max);
        return c;
    }
}
