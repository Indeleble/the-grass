---
titulo: ADR-0009 — Generación determinista del mapa
sistema: transversal
estado: aprobado
fecha: 2026-12-01
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/rejilla-del-terreno.md
  - docs/20-arquitectura/determinismo.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/30-investigacion/spike-generacion.md
  - docs/30-investigacion/spike-generacion-b.md
  - docs/30-investigacion/spike-terreno-agua-caminos.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
  - docs/40-decisiones/adr-0005-azar-determinista.md
  - docs/40-decisiones/adr-0006-entidades.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
  - docs/40-decisiones/adr-0008-rejilla-del-terreno.md
  - docs/40-decisiones/adr-0010-publicacion-a-la-vista.md
sustituye: nada
---

# ADR-0009 — Generación determinista del mapa

## Resumen
La especificación de `mundo/generacion-del-mapa` exige un valle que nunca falla, idéntico con la misma semilla y generado en 60 s, pero deja al ADR la técnica del esqueleto, el orden de generación, las tolerancias de la rejilla y los datos expuestos. Se decide un esqueleto analítico en C# puro (eje del valle suave como referencia de las terrazas, cauce con meandros dentro del lecho seco, relieve por trozo puro y remate global con relleno de depresiones por cota final), con el mismo resultado sea cual sea el orden y el número de hilos, y con regeneración de un trozo suelto a partir del registro de correcciones.

## Fecha de la decisión
Pendiente de aprobación (borrador del 2026-12-01). Las decisiones del usuario del 2026-12-01 están en «Decisión del usuario».

## Última verificación
2026-12-01: frente a ADR-0001, 0002, 0004, 0005, 0006, 0007, 0008 y 0010 (aprobados), a la especificación aprobada y a las medidas de SP-1 y SP-1b (una sola máquina x64). Sin código en `src/`.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-mapa-002 | Generación ≤ 60 s por fases en un equipo de referencia, 4 km (8 km sin requisito) | D13 (reparto del presupuesto; 1,2–2,3 s medidos de CPU) y criterios de validación (G y Terrain3D sin medir) |
| TR-mapa-003 | Ruido en C# puro, hash de la semilla, subsemillas por fase, independiente del orden | D6 (fases puras por trozo y globales en orden fijo; azar por clave con un propósito por fase), D7 (semilla) |
| TR-mapa-004 | Segundo plano con progreso y cancelación | D12 |
| TR-mapa-007 | Datos expuestos, registro de correcciones y ganchos de prueba | D11 |
| TR-mapa-008 | Técnica del esqueleto: cauce con descenso impuesto, máscaras, terrazas, meandros, curva del inicio, fundido y drenaje | D1 a D5 y D14 |
| TR-mapa-009 | Sin trascendentes en las comparaciones | D6 (tangentes precalculadas; remate en enteros) y D9 |
| TR-mapa-010 | El agua asentada no entra en el hash del valle | D11 |
| TR-terra-009 (parte) | Referencia de F3 recalculada desde la semilla | D8 (R1 al cargar; R2 por trozo) |
| Especificación, Pendiente de arquitectura | Apertura del arco del meandro y trazado de la curva del inicio | D2 y D14 |
| Premisa §15a | `src/Simulation` en C# puro; valores en `data/` | Todo el generador en `Simulation`; parámetros en `data/mundo/` (D14) |

No cubre TR-mapa-005 (guardado, ADR-0012), TR-mapa-006 (mods de sustratos y rasgos, ADR-0007 y ADR-0021) ni TR-mapa-001 y 011 (ADR-0008).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica al generador (solo `src/Simulation`). La normalización de la semilla (D7) y la vista se hacen fuera |
| Ensamblado | Simulation (generador); Game o presentación (normalización de la semilla, tarea en segundo plano, importación en la vista) |
| Capa | Base |
| APIs de Godot usadas | Ninguna en el generador |
| Verificación | Sin verificar: importación de las alturas en Terrain3D y su coste (ADR-0017, SP-8). `string.Normalize` de .NET depende de la plataforma (ICU o NLS): por eso queda fuera de `Simulation` (D7) |
| Qué probar antes de dar por buena la decisión | Días de G que caben en el asentamiento; importación en Terrain3D; hashes dorados en una segunda máquina; captura del río (b-corto) y de las mesetas rellenas |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001 (D12, asentamiento), ADR-0002 (hilos y contrato del hash), ADR-0004 (`double` con `DetMath` sin FMA, enteros), ADR-0005 (azar por clave), ADR-0006 (las plantas entran como filas con identificador en orden canónico), ADR-0007 (datos), ADR-0008 (rejilla, base de la columna, referencia de F3), ADR-0010 (entrega inmutable a la vista). Todos aprobados |
| Permite | ADR-0012 (guardado: versión del generador y hash del valle), ADR-0017 (render del terreno: importa lo que entrega D11) |
| Bloquea | La épica de generación del mapa y toda historia que necesite un valle generado (terreno, agua, vegetación inicial, inicio de partida) |
| Nota de orden | Tras ADR-0008. No espera a ADR-0012 ni a ADR-0017: les deja contratos (D8, D11) |

