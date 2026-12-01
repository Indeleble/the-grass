// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Parameters: design values of the approved specification (generacion-del-mapa, Parámetros) plus spike-technical shape values
// (prefixed "tec_") that the ADR of the skeleton technique would fix. Loaded from params.json; snake_case mirrors data/.
#pragma warning disable IDE1006
namespace Gen;

public sealed class P
{
    // --- Specification (proposed values) ---
    public double tamano_mapa_m { get; set; } = 4000;
    public double altura_max_m { get; set; } = 150;
    public double distancia_cauce_centro_max_m { get; set; } = 400;
    public double distancia_esquina_rio_min_m { get; set; } = 600;
    public double tramo_recto_borde_rio_m { get; set; } = 50;
    public double sinuosidad_max { get; set; } = 1.5;
    public double pendiente_cauce_min { get; set; } = 0.0005;
    public double ancho_cauce_m { get; set; } = 3;
    public double profundidad_cauce_m { get; set; } = 0.5;
    public double ancho_lecho_seco_m { get; set; } = 120;
    public double ancho_llanura_aluvial_m { get; set; } = 250;
    public double altura_llanura_sobre_cauce_m { get; set; } = 1;
    public double ancho_franja_arena_m { get; set; } = 20;
    public int niveles_terraza { get; set; } = 2;
    public double altura_escalon_terraza_m { get; set; } = 4;
    public double ancho_terraza_m { get; set; } = 250;
    public double pendiente_terraza_max_grados { get; set; } = 2;
    public double pendiente_escarpe_min_grados { get; set; } = 12;
    public double pendiente_natural_max_grados { get; set; } = 20;
    public double pendiente_drenaje_min_grados { get; set; } = 0.3;
    public double ancho_ladera_min_m { get; set; } = 200;
    public int meandros_abandonados { get; set; } = 2;
    public double profundidad_meandro_m { get; set; } = 1.5;
    public double radio_meandro_m { get; set; } = 45;
    public double ancho_meandro_m { get; set; } = 6;
    public double profundidad_charca_m { get; set; } = 1;
    public int ramblas_laterales { get; set; } = 6;
    public double ancho_rambla_max_m { get; set; } = 8;
    public double profundidad_rambla_m { get; set; } = 1;
    public double pendiente_rambla_min { get; set; } = 0.002;
    public double distancia_rambla_rellano_min_m { get; set; } = 30;
    public double distancia_charca_inicio_max_m { get; set; } = 500;
    public double distancia_afloramiento_inicio_max_m { get; set; } = 800;
    public double volumen_afloramiento_min_m3 { get; set; } = 300;
    public double volumen_afloramiento_max_m3 { get; set; } = 2000;
    public double volumen_afloramiento_inicio_min_m3 { get; set; } = 800;
    public double afloramientos_por_km2 { get; set; } = 1.5;
    public double pendiente_inicio_max_grados { get; set; } = 3;
    public double radio_inicio_llano_m { get; set; } = 60;
    public double distancia_inicio_centro_max_m { get; set; } = 600;
    public double altura_terraza_inicio_min_m { get; set; } = 3;
    public double ancho_fundido_remate_m { get; set; } = 30;
    public double madera_arranque_min_m3 { get; set; } = 6;
    public double lena_arranque_min_m3 { get; set; } = 7;
    public double factor_calendario { get; set; } = 6.0875;
    public int plantas_arranque_max { get; set; } = 240;
    public double densidad_arranque_max_por_ha { get; set; } = 15;
    public int nopalera_plantas_min { get; set; } = 974;
    public int nopalera_plantas_max { get; set; } = 1500;
    public double nopalera_radio_m { get; set; } = 300;
    public double densidad_nopalera_max_por_ha { get; set; } = 60;
    public double radio_vegetacion_arranque_m { get; set; } = 300;
    public double xerofilas_dispersas_por_ha { get; set; } = 2;
    public double ancho_ribera_m { get; set; } = 6;
    public double densidad_ribera_por_ha { get; set; } = 10;
    // Shared parameters of other specifications (values: [PREGUNTA] where not found).
    public double espesor_capa_m { get; set; } = 0.3;            // mundo/terraformacion
    public double separacion_nodos_min_m { get; set; } = 10;     // logistica/caminos ([PREGUNTA: aplicada la recomendada])
    public double caudal_primavera_m3s { get; set; } = 0.3;      // agua/hidrologia (natural; × factor_calendario)
    public double caudal_verano_m3s { get; set; } = 0.03;
    public double profundidad_visible_min_m { get; set; } = 0.05;
    // Synthetic species contract (vegetacion is a draft; values from the specification's examples).
    public double chopo_madera_m3 { get; set; } = 0.4;
    public double chopo_lena_m3 { get; set; } = 0.2;
    public double chopo_distancia_min_m { get; set; } = 4;
    public double chopo_banda_agua_max_m { get; set; } = 400;
    public double nopal_distancia_min_m { get; set; } = 3;
    public double nopal_banda_agua_min_m { get; set; } = 20;
    public double ribera_distancia_min_m { get; set; } = 4;

