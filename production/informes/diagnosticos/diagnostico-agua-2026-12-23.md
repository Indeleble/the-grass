---
tipo: diagnostico
fecha: 2026-12-23
sesion: r679-diagnostico-agua
rama: sesion/r679-diagnostico-agua
commit-medido: bb8ae57a
semilla: development
estado: borrador
---

# Diagnóstico del agua: crecida y lámina fuera del mapa (2026-12-23)

## Respuesta corta
- **A. No entra más agua de la que sale.** El balance cierra al m³ cada día. El volumen se estabiliza el día 1 (47.120 m³) y no crece: solo sube durante el pico (días 4–6, 61.941 m³) y vuelve el día 7. El cauce antiguo se llena el **día 1, antes del pico**. Ocurre porque el caudal base de primavera (1,83 m³/s en tiempo de mundo) es unas 4–5 veces lo que cabe en el cauce de 1 celda. **Veredicto: crecida prevista** (decisión del usuario del 2026-12-01: pregunta 17 de hidrología y su gemela de generación), **pero más extensa** de lo que describe la especificación: es una lámina de 8 cm en todo el lecho seco de 120 m, no un desborde «al límite». Además el asentamiento no se hace con días del solver (regla 16; historia 021c, bloqueada): el jugador ve el llenado en directo durante el día 1.
- **B. Causa probable aguas arriba, sin confirmar aguas abajo.** El terreno se dibuja bajando hacia `ground_level` = 0 m en el borde de sus regiones, que en los bordes cercanos (x=0, z=0) coincide con el borde del mapa. La lámina se dibuja hasta el borde a su nivel (5,9 m en la entrada) y queda en el aire sobre un terreno que se hunde. La entrada del río está justo en z=0.

## Cómo se midió
Un test desechable (sin commit; en `tests/Simulation.Tests/ZzProbe/`, ya borrado) crea la partida como `HostedGame` (`BaseGameContent.NewGame`, semilla `development` de `src/Game/HostedGame.cs:30`) y la corre en Release con el gemelo de CPU; cada día exporta el estado. Se midieron 18 días: el proceso se cortó en su tope de 2 h (el día 1 tarda ~25 min por el transitorio y los demás ~3 min). El juego usa el solver de GPU (`HostServices.Water`, `src/Game/HostedGame.cs:19`). Ese solver es un gemelo entero del de CPU (ADR-0012, «Determinismo»; `src/WaterGpu/GpuWaterSolver.cs:17-20`), así que cabe esperar las mismas cifras. A 50x solo cambia cuántos pasos se ven por segundo.

**Ausentes en la partida** (`AbsentSystems`): `climate`, `soil`, `soil_moisture`, `vegetation`… No hay lluvia (`AbsentRain`), ni infiltración, ni evaporación, ni acuífero. La única salida son las celdas de salida, así que esas columnas valen 0.

Geometría: **1 celda de entrada** (x 961, z 0, lecho 5,38 m) y **1 de salida** (x 1144, z 1999, lecho 1,00 m), con un cauce de 3.736 celdas (~1 celda de ancho). La salida drena: queda a 0 en cada subpaso (`WaterSources.Drain`, `src/Simulation/Water/WaterSources.cs:153`) y saca lo que entra.

## Tabla por día (m³; evaporación, infiltración, acuífero y lluvia = 0 por ausentes)
| Día | Entrada base | Pico | Salida | Volumen al cierre | Visibles en el cauce | Visibles fuera (lecho seco + rambla) | Cierre V₀+E−S−V |
|---|---|---|---|---|---|---|---|
| 0 (asentado) | — | — | — | 17.000 | 3.736 | 0 | — |
| 1 (parcial, desde 06:07) | 117.464 | 0 | 87.344 | 47.119 | 3.735 | 113.308 + 245 | 1 (redondeo) |
| 2, 3 | 157.788 | 0 | 157.788 | 47.119 | 3.735 | 113.308 + 245 | 0 |
| 4 | 157.788 | 103.104 | 246.070 | 61.941 | 3.735 | 116.225 + 253 | 0 |
| 5, 6 | 157.788 | 103.680 | 261.468 | 61.941 | 3.735 | 116.224 + 253 | 0 |
| 7 | 157.788 | 576 | 173.185 | 47.120 | 3.735 | 113.308 + 245 | 0 |
| 8 a 15 | 157.788 | 0 | 157.788 | 47.120 | 3.735 | 113.305–113.308 + 245 | 0 |
| 16 (verano 1) | 16.567 | 0 | 46.727 | 16.960 | 3.735 | 0 + 48 | 0 |
| 17, 18 | 15.778 | 0 | 15.778 | 16.960 | 3.735 | 0 + 48 | 0 |

