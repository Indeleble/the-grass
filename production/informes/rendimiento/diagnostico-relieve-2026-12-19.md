# Diagnóstico del relieve del valle de 4 km — 2026-12-19

Diagnóstico, no corrección (decisión del usuario del 2026-12-18: el relieve no se toca hasta ver el color). Prototipo: `prototypes/spike-mapa-visto-desde-arriba/Diagnose.cs` (`MapaCenital <raíz> <prefijo> diagnose`). Genera por `SessionValley.Generate` las semillas 1 a 4 y la 1 con una copia temporal de `data/` (borrada después) sin ruido (`tec_noise_*_height_m` = 0) y sin ruido fino. Vuelca la altura final, la forma de cada celda y el registro de correcciones.
Capturas (`production/informes/capturas/2026-12-19-diagnostico-relieve-s1-*.png`, 1 px = 2 m): `-pendiente` (0-25°, rojo > 20°), `-laplaciano` (sin sombreado), `-formas` (rojo: ramblas; amarillo: escarpes; verde: laderas; azul: celdas subidas por el drenaje) y `-sin-ruido-pendiente`.

## A. Líneas — veredicto: SEGÚN EL DISEÑO (no hay costuras de trozos ni de retículas)
- **Hilos casi verticales = las 6 ramblas laterales** (`side_wadis` = 6). Son segmentos rectos de cabeza a boca, perpendiculares al eje: `DryStreams.cs:165-182` (puntos interpolados en línea recta), `DryStreams.cs:88-89` y `NoiseMask.cs:65` (talla y máscara por el segmento cabeza-boca). Miden 800-1066 m, 8 m de ancho y 1 m de hondo. Salen en las 4 semillas, siempre 6 y siempre perpendiculares (semilla 2: valle vertical, ramblas horizontales), y siguen sin ruido.
- **Líneas paralelas al valle = los escarpes entre terrazas** (forma `Scarp`, 1,34 % del mapa; amarillo en `-formas`) y el pie de la ladera: `ValleyProfile.cs:109-125`. Tienen 14° y suben de 2,7 a 4 m, en una franja de 11 a 16 m. En la orilla norte salen oscuros porque miran al sur, contra la luz del noroeste; en la sur salen claros. Son paralelos exactos al eje porque no llevan ruido.
- **Especificación:** regla 3 (`especificacion.md:77`): terrazas en todo el valle y en las dos orillas, con un escarpe entre niveles. Regla 4 (`:87`): terrazas «sin ruido del relieve» (G5). Regla 4 (`:89`): ramblas «que bajan por las laderas y las terrazas hasta el lecho seco», con ancho, fondo y pendiente fijados; la especificación no exige ni prohíbe el trazado recto. ADR-0009 D1 y D4 (`adr-0009-generacion-del-mapa.md:96,117`) solo las nombran. La rambla recta es una elección de la implementación que cumple lo escrito, pero se lee artificial.
- **Descartado:**
  - Costuras de trozo (16 celdas, `ChunkRelief.cs:63`) y retículas del ruido (8 m = 4 celdas; 32-512 m). La media de |laplaciano| en la meseta sobre columnas y filas múltiplo de 4, 8, 16, 32, 64 y 256 celdas es 0,80-1,11 veces la media general; una costura daría mucho más de 1. Igual en las semillas 2-4 y sin ruido fino.
  - Cuantización: la unidad es 0,1 mm.
  - Artefacto de la imagen: las líneas salen igual en el laplaciano sin sombreado.
- **Manchas de la meseta (lisas y rugosas):** las lisas son el relleno de depresiones del remate (regla 5.2, `Drainage.cs:43-91`; ADR-0009 D5 acepta «56 % de las mesetas»). Ha subido el 57,5 % de la meseta (media 2,82 m, máx. 13,96 m); el 57,3 % queda a menos de 0,5° de pendiente. Las rugosas son la parte del ruido que queda por encima del punto de desagüe. Es según el diseño y es la causa principal de que la meseta se vea plana.