## Contexto
### Problema
La especificación fija qué valle sale (reglas 1 a 10, F1 a F4, V1 a V24) y que el generador nunca falla, sin comprobación con reintento. No fija cómo se construye, en qué orden, cómo se reparte entre hilos sin cambiar el resultado, cómo se miden en una rejilla de 2 m las garantías escritas para un perfil continuo, ni qué datos entrega. Dos spikes midieron la técnica y encontraron choques entre criterios aprobados (rejilla, forma del río, nopalera) que el usuario ha resuelto el 2026-12-01.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **Especificación (aprobada):** «nunca falla» por construcción más un remate determinista y acotado; piezas intocables por el ruido y el remate; terrazas sin ruido en todo el valle (G5); remate en orden fijo con registro de correcciones; 60 s por fases.
- **ADR-0004:** `double` con funciones propias (`DetMath`) sin FMA; prohibidas `Math.Sin`, `Tan`, `Atan`…; cantidades en `long`; reducciones de `double` en orden fijo, sin acumuladores por hilo; comparaciones sin trascendentes.
- **ADR-0005:** azar sin estado, H = xxHash64 sobre (propósito, a, b, c) con la semilla de 64 bits; la semilla sale de los bytes UTF-8 del texto, **sin normalización Unicode dentro de `Simulation`**.
- **ADR-0008:** celda de 2 m; altura `int32` en 0,1 mm; trozos de 16 × 16; orden canónico por filas; base de la columna (dos sustratos y techo del fondo) inmutable y regenerable desde la semilla; referencia de F3 derivada (densa a 4 km; por trozo bajo demanda si 8 km no cabe); capas dispersas como tablas ordenadas; el guardado lleva semilla y versión del generador.
- **ADR-0001 D12:** asentamiento = método no explícito y después unos días de G, con su número en datos, si cabe en los 60 s.
- **ADR-0002:** las llamadas al solver de GPU son del hilo principal; lo derivable no entra en el hash del estado. **ADR-0006:** tablas propias con identificadores que no se reutilizan. **ADR-0007:** JSONC con esquema, IDs de texto. **ADR-0010:** la vista recibe datos inmutables.

### Spike
- **SP-1** (`spike-generacion.md`, PARCIAL): la técnica A da el valle en 1,21 s de CPU a 4 km (2,2 s la primera vez con JIT; 5,3 s a 8 km), con el remate en un hilo como 75 % del tiempo; mismo hash con 3 órdenes de trozos, 1, 8 y 24 hilos y sin intrínsecos; 67 de 67 trozos regenerados idénticos con el registro (0,33 ms por trozo); pico de memoria 378 MB (1254 MB a 8 km). Hallazgos: los criterios CA-05c, d, f y CA-09a chocan con la rejilla; los meandros marcados con la referencia «cauce más cercano» rompen las terrazas; el relleno toca un tercio del mapa; la nopalera tapa el rellano; el caudal de primavera desborda el cauce.
- **SP-1b** (`spike-generacion-b.md`, concluyente en lo medido): el eje del valle separado del cauce da sinuosidad 1,19–1,28 con todas las garantías, el mismo tiempo (1,25 s) y determinismo; T4 + F-c + C-c pasan a la vez en 100 de 100 semillas; la nopalera N0 de la regla 8 incumple V24 (615 plantas/ha) y N1 a N5 la cumplen; el drenaje por rotura sin protecciones (D1, D2) rompe terrazas, escarpes y meandros.
- **Sin medir en ninguno:** días de G, importación en Terrain3D, igualdad entre equipos, otra CPU, lectura visual (sin ventana), 8 km con todas las garantías.

## Decisión
D1 a D5, D7 a D10 y D13 recogen decisiones del usuario del 2026-12-01; el resto es consecuencia de los ADR aprobados o detalle técnico medido en los spikes. Lo no decidido lleva la recomendada aplicada y `[PREGUNTA]`.

### D1. Técnica: esqueleto analítico (A), en fases
El generador es una función pura de (semilla de 64 bits, tamaño, datos), en C# puro. Fases, en este orden:

1. **Esqueleto** (global, barato): eje del valle, cauce, curva del inicio, punto de inicio, rellano, charca y su conexión, afloramiento de inicio, ramblas, meandros abandonados, y la lista de segmentos candidatos de cada trozo.
2. **Relieve por trozo** (puro, paralelo): para cada celda, proyección exacta sobre la polilínea del eje del valle con los candidatos de su trozo (distancia con signo `d` y abscisa `t`), perfil por bandas de `d` sobre la cota del valle `z_v(t)`, tallado de las formas en orden fijo, ruido enmascarado y recorte a `altura_max_m`.
3. **Remate** (global, un hilo, en enteros): drenaje, afloramientos sobre el terreno drenado, segundo drenaje, registro de correcciones y marcado de roca por pendiente.
4. **Estratos y vegetación** (por trozo, más las selecciones globales por rango de clave).
5. **Entrega** inmutable (D11).

La proyección es exacta y local (no es una transformada de distancia global), así que no depende del orden y permite regenerar un trozo (D8).

### D2. Eje del valle y cauce (río b-corto)
- **Eje del valle:** polilínea suave (curva C²), con tramos rectos y perpendiculares al borde en la entrada y la salida, y radio de curvatura mínimo `tec_radio_curva_min_m` ≥ semiancho del valle (1200 m en los spikes; se valida al arrancar contra los anchos de los datos). Es la **referencia de todas las bandas** (lecho seco, llanura, escarpes, terrazas, laderas) y de la altura de las terrazas. Así la discontinuidad de `t` (el eje medial interior de cada curva) cae fuera de las terrazas y no hay escalones.
- **Cauce:** otra polilínea, una curva generada por seno (dirección θ(s) = ω · sen(2πs/M)) en el marco del eje del valle, con longitud de onda de `tec_cauce_lambda_min_m`–`max` (**40–80 m**) y ω de `tec_cauce_omega_min`–`max` (0,85–1,10 rad) tirados con H por onda; amplitud acotada para quedar dentro del lecho seco a `separacion_nodos_min_m` + `tec_cauce_margen_m` (2 m) o más de su borde; tramos rectos en los bordes del mapa y `tec_cauce_recto_apice_m` (200 m) alrededor del vértice de la curva del inicio, donde el cauce coincide con el eje del valle. Sinuosidad medida: 1,238 / 1,256 / 1,280 (mín., mediana, máx.), dentro de `sinuosidad_max` (1,5).
- **Cota del cauce:** la del valle en su abscisa, `z_c = z_v(t_v)`.
- **Curva del inicio:** es el vértice de una oscilación del eje del valle en su punto más cercano al centro del mapa. «En una curva» (CA-05e) significa radio ≤ `tec_radio_curva_inicio_max_m` en ese punto `[decisión del usuario, 2026-12-01 — 3000 m, la definición de SP-1]`. La transición de la llanura hasta ancho 0 en la orilla exterior mide `tec_transicion_llanura_m` (900 m; con 300 m el escarpe superaba 20°).
- **Meandros abandonados y charca:** arcos con apertura `tec_meandro_apertura_grados` (200°) y `tec_charca_apertura_grados` (150°); la charca, a `tec_charca_distancia_vertice_m` (100 m) del vértice, con su centro a `tec_charca_centro_eje_m` (6 m) del eje. Cierran lo que la especificación dejaba al ADR.
- **Consecuencia para la especificación:** «el cauce más cercano» de la regla 3 y de CA-05c pasa a ser «el eje del valle» (medido sobre el cauce, el borde del escarpe se desvía 156–392 mm). El lecho seco expone como eje el eje del valle; el cauce expone el suyo (regla 2).

