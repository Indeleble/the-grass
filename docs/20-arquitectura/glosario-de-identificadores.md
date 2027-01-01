---
titulo: Glosario de identificadores
sistema: arquitectura
estado: borrador
fecha: 2026-12-13
relacionados:
  - docs/40-decisiones/adr-0026-identificadores-en-ingles.md
  - docs/20-arquitectura/requisitos-tecnicos.md
---

# Glosario de identificadores

Una sola palabra inglesa por término de diseño, usada siempre igual en código, datos, rutas, identificadores y mods (`TR-idioma-001`). Ortografía británica, con los verbos en `-ise`; los nombres que impone .NET, Godot o una librería externa se escriben como en su API.

Lo mantiene la sesión principal. Un término que no esté se añade en la historia que lo introduce; no se improvisa en el código. La convención para formar nombres y las equivalencias de lo que ya existe están en [ADR-0026](../40-decisiones/adr-0026-identificadores-en-ingles.md). El punto de partida son sus tablas, aceptadas por el usuario el 2026-12-05.

## Sistemas

| Español | Inglés |
|---|---|
| partida | `game` |
| mundo | `world` |
| tiempo | `time` |
| clima | `climate` |
| guardado | `saves` |
| generación del mapa | `map_generation` |
| inicio y fin | `start_and_end` |
| opciones y mods | `options_and_mods` |
| suelo | `soil` |
| terraformación | `terraforming` |
| agua | `water` |
| ecología / vegetación | `ecology` / `vegetation` |
| hidrología | `hydrology` |
| agricultura / cultivos | `agriculture` / `crops` |
| obras hidráulicas | `waterworks` |
| riego | `irrigation` |
| producción | `production` |
| recursos y materiales | `resources` |
| minería | `mining` |
| procesos y subproductos | `processes` |
| recolección | `gathering` |
| zonas | `zones` |
| logística | `logistics` |
| almacenamiento | `storage` |
| caminos | `roads` |
| construcción | `construction` |
| edificios | `buildings` |
| obras | `worksites` |
| colonos | `settlers` |
| atributos y habilidades | `attributes` |
| ciclo de vida | `lifecycle` |
| necesidades | `needs` |
| ocio | `leisure` |
| trabajo | `work` |
| transporte | `transport` |
| interfaz | `ui` |
| avisos | `alerts` |
| cámara y controles | `camera_and_controls` |
| capas de información | `info_layers` |
| ciclo de luz | `daylight` |
| herramientas de trazado | `layout_tools` |
| idioma y textos | `language_and_text` |

## Términos

| Español | Inglés |
|---|---|
| paso (de mundo) | `step` |
| estación | `season` |
| jornada | `workday` |
| colono | `settler` |
| fundador | `founder` |
| puesto (de trabajo) | `post` |
| viaje | `trip` |
| acequia | `ditch` |
| zanja (de terraformación; no es la acequia) | `trench` |
| compuerta | `gate` |
| montón | `pile` |
| caseta | `hut` |
| anegado / inundado / bajo agua | `waterlogged` / `flooded` / `underwater` |
| lámina (de agua) | `sheet` |
| cuenta de mundo | `world count` (sufijo `_world`) |
| etiqueta | `tag` |
| archivos de idioma | `locale` |
| sexo / mujer / hombre | `sex` / `female` / `male` |
| orientación / heterosexual / homosexual / bisexual | `orientation` / `heterosexual` / `homosexual` / `bisexual` |
| `prob_mujer`, `pesos_orientacion` | `female_probability`, `orientation_weights` |
| listas de nombres (mujer, hombre, neutra) | `female_names`, `male_names`, `neutral_names` |
| fertilidad por edad (mujer, hombre) | `female_fertility_by_age`, `male_fertility_by_age` |
| trazo / ancla / flecha (de un arco) / tramo | `stroke` / `anchor` / `sagitta` / `segment` |
| predicados exactos / ángulo entero / localización de un punto | `Predicates` / `IntegerAngle` / `PointLocation` |
| tangente / ajuste de curva / parte ajustada / ajustada | `tangent` / `curve fit` / `fitted part` / `adjusted` |
| trazo libre / redondeo de esquina / quiebro / tramo recto de un ajuste / biarco | `free stroke` / `fillet` / `kink` / `leg` / `biarc` |
| entrada o salida de existencias (de un recurso) | `stock flow` (`StockFlowId`, `StockFlowOwners`) |
| comando de fundador / comando de morir | `lifecycle.create_founder` / `lifecycle.die` |
| sorteo diario de muerte / proceso diario del ciclo de vida | `lifecycle.death` (propósito de azar) / `lifecycle.daily` |
| motivo común de rechazo «el resultado ha cambiado» | `RejectionReasons.ResultChanged` (`ReasonCode` negativo; los de cada dueño, positivos) |
| número de comandos en cola del buzón del jugador | `QueuedCount` (`PlayerCommandInbox`) |
| distancia mínima de fusión de uniones por ancho / datos de uniones de caminos | `min_junction_distance_by_width` / `road_junctions` (`data/logistics/roads/junctions.jsonc`) |
| causas de muerte (causas naturales, sed, hambre, frío) | `natural_causes` (sustituye a `risk` desde el 2026-12-08, con el mismo código 1), `water_deprivation`, `food_deprivation`, `heat_deprivation` |
| emisor de los comandos de la creación de la partida | `game.creation` |
| sistemas ausentes de la raíz (salud, avisos, puente necesidades–recursos) | `health`, `alerts`, `needs_resources_bridge` (lista `AbsentSystems`) |
| huella de un plano (confirmación) / evaluación de un plano / parte / motivo | `PlanFingerprint` / `PlanEvaluation` / `PlanPart` / `PlanReason` (la «huella» de celdas ocupadas es otra cosa: `footprint`) |

## Términos de ciclo de vida (historias 001 a 003, 2026-12-06)
Nombres derivados con la convención de ADR-0026 al implementar los datos y la definición de `colonos/ciclo-de-vida`.

