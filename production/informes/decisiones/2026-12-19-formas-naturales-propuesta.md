# Propuesta: ramblas y meandros con forma natural — 2026-12-19

Estado: **propuesta** (sin aplicar). La especificación de generación (aprobada, 2026-12-12) y ADR-0009 (aprobado) solo cambian por `/propagate-design-change` con el OK del usuario. Decisión de partida del usuario (2026-12-19): ramblas con trazado natural ya (adelantado del pulido) y un arco que no sea una media luna perfecta. No se tocan escarpes ni altura del relieve (`relieve-aparcado`). Diagnóstico previo: `production/informes/rendimiento/diagnostico-relieve-2026-12-19.md`.

## (a) Hoy
- **Ramblas** (líneas grises transversales): 6 (`side_wadis`) segmentos rectos de cabeza a boca, perpendiculares al eje, 800-1066 m, 8 m de ancho y 1 m de hondo fijos. Puntos en línea recta: `src/Simulation/MapGeneration/DryStreams.cs:165-182`; tallado proyectando sobre el segmento cabeza-boca: `DryStreams.cs:88-89`; máscara del ruido igual: `NoiseMask.cs:65`. Especificación, regla 4 (`especificacion.md:89`): «bajan por las laderas y las terrazas hasta el lecho seco», ancho ≤ `ancho_rambla_max_m`, fondo `profundidad_rambla_m` exacto (CA-07e), F2 con `pendiente_rambla_min`. No exige recta; la recta es de la implementación. ADR-0009 D1/D4 (`adr-0009-generacion-del-mapa.md:96,117`) solo las nombran.
- **Meandro y charca** (arco naranja de arcilla): círculo exacto de radio `meander_radius_m` 45, ancho `meander_width_m` 6, apertura fija 200° (meandros) o 150° (charca): `AbandonedMeanders.cs:42-61`, tallado por distancia a la polilínea con ancho constante `:97-110`; la charca reutiliza el mismo arco `StartPond.cs:49-63`. La especificación lo exige así: regla 4 (`:86`, «en arco de radio `radio_meandro_m` y ancho `ancho_meandro_m`») y CA-07d (cada celda del eje a `radio_meandro_m` del centro). ADR-0009 D2 (`:109`) fija las aperturas. Aquí el círculo **sí es del diseño**: cambiarlo es cambio de especificación.

## (b) Recomendado
**Ramblas: polilínea con desvío acotado que siempre baja.** Se traza en coordenadas del valle (d = distancia al eje, t = abscisa): d baja de la cabeza a la boca a paso de una celda y t(d) = t₀ + desvío(d). El desvío es ruido de valor 1D suavizado: nodos cada `wadi_wander_wavelength_m` con un valor de `rolls.Uniform` (propósito `mapgen.wadis` ya existente, clave = rambla, número de nodo; ADR-0005/D6; sin `System.Random` ni orden de hash), interpolados con una curva de derivada continua. Acotado: |desvío| ≤ `wadi_max_wander_m` y nunca más que la mitad del hueco libre hasta la rambla o pieza vecina; el rumbo no se aparta de la máxima pendiente del perfil (la perpendicular al eje) más de `wadi_max_turn_deg` < 90°, así que d decrece siempre y el lecho, que ya se calcula como mínimo de lo anterior (`DryStreams.cs:217-238`), cumple F2. El desvío se apaga en `tec_wadi_straight_mouth_m` antes de la boca (umbral y orillas de CA-12d intactos). Ancho y fondo crecen aguas abajo: de `wadi_head_width_m` a `max_wadi_width_m` y de `wadi_head_depth_m` a `wadi_depth_m`. Afluentes: `[PREGUNTA]` recomendada **no ahora** (cada afluente pide su F2, su tramo de cruce y su recuento en CA-12h; va a la épica de pulido).
**Meandro y charca: arco de radio y ancho variables.** Mismo centro y misma colocación; el radio en cada ángulo es R·(1 − v·w(θ)), con w ∈ [0, 1] ruido de valor 1D sobre el arco (nodos cada `meander_wander_wavelength_m`, propósito `mapgen.meanders`, clave = meandro y nodo; la charca, con una palabra de clave propia que no choca con las de los meandros) y v = `meander_radius_variation`; la apertura es 200° (150° la charca) ± `tec_meander_aperture_spread_deg`; el ancho va de `meander_min_width_m` en los extremos a `meander_width_m` en el centro, con una ondulación del mismo ruido: orilla irregular y extremos afilados, como un brazo muerto real. **Solo encoge** respecto a hoy (radio ≤ R, ancho ≤ `meander_width_m`): todas las reservas actuales (`DryStreams.cs:131`, `NoiseMask.cs:57`, `StartPond.cs:31-37`, `AbandonedMeanders.cs:113-121`) siguen siendo cotas válidas y no se tocan. Se conservan: charca ≤ 500 m del inicio (está a ~100 m del vértice; V9 no cambia), conexión recta desde el primer punto real del arco al cauce (`StartPond.cs:61` deja de usar R·sin), fondo bajo el cauce, meandros dentro de la llanura, sin tocar el cauce y con el desagüe sobre la orilla (CA-07c).