## B. Altura de 54 m frente a `max_height_m` 150 — veredicto: SEGÚN EL DISEÑO (150 es un tope, no un objetivo)
Cuenta con los valores de `data/` (medida en la semilla 1; sin ruido, la meseta queda entre 37,91 y 42,25 m, que confirma el perfil):

| Componente | Valor |
|---|---|
| Suelo del valle (salida y caída por ADR-0009 D3) | 1,00 m en la salida; cae 4,35 m en 4019 m de eje → 5,35 m en la entrada |
| Llanura | +1 m |
| 2 terrazas × 4 m (alturas absolutas, `ValleyProfile.cs:111`) más la caída de la última, 250 m × tan 0,3° = 1,31 m | 10,31 m |
| Ladera: `min_hillside_width_m` × tan(`tec_target_scarp_slope_deg` 14°) / 1,875 = 200 × 0,2493 / 1,875 (`ValleyProfile.cs:46`) | +26,59 m → meseta a 36,90 m sobre el suelo |
| Ruido de la meseta: ±`tec_noise_plateau_height_m` 15 × ruido grueso en [-1, 1] (`NoiseMask.cs:45-48`) | medido: −10,80 a +12,51 m (p99 +8,65) |
| **Máximo** | teórico 5,35 + 36,90 + 15 = **57,25 m**; medido **54,33 m** (semillas 2-4: 54,46 / 54,69 / 51,97) |

- `max_height_m` solo interviene en dos sitios: el recorte del relieve libre (`ChunkRelief.cs:170-187`; regla 4, `especificacion.md:92`), con **0 celdas recortadas**, y la validación V4 (`:261`: 0,0005 × 1,5 × √2 × 4000 + 1 + 8 + 1,31 = 14,55 m ≤ 150). Ninguna regla lleva el relieve hacia 150. La tabla de parámetros (`:330`) llama a `max_height_m` «desnivel total» y dice que si es bajo el valle sale «plano»: esa intención no está en ninguna regla.
- `max_natural_slope_deg` (20°) no fija la ladera: es solo un tope. Con 20° en vez de 14° la ladera subiría 38,8 m (+12 m).
- Distribución (semilla 1):
  - altura: p50 35,84 m, p90 44,35 m, p99 48,63 m;
  - pendiente: p50 0,33°, p99 14,81°, p99,9 18,66°; 0,07 % de las celdas por encima de 20°;
  - superficie: meseta 49,2 %, ladera 10,0 %, terrazas 25,0 % más escarpes 1,3 %, llanura 11,1 %, lecho seco 2,9 %.

## Propuestas (sin aplicar)
1. `[PREGUNTA]` **Ramblas con trazado natural** (que sigan la pendiente y se curven o se ramifiquen). Historia de generación: `DryStreams.cs`, `NoiseMask.cs` (máscara por polilínea en vez de por segmento) y `GeneratedMap.cs:25` (versión del generador), con sus tests. Cabe en la especificación tal como está; conviene añadir una frase sobre el trazado por `/propagate-design-change`.
2. `[PREGUNTA]` **Escarpes menos rectos** (detalle local en el borde de las terrazas). Choca con G5, «terrazas sin ruido» (regla 4): es un cambio de diseño y va por `/propagate-design-change`.
3. `[PREGUNTA]` **Más relieve.** Opciones:
   - (a) datos: subir `tec_noise_plateau_height_m` y/o `min_hillside_width_m` en `data/world/map_generation/map_generation.jsonc` (la segunda ensancha el valle: revisar V5);
   - (b) diseño: una regla que lleve la meseta a una fracción de `max_height_m`;
   - (c) «ruido de mesetas que drene solo» (ADR-0009, `:269`, trabajo futuro), para que el relleno no aplane el 57 % de la meseta.

   Cualquiera de las tres cambia el hash del valle y pide subir la versión del generador.