| Español | Inglés |
|---|---|
| etapas / infancia / adolescencia / adultez / madurez / vejez | `stages` / `childhood` / `adolescence` / `adulthood` / `maturity` / `old_age` |
| capacidad de trabajo | `work_capacity` |
| fin de la infancia y de la adolescencia (años) | `childhood_end_age_years`, `adolescence_end_age_years` |
| mortalidad por edad; tasa por año; edad en años | `mortality_by_age`, `rate_per_year`, `age_years` |
| edad mínima (años) de la última entrada de la tabla de mortalidad; rango 1 a 150, base 100 | `mortality_end_min_age_years` |
| tasa anual mínima de la última entrada de la tabla de mortalidad; rango >0 a 5, base 1 | `mortality_end_min_rate_per_year` |
| edad (años) por debajo de la cual no hay sorteo de muerte; rango 0 a la edad de la última entrada de la tabla, base 30 (2026-12-08) | `mortality_free_until_age_years` |
| fertilidad (por edad) | `fertility` |
| puntos de referencia de salud; pendiente del riesgo; factor de salud mínimo y máximo | `health_reference_points`, `health_risk_slope`, `health_factor_min`, `health_factor_max` |
| factor de riesgo por carencia | `deprivation_risk_factor` |
| formación de parejas: tasa anual, edad mínima, diferencia máxima de edad, espera de viudedad | `pair_formation_rate_per_year`, `pair_min_age_years`, `pair_max_age_gap_years`, `widowhood_wait_years` |
| concepción: tasa anual; gestación en días naturales; espera posparto | `conception_rate_per_year`, `gestation_natural_days`, `postpartum_wait_years` |
| especie funeraria; viabilidad mínima | `funerary_species`, `funerary_min_viability` |
| álamo / taray (IDs provisionales hasta el catálogo de vegetación) | `poplar` / `tamarisk` |
| listas de nombres: mujer, hombre, neutra | `female_names`, `male_names`, `neutral_names` (conjunto `lifecycle_names`) |
| comando de parto (lo emite el paso diario con el padre de la concepción) | `lifecycle.give_birth` |
| factor de consumo del niño (agua y comida; necesidades) / si el desgaste depende de la edad | `child_consumption_factor` / `scales_with_age` |
| propósitos de azar: formación de parejas (candidato y elección) y concepción | `lifecycle.partner`, `lifecycle.partner_pick`, `lifecycle.conception` |

## Términos de comandos en `ModApi` (historias comandos 009 y 015, 2026-12-09)

| Español | Inglés |
|---|---|
| ticket de un comando emitido por un mod (mod + secuencia) / su resultado | `ModCommandTicket` / `ModCommandResult` |
| lectura de resultados desde un mod | `ICommandResults` |
| motivos comunes: resultado cambiado / traspaso descartado | `result_changed` / `trip_discarded` |

## Parámetros de rutas y de render (2026-12-07)
Salen de ADR-0014, 0015, 0017, 0018, 0019 y 0028 (aprobados el 2026-12-07) y de la decisión R1. Los datos de presentación de 0017 a 0019 tienen nombre provisional en su ADR.

| Qué es | Identificador | Origen |
|---|---|---|
| tope de rutas y peticiones de coste del lote de un paso (antes `rutas_max_por_paso`) | `routes_max_per_step` | ADR-0014 D8 |
| radio de la ventana de un campo de flujo | `flow_field_radius` | ADR-0014 D11 |
| pasos fijos hasta que un campo es usable | `flow_field_delay_steps` | ADR-0014 D11, R8 |
| hilos de fondo que construyen los campos de flujo (configuración del anfitrión, no de `data/`) | `flow_field_worker_threads` | ADR-0014 D11 y su nota del 2026-12-07; ADR-0002 D6 |
| dilatación del pasillo de sectores de una ruta | `route_corridor_dilation` | ADR-0014 D6 |
| tipo de destino que lleva campo de flujo | `shared_destination` | ADR-0014 D11, ADR-0028 |
| pendiente máxima transitable | `max_walkable_slope` | ADR-0014 D2 |
| altura libre mínima bajo un tablero | `min_clearance` | ADR-0014 D4 |
| cadencia en pasos con que caminos lee la lámina | `road_sheet_cadence_steps` | ADR-0014 D3 |
| bit de superficie: el colono va sobre un tablero | `OnDeck` | ADR-0014 D4 |
| proceso: actualizar la rejilla de rutas | `roads.route_grid` | ADR-0014 D3 |
| proceso: invalidar caché y campos de rutas | `settler_transport.invalidate` | ADR-0014 D3 |
| comando: pedir un coste de camino | `settler_transport.request_path_cost` | ADR-0014 D8 y D11 |
| proceso: refrescar los índices de almacenamiento | `storage.indexes` | ADR-0015 D2 |
| proceso: refrescar los índices de recursos | `resources.indexes` | ADR-0015 D2 |
| peticiones de coste por ronda | `path_cost_requests_per_round` | ADR-0028 D3 |
| rondas máximas de una demanda | `path_cost_rounds_max` | ADR-0028 D3 |
| tope de peticiones de coste por paso | `path_cost_requests_per_step_max` | ADR-0028 D3 |
| tope de regiones del terreno subidas por fotograma | `terrain_upload_regions_per_frame_max` | ADR-0017 D3 |
| tope de trozos del terreno subidos por fotograma | `terrain_uploads_per_frame_max` | ADR-0017 D3 |
| tamaño de malla del terreno al degradar | `terrain_degraded_mesh_size` | ADR-0017 D11 |
| niveles de detalle del terreno al degradar | `terrain_degraded_mesh_lods` | ADR-0017 D11 |
| lado del bloque de vista de las instancias (128 m) | `instance_block_size_m` | ADR-0018 D1, R4 |
| bloques reconstruidos como mucho por fotograma | `instance_block_rebuilds_per_frame_max` | ADR-0018 D1 |
| escalones de tamaño visual de una planta | `plant_size_steps` | ADR-0018 |
| variantes de malla por especie y etapa | `variants_per_species` | ADR-0018 |
| distancia en píxeles para agrupar marcas | `icon_merge_px` | ADR-0018 |
| etiquetas del mundo visibles como mucho | `world_labels_max` | ADR-0018 |
| factor de los rangos de nivel de las instancias | `instance_level_distance_scale` | ADR-0018 D12 |
| energía del motor que equivale a la luz de mediodía | `light_energy_at_noon` | ADR-0019 D1 |
| distancia mínima de sombra y factor de distancia | `shadow_distance_min_m`, `shadow_distance_scale` | ADR-0019 D5 |
| tope de partículas de lluvia | `rain_particles_max` | ADR-0019 |
| parámetros del polvo (prefijo) | `dust_*` | ADR-0019 |
| presupuesto de GPU del clima | `weather_budget_ms` | ADR-0019 |
| tonemap del mundo (las marcas se dibujan después) | `world_tonemap` | ADR-0019 D7, R7 |
| escalera de degradación: suavizado, umbrales y tiempos de bajada y subida | `degradation_smoothing_s`, `degradation_down_ms`, `degradation_down_hold_s`, `degradation_up_ms`, `degradation_up_hold_s` | ADR-0019 D6 |
| ventana de salida desfasada al empezar el turno | `shift_stagger_steps` | `colonos/trabajo`, regla 20 (R1) |
| puntos de paseo más cercanos entre los que elige el ocio general de un adulto (4) | `leisure_nearest_candidates` | `colonos/ocio`, regla 10 (R32) |
| reintentos de un tramo de ocio sin ruta dentro de su tope | `leisure_retries_max` | `colonos/ocio`, regla 10 (SP-6d) |
| tope provisional en ms de un paso de frontera de rutas, por tipo de búsqueda (presupuesto de medida) | `route_boundary_step_budget_ms` | ADR-0014, nota del 2026-12-07 (R34) |
| tipos de paso de frontera: comedor con crecida, tráfico de la crecida, camino terminado, porteadores | `canteen_during_flood`, `flood_traffic`, `road_completed`, `haulers` | ADR-0014, nota del 2026-12-07 (R34) |
| objetivo de fotogramas si no se puede detectar el equipo (propuesta sin confirmar) | `target_fps_default` | `partida/opciones-y-mods`, regla 28 (R18) |