### D3. Pendiente del valle por el paso más oblicuo del cauce
La cota del valle baja desde la salida con una pendiente igual a `pendiente_cauce_min` dividida por el coseno del mayor ángulo entre el cauce y el eje del valle (cos ω ≈ 0,45 con ω = 1,10 rad). Así **cada paso** de la polilínea del cauce cumple F2, no solo la media. La caída total del valle pasa de ~2,2 m a 4,6–4,9 m en 4 km. El coseno se calcula una vez con `DetMath`; no interviene en ninguna comparación.

### D4. Perfil, piezas, ruido y fundido
- Cada forma es una banda de `d` con su perfil sobre `z_v(t)`. Los escarpes se construyen con el objetivo `tec_escarpe_objetivo_grados` (14°), entre `pendiente_escarpe_min_grados` y `pendiente_natural_max_grados`.
- Tallado en orden fijo: cauce, conexión de la charca, charca, meandros, ramblas (con su lecho), afloramiento de inicio. La forma del valle de una celda sigue la prioridad de la regla 6.
- **Ruido:** fBm de gradiente con H por nodo de retícula (clave: octava y coordenadas del nodo), multiplicado por una máscara que vale 0 en piezas, terrazas y escarpes y entra con una rampa de `tec_rampa_mascara_m` (15 m).
- **Fundido (regla 5.1):** lo hace la rampa de la máscara; no hay una pasada aparte (hallazgo 9 de SP-1: una pasada explícita no corregía ninguna celda). La rampa debe caber en `ancho_fundido_remate_m` (validación). CA-26 sigue pidiendo captura.
- El punto de inicio se elige a una celda o más de los límites del intervalo válido, para que el disco del rellano con su fundido no salga de la terraza 1 por el ajuste al centro de la celda (corrección de SP-1b).

### D5. Remate: relleno por cota final (D0)
- **Drenaje:** relleno de depresiones con todas las celdas en una cola de prioridad por su **cota final** (no la variante de Barnes con cola FIFO, que con ε finito sube en cascada el lecho y las terrazas). Semillas: cauce, charca y meandros. Cada celda rellenada queda por encima de la celda de la que desagua en ε = ⌈distancia × tan(`pendiente_drenaje_min_grados`)⌉ en unidades de altura (105 en 2 m y 149 en diagonal con 0,3°), precalculado. **Empates de cota: por índice de celda.** Todo en enteros. Solo sube el terreno; nunca toca una celda de pieza.
- Orden: drenaje, afloramientos sobre el terreno drenado, drenaje otra vez, registro, marcado de roca por pendiente (comparando con la tangente precalculada, sin cambiar alturas).
- **Alcance aceptado en el MVP:** el relleno toca ~25 % del mapa (56 % de las mesetas, subida media 3,2 m, máx. 15–19 m). La **rotura limitada a mesetas y laderas** queda como trabajo futuro, medido con ventana; D1 y D2 de SP-1b sin protección quedan descartadas.

### D6. Orden, hilos y números
- Las fases por trozo son puras: cada trozo escribe solo sus celdas y lee solo el esqueleto y los datos. Se ejecutan en cualquier orden y con cualquier número de hilos.
- Las fases globales tienen un orden definido por los datos: el drenaje por (cota final, índice de celda); los afloramientos y las plantas que se eligen entre candidatas, por (H de la clave de la celda, índice de celda); las xerófilas dispersas con `Chance` por celda.
- **Azar (ADR-0005):** un propósito por fase y uso (`mapgen.<fase>`: eje, cauce, ruido, ramblas, meandros, afloramientos, vegetación de arranque, ribera, dispersas…); la clave lleva la celda, el nodo o la pieza. Son las «subsemillas por fase» de TR-mapa-003. Ningún generador con estado.
- **Números (ADR-0004):** geometría en `double` con `DetMath`; ninguna trascendente en una comparación; las pendientes se comparan con tangentes precalculadas al cargar los datos; la altura se cuantiza a `int32` (0,1 mm) al final del relieve de cada trozo con un redondeo único; el remate y las garantías trabajan en enteros. Sin sumas de `double` repartidas entre hilos: los agregados globales son enteros o se suman en orden canónico.

### D7. Semilla
- La capa de entrada (`Game`; SimCli hace lo mismo) recorta los espacios del principio y del final y normaliza a **NFC**; `Simulation` recibe el texto ya normalizado y calcula la semilla de 64 bits con el hash estable sobre sus bytes UTF-8, sin tocarlo (ADR-0005).
- El guardado lleva el **texto normalizado**, y la reproducibilidad entre equipos se define sobre ese texto, no sobre lo tecleado.
- CA-15a (recorte y NFC) se prueba en la capa de entrada, con vectores de prueba de NFC; CA-15b, en `Simulation`.
- Dónde vive la función de normalización para que la compartan `Game` y SimCli: `[decisión del usuario, 2026-12-01 — en el ensamblado de presentación sin Godot (ADR-0011), referenciado por SimCli]`.

