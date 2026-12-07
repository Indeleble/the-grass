---
titulo: Glosario de identificadores
sistema: arquitectura
estado: borrador
fecha: 2026-12-07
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
| fertilidad (por edad) | `fertility` |
| puntos de referencia de salud; pendiente del riesgo; factor de salud mínimo y máximo | `health_reference_points`, `health_risk_slope`, `health_factor_min`, `health_factor_max` |
| factor de riesgo por carencia | `deprivation_risk_factor` |
| formación de parejas: tasa anual, edad mínima, diferencia máxima de edad, espera de viudedad | `pair_formation_rate_per_year`, `pair_min_age_years`, `pair_max_age_gap_years`, `widowhood_wait_years` |
| concepción: tasa anual; gestación en días naturales; espera posparto | `conception_rate_per_year`, `gestation_natural_days`, `postpartum_wait_years` |
| especie funeraria; viabilidad mínima | `funerary_species`, `funerary_min_viability` |
| álamo / taray (IDs provisionales hasta el catálogo de vegetación) | `poplar` / `tamarisk` |
| listas de nombres: mujer, hombre, neutra | `female_names`, `male_names`, `neutral_names` (conjunto `lifecycle_names`) |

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
| parámetro: ángulo mínimo entre ramas de una unión, en grados. Aún no existe en `data/`; el margen de los límites de 30° y 20° lo decide la historia que los aplique (TD-156) | `union_angulo_min_grados` | `junction_min_angle_deg` |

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

`junction_min_angle_deg`, ya fijado el mismo día, no sigue el orden `[min_|max_]…` de ADR-0026; los cuatro nombres de unión de arriba sí. [PREGUNTA: aplicada la recomendada el orden de ADR-0026 y no tocar la fila ya fijada; alternativa: renombrarla a `min_junction_angle_deg` antes de que exista en `data/`]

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