Retirados, **no usar**: `route_work_max_per_step` (SP-6b lo refutó), `road_detail_distance_scale` (no ahorra nada, SP-8), `terrain_lod_distance_scale` (retirado en ADR-0017), `leisure_stagger_steps` (el ocio no se desfasa, R33) y `rutas_max_por_paso` (sustituido por `routes_max_per_step`).

## Límites de las uniones (2026-12-07)
Nombres que las especificaciones de trazado y caminos y ADR-0016 citan en español.

| Qué es | Nombre en los documentos | Identificador |
|---|---|---|
| motivo de rechazo: ángulo entre ramas de una unión por debajo del mínimo | `union_angulo` | `junction_angle` |
| parámetro: ángulo mínimo entre ramas de una unión, en grados (`data/logistics/roads/junctions.jsonc`) | `union_angulo_min_grados` | `junction_min_angle_deg` |
| parámetro: ángulo mínimo, menor, cuando las dos ramas son estrechas | — | `junction_narrow_min_angle_deg` |
| parámetro: ancho hasta el que una rama cuenta como estrecha | — | `narrow_road_max_width_m` |

## Caminos y trazado (nombres de las especificaciones, 2026-12-07)
Nombres que las especificaciones aprobadas de caminos y de herramientas de trazado (con su extensión) y ADR-0016 y 0017 todavía citan en español. Son los que usan las historias que creen datos y código; los documentos aprobados no se cambian. Solo se fijan nombres, no valores. `union_angulo` y `union_angulo_min_grados` están en «Límites de las uniones»; `cadencia_lamina_caminos_pasos` y `dias_por_estacion`, en ADR-0026. Los nombres de otros sistemas llevan el dueño en «Dónde se cita»: la historia de ese sistema los usa tal cual.

En la columna «Dónde se cita»: C = `logistica/caminos`; T = `interfaz/herramientas-de-trazado` (especificación y pruebas); E = su extensión; A16 y A17 = ADR-0016 y ADR-0017.

### Motivos, avisos y notas

| Español | Inglés | Dónde se cita |
|---|---|---|
| `union_ramas` | `junction_branches` | T |
| `union_sobre_cruce` | `junction_on_crossing` | T |
| `separacion_nodos` | `node_spacing` | T |
| `anillo_minimo` | `min_ring` | T |
| `ajuste_terreno` | `terrain_adjustment` | T |
| `radio_minimo` (camino) | `min_radius` [PREGUNTA: aplicada la recomendada un código por documento; alternativa: un solo `min_curve_radius` para `radio_minimo` y `radio_curva_min`] | T |
| `radio_curva_min` (acequia) | `min_curve_radius` | E |
| `limite_jugador` | `player_limit` | T |
| `pendiente_max` | `max_slope` | T |
| `solape` | `overlap` | T |
| `altura_pilar` | `pillar_height` | T |
| `pendiente_tablero` | `deck_slope` | T |
| `pasarela_sobre_ocupado` | `footbridge_over_occupied` [PREGUNTA: aplicada la recomendada `footbridge` para «pasarela»; alternativa: `walkway`] | T |
| `pilares_recolocados` | `pillars_repositioned` | T |
| `tablero_corta_terreno` | `deck_cuts_terrain` | T |
| `pasarela_se_perdera` | `footbridge_will_be_lost` | T |
| `agua_sobre_tablero` | `water_over_deck` | T |
| `camino_cortado` | `road_cut_off` [PREGUNTA: aplicada la recomendada `cut_off`, que no se confunde con el corte de tierra (`cut`); alternativa: `road_severed`] | C |
| `intransitable_ahora` | `impassable_now` | T |
| `muro_sin_apoyo` | `wall_without_support` | T |
| `acopio_corta_camino` | `stockpile_blocks_road` [PREGUNTA: aplicada la recomendada `stockpile` para «acopio» (`pile` es «montón»); alternativa: `depot`] | T |
| `bordes_se_cortan` | `edges_intersect` | T |
| `separacion_bordes` | `edge_spacing` | T |
| `talud` | `slope_too_steep` | T |
| `rampa_empinada` | `ramp_too_steep` (la rampa de unión supera la pendiente máxima del tipo; parámetros: desde y hasta a lo largo del tramo, en mm; clave `tools.reason.ramp_too_steep`; historia 072) | T |
| `talud_no_cabe` | `batter_does_not_fit` [PREGUNTA: aplicada la recomendada `batter` para «talud»; alternativa: `side_slope`] | T |
| `altura_muro` | `wall_height` | T |
| `sin_desnivel` | `no_height_difference` | T |
| `sin_tierra` | `no_earth` | T |
| `ancho_llano` | `flat_width` | T |
| `tramo_sin_excavar` | `segment_not_excavated` | T |
| `conexion_agua` | `water_connection` | T |
| `columna_bloqueada_acequia` | `column_locked_by_ditch` | T |
| `destino_no_suelto` | `destination_not_loose` | T |
| `material_insuficiente` | `insufficient_material` | T |
| `manda_camino_existente` | `existing_road_prevails` | T |
| `sin_sendero` | `no_trail` [PREGUNTA: aplicada la recomendada `trail` para «sendero»; alternativa: `footpath`] | T |
| `ya_empezado` | `already_started` | T |
| `ya_cerrando` | `already_closing` | T |
| `lo_hecho_se_queda` (texto de la ficha) | `done_work_remains` | T |
| `en_reemplazo_sigue_abierto` (etiqueta) | `being_replaced_still_open` | T |
| `cortado` (estado) | `cut_off` | T |
| `hueco` (marca de un tramo) | `gap` | T |
| `union_T` (anuncio) | `t_junction` | T |
| `union_nodo{n→n+1}` (anuncio) | `node_junction{n→n+1}` | T |
| `prolongar` (anuncio) | `extend` | T |
| `cerrar_anillo` (anuncio) | `close_ring` | T |
| `no_se_puede_unir` (anuncio) | `cannot_join` | T |
| `cara_ocupada` | `face_occupied` | E, A16 |
| `cara_con_canal` | `face_has_channel` | E, A16 |
| `profundidad_max_acequia` | `max_ditch_depth` | E |
| `conducto_no_admitido` | `conduit_not_allowed` | E |
| `solera_no_sube` | `invert_cannot_rise` [PREGUNTA: aplicada la recomendada `invert` para «solera» (término de hidráulica); alternativa: `bed`] | E |
| `tramo_bajo_agua` | `segment_underwater` | E |