### D8. Regeneración, registro y versión
- **Registro de correcciones:** tabla ordenada por índice de celda con (celda, delta de altura, tipo); la escribe el remate (drenaje, recorte, marcado de roca). 9 B por celda: ~9–11 MB a 4 km, 82–90 MB a 8 km. Es salida del generador y entra en el hash del valle.
- **R1, al cargar:** se regenera el mapa entero desde la semilla (1,2–2,3 s a 4 km) y se sobrescriben los trozos editados (ADR-0008 D10).
- **R2, trozo suelto:** un trozo se regenera con el esqueleto, sus fases locales y sus filas del registro, y da exactamente lo mismo que la generación completa. Es la vía de ADR-0008 D9 para la referencia de F3 por trozo si 8 km no cabe en memoria.
- **Retención del registro en partida:** `[decisión del usuario, 2026-12-01 — a 4 km no se retiene tras la entrega (la referencia de F3 es densa); se retiene solo donde ADR-0008 D9 pase a referencia por trozo, y siempre en tests y herramientas]`.
- **Versión del generador:** una constante entera que sube con cualquier cambio que altere la salida con los mismos datos (ADR-0008 D10). Un test de hashes dorados sobre semillas fijas detecta el cambio no declarado.
- El generador reserva sitio a fases futuras (ruinas, yacimientos; regla 10): cada fase nueva usa propósitos nuevos y no cambia el resultado de las anteriores.

### D9. Tolerancias de rejilla y vecindad
- **F1:** vecindad de 8 (2 m y 2√2 m) `[decisión del usuario, 2026-12-01 — 8 vecinos, la medida en los spikes]`.
- **T4 (CA-05d superficie y CA-09a):** «hay un vecino más bajo con F1 ≥ `pendiente_drenaje_min_grados`» se mide como: existe una celda a 3 celdas o menos (6 m) más baja, con caída ≥ distancia × tan(`pendiente_drenaje_min_grados`) × cos 22,5°. cos 22,5° es el peor desvío de dirección de una rejilla de 8 vecinos (constante geométrica, en el código con comentario).
- **F-c (CA-05f):** el desnivel entre los dos extremos se compara con el perfil especificado evaluado en el centro de esas dos celdas, ± 1 unidad de altura (0,1 mm).
- **C-c (CA-05c):** la altura del borde del escarpe se compara con el perfil evaluado en el centro de la celda, ± 1 unidad, sobre el eje del valle (D2).
- No cambia ningún valor de diseño ni V20: cambia dónde y cómo se mide en la rejilla. Las comparaciones se hacen sin raíces ni trascendentes (cuadrados de enteros y constantes precalculadas).
- Las demás «tolerancias de la rejilla del ADR» de pruebas.md (CA-05e, CA-07d, regla 2): media diagonal de celda (√2 m) en posiciones y una celda en anchos `[decisión del usuario, 2026-12-01 — no medidas aparte en los spikes; se confirman al escribir sus tests]`.

### D10. Vegetación inicial
- **Nopalera N5:** celdas candidatas = viables para el nopal, dentro de `nopalera_radio_m` del punto de inicio y **fuera del rellano y de su franja de fundido** (distancia > `radio_inicio_llano_m` + `ancho_fundido_remate_m`), ordenadas por distancia al punto de inicio (distancia al cuadrado, en enteros) y luego por fila y columna. Se coloca una candidata si respeta `distancia_min_m` de la especie y no hace que ningún disco de 1 ha supere `densidad_nopalera_max_por_ha` (60). Medido: 974 colocados en 100 de 100 semillas, 0 % en el rellano, distancia mediana 155 m, radio del 90 % 209 m. Cumple V23 y V24.
- Arranque, ribera y dispersas, como en la regla 8, con el orden de D6. Las plantas se entregan en orden canónico (conjunto y, dentro, orden de colocación) para que vegetación les dé identificadores en ese orden (ADR-0006).

### D11. Datos expuestos, hash del valle y ganchos de prueba
- **Entrega (`GeneratedMap`, inmutable):** altura por celda; base de la columna (tres arreglos de ADR-0008 D3); referencia de F3; forma del valle por celda (`byte`); mapa estático del agua (derivado de la forma, más las celdas de entrada y de salida); polilíneas ordenadas de aguas arriba abajo: eje del valle (eje del lecho), cauce y ramblas; afloramientos (celdas y cota de la base); plantas (especie por ID de texto, posición, edad); punto de inicio; registro de correcciones; versión del generador.
- **Hash del valle** (CA-01): xxHash64 de todo lo anterior en orden fijo, con los IDs de contenido por ordinal de su texto (como ADR-0008 D3). **El agua asentada no entra** (TR-mapa-010). Es distinto del hash del estado de ADR-0002: la base y la referencia de F3 no entran en aquel por ser derivables.
- **Ganchos de prueba** (internos, solo para tests): sustituir el ruido del relieve por otro campo (CA-05g) y forzar correcciones del remate. Se inyectan por el constructor; no hay interruptores globales.
- **Mods:** nada de esto es ModApi en el MVP.

### D12. Segundo plano, progreso y cancelación
- El generador es una llamada síncrona y sin estado compartido. Quien lo aloja (el flujo de partida nueva en `Game`, o SimCli en línea) lo ejecuta en una tarea de fondo y recibe el resultado inmutable.
- **Progreso:** fase actual y fracción de la fase, con pesos fijos por fase; no influye en el resultado.
- **Cancelación:** se comprueba al acabar cada trozo y cada 65 536 celdas del drenaje (71–76 ms de hueco máximo a 4 km, 246–260 ms a 8 km). Al cancelar no queda estado parcial. Criterio: `[decisión del usuario, 2026-12-01 — hueco ≤ 500 ms]`.