El resumen llega con R = 8 pasos de retraso (`read_delay_steps`): por eso el día 4 trae 576 m³ menos de pico y el día 7 trae 576 m³ de más. Una celda es visible desde 0,05 m. Lámina media fuera del cauce: 8 cm en régimen y 11 cm en el pico. Calado en el cauce: 0,52–0,64 m, el de un cauce lleno.

## A. Causas y comparación con la especificación
- **Regla 2 y F1:** se cumplen. La base es 0,3 × 487/80 = 1,826 m³/s → 157.788 m³/día (`RiverInflow.cs:42-46`).
- **Regla 3:** se cumple. El pico cae los días **4, 5 y 6** de primavera del año 1, son +1,2 m³/s sin factor de calendario (`RiverInflow.cs:49-51`) y empieza entre el día 2 y el 13 (`FloodPeak.cs:45-52`). La captura del día 6 a las 07:27 es el último día del pico. La del día 3, de antes del pico, ya muestra el cauce lleno.
- **Regla 13:** se cumple. Hay una celda de salida porque el cauce de 3 m ocupa 1 celda en la rejilla de 2 m. Drena sin remanso: la salida iguala a la entrada desde el día 2.
- **Regla 14 y casos límite («Crecida anual de primavera»):** la especificación espera un calado de ~0,48 m «al límite» y una «lámina fina». Medido: el cauce va lleno (0,52 m) y **unos tres cuartos del caudal** van en lámina por todo el lecho seco (45 ha visibles), toda la primavera, no solo en el pico. Tras el pico el agua baja en menos de un día (tiempo de residencia: 47.000 m³ / 1,83 m³/s ≈ 7 h). En verano el lecho se seca el primer día y quedan 7.278 m³ en películas de menos de 5 cm, que no se van porque no hay evaporación ni infiltración montadas.
- **Regla 16 (asentamiento):** no se cumple. `SessionWaterSettlement.Settle` (`src/Simulation/Session/SessionWaterSettlement.cs:18-20`) solo hace el relleno analítico: 1,05 m de régimen **solo sobre las celdas del cauce** (`WaterSettlingStart.AddRegime`, `src/Simulation/Water/WaterSettlingStart.cs:70-85`), una franja de agua 0,6 m por encima del lecho seco. El solver la derrama en las primeras horas. Es la historia 021c («días del solver en el asentamiento»), bloqueada. No es un defecto nuevo, pero explica el «va ganando volumen» de las primeras horas: el volumen pasa de 17.000 a 47.000 m³.
- **La rambla:** solo crece de 245 a 253 celdas visibles en el pico. Es remanso en su desembocadura, no agua que «sube».

## B. Lámina fuera del mapa (CA-H026-4)
- El terreno se dibuja desplazado media celda (`TerrainRenderGrid.cs:36`) y solo tiene margen más allá del mapa en los bordes lejanos: 48 celdas en x y z = 2000–2047 (`TerrainRenderGrid.cs:9-10`, `:89-91`). En los bordes cercanos (x=0, z=0) la región empieza en el borde del mapa.
- El sombreador del terreno lleva siempre la altura hacia `ground_level` en el borde de la región (`terrain_surface.gdshader:264`; también en `:421-423` con `_background_mode = 1`, `:59`; `ground_level = 0`, `:91`). En z=0 el suelo cae de ~5,4 m a 0 en las últimas celdas, a lo ancho de unas pocas celdas, y más cuanto más grueso es el LOD lejano.
- La lámina solo se recorta fuera de [0, `map_cells` × `cell_side_m`] (`water_surface.gdshader:75-76`). Los vértices de fuera toman el nivel de la celda del borde (`:32`, `:56`), así que en z=0 queda a 5,9 m sobre un suelo que baja a 0: se ve «fuera del mapa» y «levantada». **Aguas arriba encaja con lo medido** (la entrada está en z=0).
- **Aguas abajo (z=1999) no queda explicado:** la caída de la región está 96 m más allá del final de la lámina. Hipótesis sin confirmar: con el LOD grueso de lejos, un cuadrado de la malla del terreno que cruza z=4096 m arrastra hacia 0 el terreno de antes de 4000 m.
- **Prueba que lo confirma** (con ventana): captura rasante en z≈0 y en z≈3995. Después, por `run_script`, se pone `ground_level` del material del terreno a la altura del borde (5,4 y 1,0) o `_background_mode` a 0 y se repite la captura. Si el saliente desaparece, queda confirmado. Si aguas abajo sigue, se repite con la cámara a 100, 400 y 1000 m.