Las pruebas nombran además avisos que **no existen** (se comprueba que no salen): `margen_escaso`, `nacera_cortada`, `crecida`, `nivel_estacional`, `relleno_dique`, `cauce_redistribuye`, `cauce_en_terraza`, `luz_maxima` y `extremo_fuera_de_orilla_seca`. No se crean identificadores para ellos.

### Parámetros de uniones y geometría

| Español | Inglés | Dónde se cita |
|---|---|---|
| `union_ramas_max` | `max_junction_branches` | C, T, A16 |
| `union_distancia_min_m` | `min_junction_distance_m` | C, T, A16 |
| `union_radio_esquina_m` | `junction_corner_radius_m` | C, T, A16 |
| `union_tangente_max_m` | `max_junction_tangent_m` | C, T, A16 |
| `union_rampa_m` | `junction_ramp_m` | C, A16 |
| `separacion_nodos_min_m` | `min_node_spacing_m` | C, T, A16 |
| `radio_curva_min_m` | `min_curve_radius_m` | C, T, A16 |
| `radio_curva_min_acequia_m` (de obras hidráulicas; ADR-0026) | `min_ditch_curve_radius_m` | T, E, A16 |
| `longitud_suavizado_m` | `smoothing_length_m` | C |
| `ajuste_terreno_max_m` | `max_terrain_adjustment_m` | C, T |
| `tolerancia_geometrica_m` | `geometric_tolerance_m` | T, E, A16 |
| `tolerancia_trazo_libre_m` | `freehand_stroke_tolerance_m` | T, E, A16 |
| `tolerancia_muestreo` (valor técnico interno, 10 mm) | `sampling_tolerance_mm` | A16 |
| `tamano_tramo_m` (de terraformación) | `segment_size_m` | A16, A17 |

`junction_min_angle_deg`, ya fijado el mismo día, no sigue el orden `[min_|max_]…` de ADR-0026; los cuatro nombres de unión de arriba sí. [PREGUNTA: aplicada la recomendada el orden de ADR-0026 y no tocar la fila ya fijada; alternativa: renombrarla a `min_junction_angle_deg`, lo que ya obliga a cambiar `data/`, su esquema y su cargador]

### Familias de parámetros

Forma de ADR-0026: `[min_|max_]<frase>_<unidad>`. Una cantidad «por algo» lleva `_per_<algo>` antes de su unidad (como `mass_per_unit_kg`); una velocidad o una pendiente en m/m es un cociente de símbolos (`_m_s`, `_m_m`), como lee `QuantityConverter`.

**Anchos, longitudes y separaciones**

| Español | Inglés | Dónde se cita |
|---|---|---|
| `ancho_min_m` | `min_width_m` | C, T |
| `ancho_max_m` | `max_width_m` | C, T |
| `ancho_trazo_min_m` | `min_stroke_width_m` | T |
| `ancho_trazo_max_m` | `max_stroke_width_m` | T |
| `ancho_trazo_paso_m` | `stroke_width_step_m` | T |
| `ancho_llano_min_m` | `min_flat_width_m` | T |
| `ancho_talud_max_m` (de terraformación) | `max_batter_width_m` | T |
| `ancho_cauce_m` (de hidrología) | `channel_width_m` | C |
| `ancho_rambla_max_m` (de hidrología) | `max_wadi_width_m` | C |
| `ancho_min_acequia_m` / `ancho_max_acequia_m` / `ancho_defecto_acequia_m` (de obras hidráulicas; 2026-12-29, sustituyen a `ancho_acequia_m`, `ditch_width_m`) | `min_ditch_width_m` / `max_ditch_width_m` / `default_ditch_width_m` | E |
| `paso_ancho_acequia_m` | `ditch_width_step_m` | E |
| `separacion_pilares_m` | `pillar_spacing_m` | C, T |
| `separacion_bordes_min_m` | `min_edge_spacing_m` | T |
| `separacion_puntos_terreno_min_m` | `min_terrain_point_spacing_m` | historia 091 de herramientas de trazado |
| `radio_rescate_max_m` | `max_rescue_radius_m` | C |
| `longitud_visible_guia_m` | `guide_visible_length_m` | T, E |
| `paso_distancia_guia_m` | `guide_distance_step_m` | T, E |
| `lado_min_m` / `lado_max_m` (de edificios) | `min_side_m` / `max_side_m` | E |
| `alcance_humedad_lateral_m` (de hidrología) | `lateral_moisture_reach_m` | T, E |

**Alturas, profundidades y márgenes**