### D13. Presupuesto de 60 s y asentamiento
| Fase (CA-24) | Presupuesto a 4 km | Dato |
|---|---|---|
| Generación y remate (CPU) | ≤ 5 s | 1,2 s medidos; 2,3 s la primera vez |
| Construcción de la vista | ≤ 5 s | 0,003 s de CPU medidos; Terrain3D 1,0–1,5 s **estimado** |
| Asentamiento del agua | el resto (≥ 50 s) | No explícito 0,03 s medido; G ~1,4 s por día **estimado** (~40 días) |

- El reparto es `[decisión del usuario, 2026-12-01 — 5 + 5 + 50 s]`. El número de días de G va en datos (ADR-0001 D12) y **se fija midiendo con ventana**; si no caben, solo el no explícito.
- El asentamiento es de hidrología: este ADR entrega lo que necesita (polilínea del cauce con su cota, sección, mapa estático). El coeficiente de Manning del no explícito (0,035 en el spike) es un dato de hidrología.
- Equipo de referencia: `[decisión del usuario, 2026-12-01 — el portátil de ADR-0001 (i7-13700HX), con la medida repetida a 8 hilos como sustituto de gama media]`.
- 8 km: sin requisito. Dato: 4,9–5,4 s de CPU, pico de 1,25–1,37 GB.

### D14. Parámetros
- Los parámetros de diseño siguen en `data/mundo/` con los nombres de la especificación.
- Los **parámetros técnicos de forma** de este ADR (`tec_*`: D2, D4) cambian el valle, así que van también en datos, en un bloque aparte del archivo de generación, con esquema y validación `[decisión del usuario, 2026-12-01 — en datos, no en el código; cambiarlos sube la versión del generador]`.
- Constantes en el código, con comentario: cos 22,5° y la ventana de 3 celdas de T4 (geometría de la medida), el intervalo de cancelación.
- Validaciones nuevas al arrancar (se proponen para F4): `tec_radio_curva_min_m` ≥ semiancho del valle; amplitud del cauce > 0 con el margen dentro del lecho seco; `tec_rampa_mascara_m` ≤ `ancho_fundido_remate_m`; la nopalera cabe fuera del rellano y su fundido con el tope de densidad.

### Diagrama
```
texto ─(Game: recorte + NFC)─▶ texto normalizado ─▶ semilla 64 bits (ADR-0005)
                                                        │
datos (data/mundo) ─────────────────────────────────────┤
                                                        ▼
 1 Esqueleto (global) ─▶ 2 Relieve por trozo (puro, N hilos) ─▶ 3 Remate (global, 1 hilo, enteros)
                                                                   │  registro de correcciones
                                                                   ▼
                         4 Estratos y vegetación ─▶ 5 GeneratedMap inmutable + hash del valle
                                                        │
              TerrainGrid (ADR-0008) ◀──────────────────┼──▶ hidrología: asentamiento (ADR-0001 D12)
              vegetación (ADR-0006) ◀───────────────────┴──▶ vista (ADR-0010, ADR-0017)

 Trozo suelto (R2): esqueleto + fases locales del trozo + sus filas del registro = generación completa
```

### Interfaces
Borrador; los nombres definitivos se fijan en la historia. Todo es interno de `Simulation`; nada es ModApi.

```csharp
namespace TheGrass.Simulation.MapGeneration;

// Seed text arrives already trimmed and NFC-normalized by the entry layer (D7).
public sealed record MapGenerationRequest(string NormalizedSeedText, int MapSizeCells, MapGenerationData Data);

public readonly record struct MapGenerationProgress(MapGenerationPhase Phase, int Done, int Total);

public interface IMapGenerator
{
    // Pure: same request, same result, for any thread count and chunk order.
    GeneratedMap Generate(MapGenerationRequest request,
                          IProgress<MapGenerationProgress>? progress,
                          CancellationToken cancellation);

    // Rebuilds one chunk from the skeleton and its correction rows; equals the full generation.
    void RegenerateChunk(MapSkeleton skeleton, CorrectionLog corrections, int chunkIndex, ChunkTarget target);
}

// Immutable result (D11). ValleyHash excludes settled water.
public sealed class GeneratedMap { /* heights, column base, F3 reference, valley form, polylines,
                                      outcrops, plants, start point, corrections, GeneratorVersion, ValleyHash */ }

// Test hook (CA-05g): relief noise is injected, never global.
internal interface IReliefNoise { double Sample(int cellX, int cellY); }
```

### Pautas de implementación
- El generador debe vivir en `src/Simulation`, sin Godot, sin `Random`, sin `DateTime` y sin estado estático.
- El resultado debe ser idéntico con cualquier orden de trozos y cualquier número de hilos; un test lo comprueba con orden por filas, inverso y barajado, y con 1, 8 y N hilos.
- Una fase por trozo no debe leer celdas de otro trozo ni resultados de otra fase por trozo en curso.
- No debe usarse ninguna función trascendente de `System.Math`; las de `DetMath` no deben aparecer en una comparación. Las pendientes se comparan con tangentes precalculadas.
- El remate debe trabajar en enteros, con empates por índice de celda, y no debe tocar nunca una celda de pieza.
- Toda celda cuya altura o sustrato cambie el remate debe quedar en el registro de correcciones.
- No debe haber comprobación con reintento ni error al generar: lo que los datos no permiten lo rechaza la validación al arrancar.
- `Simulation` no debe normalizar ni recortar el texto de la semilla.
- Las bandas y las terrazas deben medirse sobre el eje del valle; F2 debe cumplirse en cada paso de la polilínea del cauce.
- Cualquier cambio que altere la salida con los mismos datos debe subir la versión del generador y actualizar los hashes dorados en el mismo cambio.
- Las tiradas deben usar `KeyedRandom` con un propósito `mapgen.*` por uso; un propósito publicado no cambia de significado.
- El agua asentada no debe entrar en el hash del valle.