    // --- Spike-technical shape values (the skeleton ADR would fix them) ---
    public double tec_pendiente_cauce_factor { get; set; } = 1.1;      // imposed slope = min × factor (margin for rounding)
    public double tec_cota_salida_m { get; set; } = 2;                // ≥ V18 minimum (1 m)
    public double tec_radio_curva_min_m { get; set; } = 1200;          // A-g: ≥ valley half width; A-p: 400
    public double tec_lambda_min_m { get; set; } = 1400;
    public double tec_lambda_max_m { get; set; } = 2400;
    public double tec_curva_inicio_semilongitud_m { get; set; } = 150; // llanura = 0 on the outer bank for |t − t_apex| ≤ this
    public double tec_curva_inicio_transicion_m { get; set; } = 900;
    public double tec_pendiente_escarpe_grados { get; set; } = 14;     // between min (12) and natural max (20)
    public double tec_factor_caida_terraza { get; set; } = 1.0;        // 1.0 = literal 0.3°; 1.09 = grid-safe variant
    public double tec_transicion_lecho_llanura_m { get; set; } = 5;
    public double tec_pendiente_ladera_grados { get; set; } = 16;
    public double tec_meseta_min_m { get; set; } = 40;                 // plateau above the last terrace
    public double tec_meseta_max_m { get; set; } = 80;
    public double tec_ruido_llanura_m { get; set; } = 0.25;
    public double tec_ruido_ladera_m { get; set; } = 3;
    public double tec_ruido_meseta_m { get; set; } = 15;
    public double tec_ruido_fino_m { get; set; } = 0.08;
    public double tec_ruido_escala_m { get; set; } = 512;
    public int tec_ruido_octavas { get; set; } = 5;
    public double tec_ruido_rampa_m { get; set; } = 15;
    public double tec_apertura_meandro_grados { get; set; } = 200;
    public double tec_apertura_charca_grados { get; set; } = 150;
    public double tec_charca_desfase_m { get; set; } = 100;           // along the axis from the apex
    public double tec_charca_centro_m { get; set; } = 6;              // lateral offset of the arc centre from the axis
    public double tec_pared_grados { get; set; } = 18;                // walls of meanders, charca and ramblas
    public double tec_rambla_separacion_m { get; set; } = 250;
    public int tec_intentos { get; set; } = 64;                        // rejection sampling cap (ADR-0005)
    public double tec_manning_n { get; set; } = 0.035;               // [PREGUNTA: aplicada la recomendada]
    public double tec_radio_curva_def_m { get; set; } = 3000;          // "en una curva": radius ≤ this (CA-05e definition proposal)
    // --- SP-1b ---
    public int tec_cauce_modo { get; set; } = 0;                       // 0: channel = valley axis (a, c); 1: meandering channel inside the lecho (b)
    public double tec_cauce_lambda_min_m { get; set; } = 80;          // valley wavelength of a channel meander
    public double tec_cauce_lambda_max_m { get; set; } = 160;
    public double tec_cauce_omega_min { get; set; } = 0.85;            // max deflection angle (rad) of the sine-generated curve
    public double tec_cauce_omega_max { get; set; } = 1.10;
    public double tec_cauce_margen_m { get; set; } = 2;                // extra margin (beyond separacion_nodos_min_m) from the lecho edge
    public double tec_cauce_recto_apice_m { get; set; } = 200;         // straight channel within ± this of the start-curve apex (rule 2 literal)
    public int tec_nopalera_modo { get; set; } = 0;                    // N0..N5
    public int tec_drenaje_modo { get; set; } = 0;                     // D0 fill, D1 breach, D2 hybrid
    public double tec_rotura_max_m { get; set; } = 2;                  // D2: max lowering of a cell
    public double ruido_amplificador { get; set; } = 1.0;             // CA-05g hook: noise substitute
    public ulong ruido_variante { get; set; } = 0;
}