| Español | Inglés | Dónde se cita |
|---|---|---|
| `altura_pilar_max_m` | `max_pillar_height_m` | C, T |
| `altura_libre_min_m` (`min_clearance` en ADR-0014) | `min_clearance_m` [PREGUNTA: aplicada la recomendada la unidad al final en el campo de `data/` (ADR-0026); alternativa: `min_clearance`, como en la fila de ADR-0014] | C, T |
| `altura_muro_max_m` (de terraformación) | `max_wall_height_m` | T |
| `altura_escalon_min_m` / `altura_escalon_max_m` | `min_terrace_step_height_m` / `max_terrace_step_height_m` | T |
| `paso_altura_m` | `height_step_m` | T, E |
| ancho inicial de la zanja de terreno (herramienta de terreno, 088a) | `default_trench_width_m` | T, E |
| profundidad inicial de la zanja de terreno (088a) | `default_trench_depth_m` | T, E |
| profundidad máxima de la zanja de terreno (088a) | `max_trench_depth_m` | T, E |
| material inicial del muro libre (088a) | `default_wall_material` | T, E |
| contexto de controles de las herramientas de trazado (088a) | `tools` | T |
| acciones de la herramienta de terreno: excavar / rellenar / muro (088a) | `terrain_excavate` / `terrain_fill` / `terrain_wall` | T |
| acciones de paso de altura: subir / bajar (088a) | `height_step_up` / `height_step_down` | T |
| acciones de ancho de trazo: rueda / subir / bajar (088a) | `stroke_width_wheel` / `stroke_width_up` / `stroke_width_down` | T |
| acción de cancelar el último encargo de la herramienta (088d3b3) | `cancel_last_order` | T |
| `altura_max_shaduf_m` (de obras hidráulicas) | `max_shaduf_lift_height_m` | E |
| `altura_vertido_m` (de obras hidráulicas) | `discharge_height_m` | E |
| `margen_propuesta_pasarela_m` | `footbridge_proposal_margin_m` | T |
| `profundidad_vadeable_max_m` | `max_wading_depth_m` | C, T |
| `profundidad_visible_min_m` (de hidrología) | `visible_min_depth_m` | C, T, E |
| `profundidad_bajo_agua_min_m` (de terraformación) | `underwater_min_depth_m` | C, T, E |
| `profundidad_cauce_m` (de hidrología) | `channel_depth_m` | C |
| `profundidad_rambla_m` (de hidrología) | `wadi_depth_m` | C |
| `profundidad_min_acequia_m` / `profundidad_elegible_max_acequia_m` / `profundidad_defecto_acequia_m` (de obras hidráulicas; 2026-12-29, sustituyen a `profundidad_acequia_m`, `ditch_depth_m`) | `min_ditch_depth_m` / `max_chosen_ditch_depth_m` / `default_ditch_depth_m` | E |
| `profundidad_max_acequia_m` (de obras hidráulicas; tope del corte) | `max_ditch_depth_m` | E |
| `profundidad_toma_min_m` (de obras hidráulicas) | `min_ditch_intake_depth_m` | E |
| `paso_profundidad_acequia_m` / `paso_toma_acequia_m` | `ditch_depth_step_m` / `ditch_intake_step_m` | E |
| tabla de tipos de acequia (obras hidráulicas 001; 035) | `ditch_types`, con el id `earth` (hasta la 035, `narrow` y `wide`) | C |
| boca de una acequia (obras hidráulicas 037 y 044) | `mouth` | C |
| rechazo por acequia más honda que su tope (obras hidráulicas 003) | `ditch_too_deep` | C |
| comando de construir una acequia (obras hidráulicas 005) | `ditches.build` | C |
| rechazos al construir una acequia (obras hidráulicas 005) | `ditch_face_under_works`, `ditch_face_in_wall`, `ditch_face_occupied`, `ditch_face_in_stockpile` (058b), `ditch_without_faces`, `ditch_negative_slope`, `ditch_fixed_beds_unsupported` | C |
| rechazos del tamaño y la toma de una acequia (obras hidráulicas 040) | `ditch_width_out_of_range`, `ditch_depth_out_of_range`, `ditch_intake_out_of_range`, `ditch_mouth_without_hole` | C |
| extremo abierto: la cara por la que una acequia desagua (obras hidráulicas 046) | `open_end` | C |
| orden para cambiar la apertura de una compuerta (propuesto, acequias que riegan 006) | `gates.set_opening` | C |
| rechazos al poner una compuerta: ya hay una / no hay acequia (propuesto, acequias que riegan 004) | `gate_already_there`, `no_ditch_here` | C |
| tipo de acequia de piedra, en `ditch_types` (propuesto, acequias que riegan 033) | `stone` | C |
| `profundidad_pozo_m` (de obras hidráulicas) | `well_depth_m` | E |
| `desnivel_max_huella_m` (de edificios) | `max_footprint_height_difference_m` | E |
| `histeresis_agua_m` | `water_hysteresis_m` | C, T |
| `histeresis_bajo_agua_m` | `underwater_hysteresis_m` | C, T |
| `exceso_barro_mm` | `mud_excess_mm` | C |

**Ángulos y pendientes**

| Español | Inglés | Dónde se cita |
|---|---|---|
| `pendiente_max_grados` | `max_road_slope_deg` | C, T |
| `pendiente_max_transitable_grados` (`max_walkable_slope` en ADR-0014) | `max_walkable_slope_deg` [PREGUNTA: aplicada la recomendada la unidad al final en el campo de `data/` (ADR-0026); alternativa: `max_walkable_slope`, como en la fila de ADR-0014] | C |
| `angulo_talud_max_grados` (de terraformación) | `max_batter_angle_deg` | T |
| `paso_angulo_grados` | `angle_step_deg` | T, E |
| `captura_angulo_automatica_grados` | `auto_angle_snap_deg` | T, E |
| `pendiente_trazado_defecto` (de obras hidráulicas; m/m) | `default_ditch_slope_m_m` | E |
| `paso_pendiente_trazado_m_por_m` | `ditch_slope_step_m_m` | E |

**Factores, fracciones, frenos y velocidad**

| Español | Inglés | Dónde se cita |
|---|---|---|
| `factor_superficie_camino` | `road_surface_factor` | C |
| `factor_superficie_sustrato` | `substrate_surface_factor` | C |
| `factor_barro` | `mud_factor` | C |
| `factor_vado` (vadear; ya no hay vados) | `wading_factor` | C |
| `factor_infiltracion_camino` | `road_infiltration_factor` | C |
| `factor_calendario` | `calendar_factor` | C |
| `freno_veg_max` | `max_vegetation_slowdown` | C |
| `f_veg`, `f_*` (términos de la fórmula F1) | `vegetation_factor`, `*_factor` | C |
| `fraccion_trabajo_desmantelar_pasarela` | `footbridge_dismantling_work_fraction` | C |
| `nivel_pozo_seco_frac` (de obras hidráulicas) | `dry_well_level_fraction` | E |
| `apertura_media` (de obras hidráulicas) | `half_opening_fraction` | E |
| `perdida_local_conducto` (de obras hidráulicas; ADR-0020, anterior a ADR-0026) | `conduit_local_loss` | E |
| `altura_conducto_m` (de obras hidráulicas; ADR-0020) | `conduit_height_m` | E |
| `perdida_compuerta` (de obras hidráulicas; ADR-0020) | `gate_loss` | E |
| `velocidad_base_m_s` (de transporte de colonos) | `base_speed_m_s` | C |