## Alternativas consideradas
### Técnica
- **B. Red de drenaje sobre malla irregular con erosión (mapgen4).** No fija piezas antes del relieve ni da terrazas con altura exacta: las garantías pedirían comprobación con reintento. Descartada por la regla «nunca falla», no por medida.
- **C. Erosión hidráulica o «Procedural Riverscapes».** Coste alto y sin garantía de forma. Descartada por lo mismo.
- **Generador secuencial con estado (O2).** Descartado por ADR-0005.
- **Transformada de distancia global (EDT con rasgo).** Sustituida antes de medir por la proyección exacta por trozo: es local, no depende del orden y permite regenerar un trozo.

### Forma del río
- **(a) Cauce = eje, radio ≥ 1200 m.** Cumple todo, pero el río sale casi recto (sinuosidad 1,005–1,020). Descartada por el usuario.
- **(c) Meandros marcados con la referencia «cauce más cercano» (radio 400 m).** Descartada por medida: 1237 celdas de escalón de mediana en las terrazas, CA-05f desviado ~1 m, CA-05d en 0 de 100; ninguna tolerancia lo arregla.
- **b-largo (200–400 m) y b-medio (80–160 m).** b-largo da sinuosidad 1,05 (no sirve); b-medio 1,22. Se elige b-corto (1,26), la escala de un arroyo de 3 m.
- **Pendiente del valle por la sinuosidad media (× 1,22).** Dejaría tramos del cauce por debajo de F2. Descartada.

### Tolerancias
- **Literales (T0, F-ε, C-ε):** 0 de 100 (el 40 % de las celdas de terraza no tiene vecino con ≥ 0,3°). **T1, T2, T3:** 0–11 de 100. **Milímetros fijos (F-g, C-g, 14,8 mm):** 6–95 de 100; el desvío llega a 21 mm.
- **Caída × 1,09 en el generador:** CA-05d pasa, pero CA-05f se desvía 118 mm; exigiría convertir CA-05f en un mínimo. Descartada por el usuario.

### Drenaje
- **Priority-flood+ε de Barnes con cola FIFO:** con ε finito sube el lecho y las terrazas (11 m de media en la primera prueba). Descartado por medida.
- **D1 rotura y D2 híbrido, sin protección:** tocan 1,3 % y 17 % del mapa, pero abren zanjas de 21–33 m a través de terrazas y escarpes (CA-05d en 33 y 11 de 100) y rebajan meandros (CA-07c en 89). Descartados por medida.
- **Rotura limitada a mesetas y laderas; ruido de mesetas que drene solo:** no medidos. Trabajo futuro.

### Nopalera
- **N0 (regla 8 actual):** 71 % en el rellano y 615 plantas/ha: incumple V24. **N1, N2, N3:** dejan 4–7 % en el rellano. **N4 (manchas):** deja el rellano libre con lectura más natural, un 40 % más lejos. Se elige N5.

### Regeneración
- **R3, guardar la referencia de F3:** no medida; coste de guardado (SP-9, ADR-0012).

## Consecuencias
### Positivas
- Garantías por construcción, sin reintentos; generación de 4 km en 1–2 s de CPU, con ~56 s libres para el asentamiento.
- Río con meandros sin escalones en las terrazas.
- Resultado independiente de hilos y orden; un trozo se regenera en 0,33 ms con el registro.
- Cargar una partida regenera el valle en 1–2 s y no guarda la base ni la referencia de F3.

### Negativas (costes aceptados)
- El relleno toca ~25 % del mapa; las mesetas pueden leerse como planos inclinados (sin captura).
- El remate va en un hilo y crece con el área (4,3 s a 8 km).
- El valle baja 4,6–4,9 m en 4 km en lugar de ~2,2 m; la pendiente del cauce varía a lo largo de cada meandro entre la mínima y algo más del doble.
- Cambian textos de documentos aprobados (ver Propagaciones).
- El registro de correcciones pesa ~10 MB a 4 km y ~90 MB a 8 km.
- Un cambio del generador o de sus datos técnicos invalida los guardados de semilla más ediciones (ADR-0008 D10; el respaldo es de ADR-0012).

## Riesgos
- **Caudal de primavera que desborda el cauce (hallazgo 7; dependencia con hidrología).** Con 1,83 m³/s el calado normal medido en SP-1 fue 0,58 m en un cauce de 0,5 m: una lámina de 8 cm sobre todo el lecho seco. No se volvió a medir con la pendiente de D3; con la pendiente media del cauce cerca del doble, el calado debería bajar (cuenta propia, sin medir: ~0,48 m, en el límite). → Lo decide hidrología (caudal, k, sección o coeficiente de Manning); este ADR no cambia la sección del cauce. Hay que volver a calcularlo con el valle de D2 y D3.
- **Defectos residuales del prototipo que «nunca falla» no admite:** una celda de pieza en depresión en 8 semillas de 100 (CA-12e, 92), tierra sobre 20° en 3–4 (CA-12f, 96–97). → Son de bordes, no de la técnica, pero no está demostrado: criterio de validación 2 exige 100 %; si no se alcanza por construcción, vuelve al usuario.
- **Días de G e importación en Terrain3D sin medir.** → Criterio de validación 5; si G no cabe, ADR-0001 D12 ya prevé solo el no explícito.
- **Igualdad entre equipos sin probar** (una máquina; sin intrínsecos como sustituto). → Hashes dorados en una segunda máquina y en CI (criterio 3).
- **Lectura visual sin ver:** meandros de b-corto y mesetas rellenas. → Captura con revisión del usuario al implementar (criterio 6); los parámetros `tec_cauce_*` están en datos.
- **La mayor caída del valle** puede afectar a las validaciones de F4 que usan cotas a lo largo del mapa (V4, V18) y a F3. → Revisarlas en la propagación.
- **NFC depende de la plataforma** (`string.Normalize`): dos sistemas podrían normalizar distinto un texto raro. → El guardado y el intercambio de semillas usan el texto ya normalizado; vectores de prueba en la capa de entrada.
- **Tope de densidad de la nopalera «en cualquier disco de 1 ha»:** la comprobación exacta es costosa. → La historia fija la comprobación práctica con el prototipo de SP-1b como referencia; V24 debe descontar el rellano y su fundido del área.
- **CPU más lenta por núcleo:** el remate en un hilo lo nota más que el límite de 8 hilos. → Presupuesto de 5 s con margen ×2–4; versión paralela por bloques solo si se pide 8 km.
- **Memoria de pico** (378–404 MB a 4 km; 1,25–1,37 GB a 8 km) durante la generación. → Criterio 7; a 8 km hay que reducirla antes de ofrecer ese tamaño.