## (c) Cambios de documentos (todos por `/propagate-design-change`, modo admin)
- **Especificación, regla 4, viñeta llanura:** «depresiones en arco de radio `radio_meandro_m` y ancho `ancho_meandro_m`» → «depresiones en arco de trazado irregular: el radio varía a lo largo del arco entre (1 − `variacion_radio_meandro`) × `radio_meandro_m` y `radio_meandro_m`, y el ancho entre `ancho_meandro_min_m` en los extremos y `ancho_meandro_m`».
- **Regla 3, charca:** «una depresión curva» → «una depresión curva con la forma irregular de los meandros abandonados (regla 4)».
- **Regla 4, viñeta ramblas:** añadir «Bajan siguiendo la pendiente con un trazado sinuoso: se apartan de la línea de máxima pendiente hasta `desvio_rambla_max_m` y como mucho `giro_rambla_max_grados`, sin subir nunca; se ensanchan aguas abajo desde `ancho_rambla_cabecera_m` y se ahondan desde `profundidad_rambla_cabecera_m` hasta `profundidad_rambla_m`». «Un fondo `profundidad_rambla_m`» pasa a «hasta `profundidad_rambla_m`».
- **Parámetros:** filas nuevas de (d); `radio_meandro_m` y `ancho_meandro_m` pasan a «máximo».
- **pruebas.md:** CA-07d (rangos en vez de radio exacto), CA-07e (fondo creciente), CA nuevo de forma (fichas 030 y 031).
- **ADR-0009:** D2 (`:109`), aperturas con dispersión y radio/ancho variables; D6 (`:130`), claves de los nodos del desvío; D9, tolerancia de CA-07d; nota de rendimiento (ver f).
- **Dependientes a revisar en la propagación:** hidrología (mapa estático del agua: cambian celdas, no reglas), vegetación (ribera solo de cauce y charca: sin cambio), arte (lectura de ramblas y meandros).

## (d) `data/world/map_generation/map_generation.jsonc` (permiso general para añadir claves)
| Clave nueva | Valor | Rango |
|---|---|---|
| `wadi_wander_wavelength_m` | 150 | 60–400 |
| `wadi_max_wander_m` | 60 | 0–150 (0 = recta, como hoy) |
| `wadi_max_turn_deg` | 40 | 0–60 |
| `wadi_head_width_m` | 3 | 2–`max_wadi_width_m` |
| `wadi_head_depth_m` | 0,4 | 0,2–`wadi_depth_m` |
| `meander_radius_variation` | 0,3 | 0–0,5 (0 = círculo) |
| `meander_wander_wavelength_m` | 30 | 15–90 |
| `meander_min_width_m` | 3 | 2–`meander_width_m` |
| `tec_wadi_straight_mouth_m` (técnica) | 20 | 0–60 |
| `tec_meander_aperture_spread_deg` (técnica) | 30 | 0–60 |
Validaciones nuevas: `wadi_head_width_m` ≤ `max_wadi_width_m`, `wadi_head_depth_m` ≤ `wadi_depth_m`, `meander_min_width_m` ≤ `meander_width_m`, apertura ± dispersión en (90°, 270°). Ninguna clave actual sobra ni cambia de tipo: **sin subir `schema_version` ni migración**. Solo cambia el sentido de `meander_radius_m`/`meander_width_m` (de exacto a máximo) con el mismo valor. `[PREGUNTA]` ¿renombrarlas a `max_meander_*`? Recomendado no (exigiría `schema_version` 2 y migración). Las claves nuevas entran en el hash de contenido (`MapGenerationData.cs:151`): cambia la huella de datos del guardado.

## (e) Hash, soak y tests
- **Hash del valle:** cambia. `GeneratedMap.GeneratorVersion` 5 → 6 (030) → 7 (031); dorados `CB6CFE5519777441`/`0A9AE32426D68831` (`ValleyHashTests.cs:36`) se reescriben en cada una. El punto del soak del día 1 12:00 (`f0111ffd7b28c296`) cambia: `[PREGUNTA]` renovar `tests/Simulation.Tests/soak/baseline-s1-d30.json` y crear `baseline-s1-d10.json` (decide el usuario; ficha 032).
- **Dejan de valer y se reescriben:** CA-07d `LandformTests.cs:169-190` (radio exacto); `WadiWalls_OverAScarp…` `LandformTests.cs:196-231` y `BedBeside` `:306` (dirección cabeza-boca); CA-07e (fondo exacto); dorados. **Siguen valiendo:** CA-04c (recorre pares del eje), CA-12c/CA-12d (`ValleyGuarantees.River.cs:208-227` ya mide por normales de la polilínea), CA-12h (con el desvío en la reserva del rellano), CA-07a/b/c, CA-12e. El barrido de 100 semillas se repite entero (032).

## (f) Riesgos y alternativas
- **Rendimiento:** la distancia a una polilínea de ~500 vértices por celda (16 M celdas × 6 ramblas) es cara frente a `Polyline.ToSegment`. Mitigación: candidatos por trozo (ADR-0009 D1 ya lo prevé) y criterio de tiempo en 030.
- **Cruces entre ramblas y con meandros:** acotado por el hueco libre; criterio explícito.
- **CA-12d (2) y la boca:** se protegen con el tramo recto final; si el barrido falla, subir `tec_wadi_straight_mouth_m`.
- **Alt. 1 (ramblas):** camino de máxima pendiente sobre perfil + ruido grueso sin máscara. Más «físico», pero en terrazas y llanura (sin ruido, G5) sale recto, y acopla trazado y ruido. No recomendada.
- **Alt. 2 (meandro):** espiral de Euler (clotoide doble): curva lisa de curvatura lineal; menos «perfecta» que el círculo pero aún geométrica y sin orilla irregular. Más barata de probar (CA-07d por curvatura). Segunda opción.