**Senderos, tiempos, trabajo y materiales**

| Español | Inglés | Dónde se cita |
|---|---|---|
| `umbral_sendero` | `trail_threshold` | C, T |
| `umbral_borrado_sendero` | `trail_removal_threshold` | C |
| `decaimiento_uso_dia` | `use_decay_per_day` | C |
| `dias_secado_barro` | `mud_drying_days` | C |
| `dias_atasco_aviso` (de obras) | `stall_alert_days` | T |
| `hora_muestra_minima` / `hora_muestra_maxima` (de clima) | `min_sample_time_h` / `max_sample_time_h` | T |
| `horas_camino_m2` | `road_work_per_m2_h` | C |
| `horas_pasarela_m` | `footbridge_work_per_m_h` | C |
| `horas_pilares_m2` | `pillar_work_per_m2_h` | C |
| `horas_retirar_planta` | `plant_removal_h` | C |
| `horas_preparar_acopio` | `stockpile_preparation_h` | T |
| `madera_tablero_m3_por_m` | `deck_wood_per_m_m3` | C |
| `madera_pilares_m3_por_m2` | `pillar_wood_per_m2_m3` | C |
| `material_muro_camino` | `road_wall_material` | C, T |

**Interfaz del trazado**

| Español | Inglés | Dónde se cita |
|---|---|---|
| `distancia_iman_px` | `snap_distance_px` | T, E, A16 |
| `distancia_iman_max_m` | `max_snap_distance_m` | T, E |
| `metros_por_pixel_max_trazado` | `max_layout_m_per_px` | T, E, A16 |
| `activacion_automatica_perpendicular` | `auto_perpendicular_enabled` | T, E |
| `umbral_arrastre_px` (de cámara y controles) | `drag_threshold_px` | T |
| `area_min_m2` | `min_area_m2` | T, E |
| `radio_seleccion_min_px` (de cámara y controles; 139) | `min_selection_radius_px` | T, E |
| contexto de controles de Editar (139) | `edit` | T |
| acción de borrar el nodo o el tramo seleccionado (139) | `edit_delete` | T |

**Retirados por las especificaciones, no usar ni traducir:** `profundidad_hondonada_min_m`, `luz_pasarela_max_m`, `longitud_vado_max_m`, `altura_pasarela_min_m` y `altura_pasarela_max_m`.

### Zonas y edificios (extensión de trazado)

| Español | Inglés | Dónde se cita |
|---|---|---|
| `zona_no_contigua` | `zone_not_contiguous` | E |
| `celda_de_otra_zona` | `cell_in_other_zone` | E |
| `celda_con_contenido` | `cell_has_content` | E |
| `zona_vacia` | `zone_empty` | E |
| `zona_con_contenido` | `zone_has_content` | E |
| `subzona_fuera` | `subzone_outside_zone` | E |
| `subzona_solapa` | `subzone_overlaps` | E |
| `subzona_sobre_edificio` | `subzone_over_building` | E |
| `celda_no_exterior` | `cell_not_outdoor` | E |
| `superficie_minima` (motivo) | `min_surface` | E |
| `asignacion_incompatible` | `incompatible_assignment` | E |
| `edificios_se_solapan` | `buildings_overlap` | E |
| `huella_fuera_de_zona` | `footprint_outside_zone` | E |
| `huella_ocupada` | `footprint_occupied` | E |
| `medida_tipo` | `type_dimensions` | E |
| `desnivel_huella` | `footprint_height_difference` | E |
| `superficie_minima_m2` (subzona), `superficie_min_m2` (edificio) | `min_surface_m2` | E |
| `m2_por_trabajador` | `area_per_worker_m2` | E |
| `m2_por_plaza` / `m2_por_plaza_vivienda` | `area_per_place_m2` / `area_per_housing_place_m2` | E |
| `tala` / `recoleccion` / `extraccion` / `cultivo` (tipos de zona de explotación) | `logging` / `gathering` / `extraction` / `farming` | E |

## Nombres en datos, agua, comandos y montaje (2026-12-12)
Recogidos del código, de `data/` y de las notas de las historias. Los marcados «propuesto» aún no tienen código.

### Tablas y parámetros de `data/`

| Qué es | Identificador | Origen |
|---|---|---|
| tabla de tipos de camino | `road_types` | `data/logistics/roads/types.jsonc` |
| sección del guardado de las acequias | `ditches` | `src/Simulation/HydraulicWorks/` |
| parámetros de desplazamiento, uso, barro y pasarela | `road_movement` | `data/logistics/roads/movement.jsonc` |
| tabla de factor de superficie campo a través, con id = sustrato | `road_surfaces` (campo `surface_factor`) | `data/logistics/roads/surfaces.jsonc`; sustituye a `substrate_surface_factor` |
| límites de caminos | `road_limits` | `data/logistics/roads/limits.jsonc` |
| parámetros del núcleo del agua | `water_core` | `data/water/core/core.jsonc` |
| lámina mínima (m) con la que el agua se mueve | `min_flow_depth_m` | `data/water/core/core.jsonc` |
| franjas del día | `day_bands` | `data/game/time/day_bands.jsonc`; montaje 003 |
| IDs de las franjas: noche, amanecer, trabajo de mañana, mediodía, trabajo de tarde, velada | `night`, `dawn`, `work_morning`, `midday`, `work_afternoon`, `evening` | `day_bands.jsonc` |
| entradas de la creación de la partida (propuesto) | carpeta `data/game/setup/` | estado-de-la-partida 002; D22 del 2026-12-12 |
| parámetros de terraformación (propuesto) | carpeta `data/world/terraforming/` | terraformación 001; D22 |

Estos nombres de `data/` no coinciden con las filas de «Caminos y trazado». Manda el de `data/` [PREGUNTA: aplicada la recomendada: no renombrar los datos; alternativa: renombrarlos a los de las filas]:

| En `data/` | Fila anterior |
|---|---|
| `max_wadeable_depth_m` | `max_wading_depth_m` |
| `min_clearance_height_m` | `min_clearance_m` |
| `max_pier_height_m`, `max_pier_spacing_m` | `max_pillar_height_m`, `pillar_spacing_m` |
| `path_creation_use`, `path_erasure_use` | `trail_threshold`, `trail_removal_threshold` |
| `pier_build_hours_per_m2`, `deck_build_hours_per_m` | `pillar_work_per_m2_h`, `footbridge_work_per_m_h` |
| `pier_wood_m3_per_m2`, `deck_wood_m3_per_m` | `pillar_wood_per_m2_m3`, `deck_wood_per_m_m3` |
| `dismantle_work_fraction` | `footbridge_dismantling_work_fraction` |
| `mud_drying_days_world` | `mud_drying_days` |

