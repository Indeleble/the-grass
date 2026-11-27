// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
namespace Base.Valle;

/// <summary>Parameters of the minimal valley. Values come from valle.params.json (copied from the approved specs), never from code.</summary>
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
    /// <summary>Height of the channel head above datum (the valley descends from here along x).</summary>
    public float cota_origen_m { get; set; } = 40f;

    // spike-agua-subrejilla-embalses: sinuosity overrides for the diagonal-meander case
    public ValleParams With(float? ruido = null, float? jitter = null, float? amp = null, float? lambda = null)
    {
        var c = (ValleParams)MemberwiseClone();
        if (ruido.HasValue) c.ruido_amplitud_m = ruido.Value;
        if (jitter.HasValue) c.jitter_centro_m = jitter.Value;
        if (amp.HasValue) c.sinuosidad_amplitud_m = amp.Value;
        if (lambda.HasValue) c.sinuosidad_longitud_onda_m = lambda.Value;
        return c;
    }
}

public sealed class PondFeature { public float X, Dy, R, Depth; }
public sealed class WallFeature { public float X, Width, Height; }