## Fichas de arreglo propuestas
1. **H-agua-asentamiento-régimen** (hidrología, núcleo; alternativa barata a 021c o primer paso de ella). Reparto del régimen sobre la sección compuesta (cauce y lecho seco) en `ChannelSteadyDepth.cs` y `WaterSettlingStart.cs` (2 archivos y sus tests). Criterios: con la semilla `development`, el volumen asentado queda a ±10 % de 47.120 m³ y las celdas visibles a ±5 % de 117.288 (3.735 + 113.308 + 245); entre el asentamiento y el final del día 1, |ΔV| < 10 %.
2. **[PREGUNTA: recomendada (b), no aplicada: es un cambio de diseño] Calibración del cauce** (`data/world/map_generation/map_generation.jsonc`; pasa por `/propagate-design-change`, porque cambia la decisión del 2026-12-01). (a) `spring_inflow_m3_per_s` 0,06: obligaría a subir `flood_peak_inflow_factor` a ~20, fuera de su rango 1–10. (b) **`channel_width_m` 6 y `channel_depth_m` 1,0**: por Manning caben ~3,5 m³/s con S ≈ 0,0006, así que la base (1,83) y el pico normal (3,03) irían por el cauce y desbordaría el pico de un año húmedo (4,8 m³/s). Es estimación ±30 %, no una frontera: el pico normal queda solo un 13 % bajo los 3,47 m³/s, S ≈ 0,0006 es el extremo bajo (con sinuosidad ~1,26 ronda 0,0009) y el ancho rasterizado varía entre 2 y 4 celdas según la orientación (`ChunkRelief.IsInChannel`). La frontera real la da la medición. **Efectos de diseño de (b):** (i) con `channel_depth_m` 1,0 igual a `floodplain_height_above_channel_m` 1, el lecho seco queda a la cota de la llanura y desaparece el escalón de 0,5 m; el desborde del año húmedo ya no se queda en los 120 m del lecho seco, también cubre la llanura (campos, meandros abandonados). (ii) El pico normal deja de desbordar, lo que contradice la regla 14 y la decisión del 2026-12-01 («al límite» en el pico; D12: la llanura «puede» inundarse en crecida normal): se pierde la crecida anual visible. **Alternativa (c)** que conserva la decisión: `channel_width_m` ≈ 8–10 con un hondo de 0,5–0,6 (por Manning caben 2,1–2,2 m³/s: la base va por el cauce y el pico normal desborda poco sobre el lecho seco), o subir también `floodplain_height_above_channel_m`. **Decisión del usuario, 2026-12-23:** descarta ensanchar el cauce (a y c con más ancho) y prefiere bajar el caudal: «muy poquita agua al principio, la justa para la vegetación mínima». Queda pendiente fijar el caudal concreto (la opción (a) exige subir `flood_peak_inflow_factor` fuera de rango, a revisar con `/propagate-design-change`). Criterio: con la semilla `development`, sin celdas visibles fuera del cauce en primavera fuera del pico, y con ellas en el pico de un año húmedo. Hay que medir de nuevo con esta misma prueba.
3. **H-render-borde-del-agua** (render, Visual; revisa `godot-shaders-specialist`). Tres archivos: `terrain_surface.gdshader` (sin caída hacia `ground_level` dentro del rectángulo del mapa, con un uniforme `map_size_m`), `Terrain3DView.cs` (fija ese uniforme) y `water_surface.gdshader` (recorta a [`cell_side_m`/2, mapa − `cell_side_m`/2], lo que el terreno dibuja de verdad). Criterios con captura: en los bordes de entrada y de salida, con la cámara a 100, 400 y 1000 m, ningún píxel de agua queda fuera de la silueta del terreno, y el terreno no baja de su altura dentro del mapa.