### Tipos del agua

| Qué es | Identificador |
|---|---|
| contrato del solver / gemela de CPU | `IWaterSolver` / `CpuWaterSolver` |
| estado / lámina de un paso / parámetros | `WaterState` / `WaterSheet` / `WaterSolverParameters` |
| resumen por trozo y su fila | `WaterChunkSummary` / `ChunkWater` |
| planificador de subpasos | `WaterSubstepPlanner` |
| entradas del paso | `WaterStepInput` |
| cambio de cota de la cama / extracción / traspaso / aporte / lluvia por región | `BedElevationEdit` / `WaterWithdrawal` / `WaterTransfer` / `WaterDeposit` / `RegionalRain` |
| publicador de la cota máxima por trozo / su réplica (propuesto) | `WaterCeilingPublisher` / `WaterCeilingMirror` |
| procesos | `water.inputs`, `water.step`, `water.publish` |
| sistema del hash del agua | `water` |

### Comandos y procesos

| Qué es | Identificador | Origen |
|---|---|---|
| comandos de recursos | `resources.enter`, `resources.enter_loose`, `resources.enter_transit`, `resources.leave`, `resources.reserve`, `resources.cancel_reservation`, `resources.pick_up`, `resources.deliver`, `resources.release_commitment`, `resources.remove_storage`, `resources.set_storage_availability` | código |
| construir un camino | `roads.build` | código (caminos 010) |
| cancelar un camino (por camino, respeta lo hecho; se registra en el montaje 019) | `roads.cancel` | código (caminos 010c) |
| proceso del agua de cada sitio de camino (con histéresis y cadencia) | `roads.site_water` | código (caminos 023) |
| nota del plano: sitio intransitable ahora | `impassable_now` | código (caminos 023) |
| editar un camino | `roads.move_node`, `roads.split_section`, `roads.delete_segment`, `roads.dismantle` | código (caminos 011); se registran en el montaje 019 |
| borrar varios tramos, todos o ninguno | `roads.delete_segments` | herramientas 137 |
| borrar una curva generada entera (provisional) | `roads.delete_curve` | herramientas 080; ADR-0016, nota del 2026-12-22 |
| comando y proceso de rescate (propuesto) | `roads.rescue` | caminos 020 |
| procesos de caminos (propuesto) | `roads.daily`, `roads.route_grid` | caminos 014 a 016 |
| confirmar un encargo de terraformación (versión 9: muros de contención, con el largo opcional de la línea de cada uno; forma de lo excavado, `ExcavationShape`, en el encargo y en cada parte; en `Batch`, las demás partes `WorkOrderPart` de un lote que se valida entero; y la huella de lo visto, `WorkOrderFingerprint`, opcional) | `terraforming.confirm` | código (terraformación 007, 012-1, 019-1, 019-3 y herramientas 093 y terraformación 050) |
| colocar un acopio / dar por preparado / recibir material / vaciar / retirar | `terraforming.place_stockpile`, `terraforming.prepare_stockpile`, `terraforming.stockpile_receive`, `terraforming.empty_stockpile`, `terraforming.retire_stockpile` | código |
| reservar la tierra de los rellenos / liberar la tierra o la piedra de un tramo parado | `terraforming.reserve_earth`, `terraforming.release_stalled_earth` | código |
| sistema del estado de los acopios | `world.terraforming.stockpiles` | código |
| bit de ocupación de una celda cerrada al paso | `NoWalking` (`CellOccupancy`) | código |
| demoler un muro | `terraforming.demolish_wall` | código (terraformación 012b) |
| cancelar un encargo | `terraforming.cancel` | código (terraformación 015) |
| extraer celda (etapa Terrain; puerto `IExtractionDelivery` hacia minería) | `terraforming.extract_cell` | código (terraformación 020) |
| liberar la tierra comprometida de un encargo en cierre que termina (lo emite `UnderwaterProcess`; un proceso no escribe en almacenes) | `terraforming.release_ended_order` | código (terraformación 017); se registra al cablear ADR-0029 |
| proceso del agua sobre un tramo | `terraforming.underwater` | código (terraformación 017) |
| editar un muro: subir o bajar una misma cantidad (D96), ampliar (propuesto) | `terraforming.edit_wall` | terraformación 030-1 a 033 |
| procesos de atributos, trabajo y necesidades | `attributes.daily`, `work.assign`, `needs.step` (propuestos), `needs.shelter` | montaje 007 a 009 |
| proceso: auditoría de conservación de recursos (fase 1) | `resources.audit` | montaje 016; lo registra 010a |

### Motivos de los evaluadores y rechazos (2026-12-13, del código)

Motivos de rechazo de `terraforming.confirm` (`WorkOrderRejections`, códigos 1 a 12; los 9 a 11, en la tabla siguiente):

| Qué es | Identificador |
|---|---|
| alguna celda fuera del mapa | `not_on_map` |
| hay un edificio en la huella | `building_in_footprint` |
| hay una obra hidráulica | `hydraulic_work` |
| solapa con otro encargo sin terminar | `overlaps_work_order` |
| el talud no llega al terreno | `batter_does_not_land` |
| pendiente excesiva (la misma que la fila `talud` de «Motivos, avisos y notas») | `slope_too_steep` |
| el material de un muro no existe (`UnknownWallMaterial`, código 7) | `unknown_wall_material` |
| el encargo quita el apoyo a un muro o una pared de roca (`WallWithoutSupport`, código 8) | `wall_without_support` |
| el encargo está mal formado y el comando no se puede enviar: nada trazado, celdas repetidas, muro sin celdas u orientación, altura y coronación a la vez (`MalformedOrder`, código 12; sin texto propio) | `malformed_order` |

Motivos de los muros editables y apilados (propuestos, terraformación 027 a 035):

| Qué es | Identificador |
|---|---|
| la altura pedida o la de la pila pasa del máximo del material | `wall_too_high` |
| bajar un muro dejaría algún segmento a 0 (D96, terraformación 032-1); en el encargo, altura 0 o menor, o línea de menos de 1 mm por celda | `wall_too_low` |
| muro nuevo sobre las celdas de otro | `cell_already_walled` |
| piedra apilada sobre madera | `stone_over_wood` |
| editar o demoler un segmento que sostiene otro muro | `wall_carries_load` |