## Rendimiento
- CPU (coste por tick): ninguno; la generación ocurre fuera del bucle.
- Generación a 4 km: 1,21–1,25 s de mediana (1,50 máx.), 2,2–2,3 s la primera vez; remate 0,92 s. A 8 km: 4,9–5,4 s.
- Trozo suelto: 0,33 ms de mediana (3,3 máx.).
- Memoria: pico de 378–404 MB a 4 km al generar; el registro, ~10 MB.
- Carga: regenerar cuesta lo mismo que generar sin asentamiento.
- Tamaño del guardado: el generador no añade nada más que la semilla normalizada y su versión.

## Determinismo y mods
- Mismo valle con la misma semilla normalizada, tamaño, datos y versión del generador, en cualquier equipo (objetivo de ADR-0004; probado solo en una máquina).
- Los mods de datos que cambian parámetros de generación cambian el valle: el guardado ya registra mods y versiones (CLAUDE.md). Los mods de sustratos o rasgos (TR-mapa-006) son de ADR-0007 y ADR-0021; las fases nuevas deben usar propósitos nuevos (D8).

## Migración
No hay código previo en `src/`. Los prototipos `prototypes/spike-generacion/` y `spike-generacion-b/` son referencia y no pasan a `src/`.

## Criterios de validación
1. **Determinismo:** hash del valle idéntico con 2 ejecuciones, 3 órdenes de trozos, 1, 8 y N hilos y sin intrínsecos (CA-01); 100 semillas, 100 hashes distintos (CA-02).
2. **Garantías:** sobre al menos 100 semillas (recomendado 1000 en el soak), 100 % en todos los criterios de la lista de M5 con T4 + F-c + C-c, **incluidos CA-12e, CA-12f y «ninguna pieza en depresión»**, que el prototipo dejó en 92–97.
3. **Entre equipos:** los hashes dorados coinciden en una segunda máquina x64 y en CI.
4. **Trozo suelto:** todos los trozos de una semilla, regenerados con R2, iguales a la generación completa.
5. **Tiempo (CA-24), con ventana (SP-8 o al implementar):** mediana de 5 en el equipo de referencia ≤ 60 s en total, con las fases de D13; se miden los días de G y la importación en Terrain3D, y con eso se fija el número de días en datos.
6. **Captura con revisión del usuario:** río b-corto, terrazas, mesetas rellenas, fundido (CA-26), nopalera.
7. **Memoria:** pico ≤ 512 MB a 4 km al generar `[decisión del usuario, 2026-12-01 — 512 MB]`.
8. **Cancelación:** hueco máximo ≤ 500 ms; sin estado parcial.
9. **Trascendentes:** un test de arquitectura sin llamadas a `System.Math` trascendentes en el generador.
10. **Sinuosidad:** mediana ≥ 1,2 y máximo ≤ `sinuosidad_max`; F2 en cada paso del cauce.

## Propagaciones
Documentos aprobados: los aplica la principal con `/propagate-design-change`. Este ADR no los toca.

| Documento | Cambio |
|---|---|
| Especificación, regla 1 | La semilla la recorta y normaliza a NFC la interfaz antes de pasarla a la simulación |
| Especificación, regla 2 | Precisar qué se mide sobre el eje del valle (distancia al centro, curva del inicio, eje del lecho) y qué sobre el cauce (sinuosidad, F2, orillas); el cauce coincide con el eje en la curva del inicio |
| Especificación, regla 3 | Referencia de las terrazas: «eje del valle» en lugar de «cauce más cercano»; se cierra la `[PREGUNTA]` del escalón entre meandros y la de la curva del inicio |
| Especificación, regla 8 | Nopalera: fuera del rellano y de su franja de fundido, por distancia, con el tope de `densidad_nopalera_max_por_ha`; V24 con el área sin el rellano |
| Especificación, regla 5.1 | El fundido lo hace la rampa de la máscara del ruido (sin cambio de resultado) |
| Especificación, F2 y F4 | F2 sobre cada paso del cauce con la pendiente del valle de D3; revisar V4 y V18 con la caída de 4,6–4,9 m; validaciones nuevas de D14 |
| Especificación, Pendiente de arquitectura y Preguntas abiertas | Cerrar técnica del esqueleto, datos expuestos, determinismo, segundo plano, apertura del meandro y curva del inicio con este ADR |
| pruebas.md, CA-05c | Sobre el eje del valle, con C-c |
| pruebas.md, CA-05d y CA-09a | Vecino más bajo con T4 |
| pruebas.md, CA-05f | Con F-c |
| pruebas.md, CA-15a | Se prueba en la capa de entrada |
| `requisitos-tecnicos.md`, TR-mapa-003 | «hash de la semilla sobre el texto ya normalizado por la interfaz» en lugar de «con normalización Unicode» |
| `rejilla-del-terreno.md`, sección Generación | Quitar el riesgo «sin verificar» de `string.Normalize` (resuelto por D7) y actualizar con SP-1 y SP-1b |
| `agua/hidrologia` | Hallazgo 7 (caudal de primavera, k o sección del cauce) y coeficiente de Manning del no explícito, con la pendiente de D3 |
| ADR-0012 (por escribir) | Guardar el texto normalizado de la semilla, la versión del generador y, recomendado, el hash del valle para comprobarlo al regenerar |