Motivos «no construible» del evaluador de caminos (`RoadPlanReasons`, del código):

| Qué es | Identificador |
|---|---|
| terraformación no admite las obras de tierra del tramo (parámetro: su motivo) | `earthworks_rejected` |
| unión en T o en X sobre un tramo con la obra empezada o bloqueada, o sobre la obra nueva de un tramo En reemplazo; sin empezar, se parte (parámetro: tramo) | `unfinished_road` |
| unión sobre un tramo En reemplazo, o en un nodo cuyo único tramo vivo lo es (parámetro: tramo En reemplazo; texto `tools.reason.road_being_replaced`) | `road_being_replaced` |
| el eje se sale del mapa | `off_map` |

Diagnósticos técnicos de traslados de agua (`RejectedTransfers`, sin texto para el jugador, no van a localización):

| Qué es | Identificador |
|---|---|
| dos traslados piden la misma fuente en el mismo paso (se rechaza el segundo en orden canónico) | `water.transfer_source_repeated` |
| dos peticiones de la misma clave no caben en un entero (se rechaza la mayor) | `water.transfer_units_overflow` |

Motivos de ajuste del evaluador de caminos (`RoadPlanReasons`), además de `node_spacing`, `min_ring` y `overlap`:

| Qué es | Identificador |
|---|---|
| el trazo se mueve a un nodo cercano y se une a él (parámetro: nodo) | `joined_node` |
| el trazo va a lo largo de un camino y lo reutiliza (parámetro: tramo) | `reused_road` |
| el ancho pedido se sale del rango del tipo y se queda en el límite (parámetros: pedido y usado) | `adjusted_width` |
| un nodo de rasante fija no queda a la altura del clic o a la escrita (parámetros: original y ajustada) | `adjusted_height` |

### Ajustes de cámara (`Presentation`)

Claves que escribirá la historia 015a de render-del-terreno-y-camara; todavía no hay archivo en `data/`. Las 18 primeras las fija su historia 007; las 7 últimas salen de las propiedades de `CameraSettings` [PREGUNTA: aplicada la recomendada: la forma de ADR-0026; las confirma la 015a].

| Qué es | Identificador |
|---|---|
| desplazamiento y zoom | `pan_speed_factor`, `zoom_factor` |
| distancias y vista completa | `min_distance_m`, `max_distance_cap_m`, `full_view_margin`, `view_distance_m` |
| campo de visión, giro e inclinación | `field_of_view_deg`, `rotation_speed_deg_per_s`, `pitch_speed_deg_per_s`, `min_pitch_deg` |
| vista inicial | `initial_pitch_deg`, `initial_distance_m` |
| altura sobre el suelo | `min_height_above_ground_m` |
| inclinación mínima de lejos | `far_min_pitch_deg`, `pitch_ref_distance_m`, `pitch_far_distance_m` |
| duración de un vuelo | `min_flight_duration_s`, `max_flight_duration_s` |
| rotación inicial / recorrido del vuelo más largo | `initial_yaw_deg`, `flight_ref_distance_m` |
| órbita con el ratón / ángulo rasante | `orbit_sensitivity_deg_per_px`, `min_grazing_angle_deg` |
| desplazamiento por el borde | `edge_scroll`, `edge_margin_px` |
| vuelta suavizada tras un límite (`SmoothingSeconds`) | `smoothing_time_s` |

### Raíz de composición (propuesto, montaje 004 a 019)

| Qué es | Identificador |
|---|---|
| raíz de composición / su petición / sus puertos | `GameSession` / `SessionRequest` / `SessionPorts` |
| neutro de un sistema sin código (prefijo) / lista de sistemas ausentes | `Absent…` / `AbsentSystems` |
| carga única del juego base | `BaseGameContent` |
| puerto ausente: agua para beber de necesidades (propuesto; hoy `water`) | `needs_water_source` (montaje 018) |
| sección del registro de órdenes en el guardado | `command-log` |
| autoload de `Game` que monta la partida (propuesto) | `SessionHost` (montaje 013) |

## Comida que se estropea y nopal (propuesto, 2026-12-30)
De las especificaciones aprobadas; todavía sin código ni datos. Épica: `production/epics/comida-y-nopal.md`.

| Qué es | Identificador | Origen |
|---|---|---|
| vida media de un recurso (días) / factor de la condición de guarda | `half_life_days` / `storage_life_factor` | recursos, regla 11; almacenamiento |
| tuna / tuna seca (la planta es `prickly_pear`) | `prickly_pear_fruit` / `dried_prickly_pear` | recursos, regla 12 |
| proceso de secar la tuna | `dry_prickly_pear` | procesos, regla 14 |
| despensa / secadero (subzona) | `pantry` / `drying_yard` | edificios, regla 2; zonas |
| zona de desbroce / tipo de trabajo de retirar plantas | `clearing` / `clear_plants` | zonas, regla 14; recolección |
| dispersión lejana por fruta no cosechada | `fruit_kg_per_far_seed`, `far_dispersal_radius_m`, `far_establishment_probability` | vegetación, regla 28 |
| plaga del nopal | `pest_radius_m`, `pest_min_hosts`, `pest_host_share`, `pest_annual_probability`, `pest_years_to_kill`, `pest_spread_m` | vegetación, regla 30 |
| propósitos de azar | `vegetation.far_dispersal`, `vegetation.prickly_pear_pest` | vegetación, reglas 28 y 30 |

## Preguntas abiertas

Las marcadas arriba como `[PREGUNTA]` en «Caminos y trazado», todas con la opción recomendada aplicada:
1. `radio_minimo` y `radio_curva_min`: dos códigos (`min_radius`, `min_curve_radius`) o uno solo.
2. «pasarela»: `footbridge` o `walkway`.
3. «cortado»: `cut_off` o `severed`.
4. «acopio»: `stockpile` o `depot`.
5. «talud»: `batter` o `side_slope`.
6. «sendero»: `trail` o `footpath`.
7. «solera»: `invert` o `bed`.
8. Orden de `junction_min_angle_deg`: dejarlo o renombrarlo a `min_junction_angle_deg`.
9. `min_clearance_m` y `max_walkable_slope_deg` en `data/`, o sin unidad como las filas de ADR-0014.
10. Nombres de `data/` de caminos frente a las filas de «Caminos y trazado»: mantener los de `data/` (aplicada) o renombrarlos.