## Revisión previa a la escritura
Sin agentes (sesión sin subagentes por regla de ahorro); las dos revisiones de la skill se hicieron en esta misma sesión, así que **no son independientes**: la cobertura debe validarla `/architecture-review` en otra sesión.
- **Lente C# y separación Simulation/Game:** el generador no toca Godot; la normalización y la tarea de fondo quedan fuera de `Simulation`; `IProgress` y `CancellationToken` son de la BCL. Riesgo anotado: dónde vive la función de normalización (D7).
- **Lente de arquitectura:** no contradice ningún ADR aprobado. Encaja con ADR-0005 (sin normalización en `Simulation`), ADR-0008 D3, D9 y D10 (base inmutable, referencia de F3, versión del generador) y ADR-0001 D12. Cubre los siete TR de la fila de `vision-general.md`. Veredicto propio: CONCERNS menores (residuales del prototipo y lo no medido con ventana), recogidos como criterios de validación.
- **Sincronía con las especificaciones:** término nuevo «eje del valle» y parámetros `tec_*`, que la especificación no tiene (propagación). Los demás nombres son los de la especificación.

## Decisión del usuario
Decidido el 2026-12-01, tras SP-1 y SP-1b (el usuario confirmó también los diez detalles con la recomendada; aprobado el 2026-12-01; quedan abiertas, sin bloquear, las marcadas [PREGUNTA]: días de G y Terrain3D medidos con ventana, y el caudal de primavera para hidrología):
1. Técnica A, en C# puro, determinista con cualquier orden y número de hilos; regeneración de un trozo suelto con el registro de correcciones (D1, D6, D8).
2. Río (b): eje del valle suave como referencia de las terrazas, separado del cauce, con meandros dentro del lecho seco; b-corto, ondas de 40–80 m, sinuosidad ≈ 1,26. Cambia la regla 3 (D2).
3. Tolerancias de rejilla T4 + F-c + C-c (D9).
4. Nopalera N5 (D10).
5. Drenaje D0 en el MVP; rotura limitada a mesetas y laderas como trabajo futuro medido con ventana (D5).
6. Pendiente del valle por el paso más oblicuo del cauce (D3).
7. Semilla normalizada a NFC en `Game` antes de pasarla a `Simulation` (D7).
8. El caudal de primavera que desborda el cauce lo decide hidrología (Riesgos).

Aprobación del ADR: pendiente (`/architecture-decision aprobar ADR-0009`).

## Preguntas abiertas
Todas llevan la recomendada aplicada; ninguna cambia la técnica.
- [decisión del usuario, 2026-12-01 — «en una curva» = radio ≤ 3000 m en el vértice del eje (D2)]
- [decisión del usuario, 2026-12-01 — la función de recorte y NFC vive en el ensamblado de presentación sin Godot y la usa también SimCli (D7)]
- [decisión del usuario, 2026-12-01 — el registro de correcciones no se retiene en partida a 4 km (D8)]
- [decisión del usuario, 2026-12-01 — F1 con 8 vecinos (D9)]
- [decisión del usuario, 2026-12-01 — demás tolerancias de rejilla: media diagonal en posiciones y una celda en anchos, a confirmar con sus tests (D9)]
- [decisión del usuario, 2026-12-01 — cancelación con hueco ≤ 500 ms (D12)]
- [decisión del usuario, 2026-12-01 — reparto de los 60 s: 5 s generación, 5 s vista, 50 s asentamiento (D13)]
- [decisión del usuario, 2026-12-01 — equipo de referencia: el portátil de ADR-0001, con 8 hilos como sustituto de gama media (D13)]
- [decisión del usuario, 2026-12-01 — parámetros técnicos `tec_*` en datos, no en el código (D14)]
- [decisión del usuario, 2026-12-01 — pico de memoria al generar ≤ 512 MB a 4 km (criterio 7)]
- [PREGUNTA] Días de G del asentamiento y coste de importar en Terrain3D: sin medir; se fijan con ventana (SP-8 o al implementar).
- [PREGUNTA] Para hidrología: caudal de primavera, k, sección del cauce y coeficiente de Manning (hallazgo 7), recalculado con la pendiente de D3.

## Notas posteriores
- **2026-12-02 (revisión de arquitectura, texto residual; admin; sin cambiar ninguna decisión ni texto anterior).** Estado real: este ADR está **aprobado desde el 2026-12-01**, con las ocho decisiones y los diez detalles de «Decisión del usuario». «Fecha de la decisión» («Pendiente de aprobación (borrador…)») y la línea «Aprobación del ADR: pendiente» son anteriores a la aprobación.
- **2026-12-02 (revisión de arquitectura; admin).** El **caudal de primavera quedó cerrado en `agua/hidrologia`** el 2026-12-01: la crecida anual que desborda el cauce se acepta (pregunta 17 de hidrología: 1,83 m³/s, calado ~0,48 m) y `n_manning_asentamiento` = 0,035 (pregunta 18). Las menciones de este ADR que lo dan por abierto (Riesgos, Propagaciones, el encabezado y el punto 8 de «Decisión del usuario», y la última `[PREGUNTA]` de «Preguntas abiertas») están **resueltas** y quedan como registro. De las `[PREGUNTA]` de este ADR solo sigue abierta, sin bloquear, la de los días de G del asentamiento y el coste de importar en Terrain3D.
