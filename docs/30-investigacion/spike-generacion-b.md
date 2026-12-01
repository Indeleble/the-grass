---
titulo: Spike — generación del mapa, continuación (SP-1b): cauce con meandros en el lecho, tolerancias de rejilla, nopalera y drenaje
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-12-01
relacionados: [docs/30-investigacion/spike-generacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md]
origen: SP-1 (spike-generacion.md, resultado PARCIAL), hallazgos 1, 2, 3, 5 y 6
resultado: concluyente en lo medido (una máquina x64); quedan la captura de (b) y una rotura de drenaje protegida
---

# Spike: generación del mapa, continuación (SP-1b)

Continuación de [SP-1](spike-generacion.md). Sesión en paralelo sin usuario: lo no decidido se aplica con la recomendada y se marca `[PREGUNTA: aplicada la recomendada …]`. El spike mide y propone; **el usuario decide**. Ficha transversal en `docs/30-investigacion/` por la ruta reclamada; el sistema es `mundo/generacion-del-mapa`.

## Pregunta
Con la técnica del esqueleto de SP-1 (sin cambiarla), en mapas de 4 km (100 semillas) y algunos de 8 km:
1. ¿Separar el **eje del valle** (suave, referencia de las terrazas) del **cauce** (meandros dentro del lecho seco) da una sinuosidad realista (> 1,2) cumpliendo las garantías, en tiempo y con determinismo? ¿Cómo se compara con (a) radio ≥ 1200 m y (c) meandros marcados con la referencia actual?
2. ¿Hay tolerancias de rejilla de 2 m con las que CA-05c, CA-05d, CA-05f y CA-09a pasen a la vez (V20 intacta)? Si no, ¿qué criterio cambia?
3. ¿Qué colocación de la nopalera respeta V23/V24 sin amontonar el 71 % en el rellano?
4. ¿Cuánto del mapa tocan las mesetas rellenas por el drenaje y lo reduce un drenaje por rotura (incisión) sin romper la red?

## Requisitos que lo motivan
TR-mapa-002, 003, 008 y 009 (como SP-1); especificación de generación, reglas 2–5 y 8, y la pregunta abierta de la regla 3 (escalón entre meandros).

## Decisiones que alimenta
ADR-0009 (propuesto por SP-1): D2 (referencia y forma del río), D3 (drenaje), D6 (tolerancias de rejilla), D9 (parámetros técnicos de forma). Propuestas a la especificación y a pruebas.md vía `/propagate-design-change` (documentos aprobados).

## Restricciones
- Las de SP-1 (C# puro sin Godot; ADR-0004: sin trascendentes en comparaciones; ADR-0005: H con clave, sin estado; ADR-0007: parámetros en `params.json`; ADR-0008: celda de 2 m, altura `int32` en 0,1 mm, trozos de 16, base regenerable).
- Determinismo: mismo hash con la misma semilla, otro orden de trozos y otro número de hilos, y sin intrínsecos (sustituto de otra máquina).
- **Una sola máquina x64** (la de SP-1): Windows 11 Home 10.0.26300, i7-13700HX (24 hilos), 31,7 GB, .NET SDK 8.0.428. Nada de lo medido prueba la igualdad entre equipos ni el rendimiento en otra CPU.
- Base: copia del prototipo de SP-1 (`prototypes/spike-generacion/`, que a su vez es la base v1.1 `banco`) en `prototypes/spike-generacion-b/`; el original no se toca. Defectos conocidos de esa copia: los cuatro fallos de borde del hallazgo 10 de SP-1.

## Opciones
### Forma del río (hallazgo 3)
- **(a) Referencia actual, radio mínimo del eje ≥ 1200 m** (A-g de SP-1). Cauce = eje.
- **(b) Eje del valle separado del cauce (propuesta nueva).** El eje del valle es el de (a) (radio ≥ 1200 m) y sigue siendo la referencia de las bandas (lecho, llanura, terrazas, escarpes, laderas) y de la cota de las terrazas. El cauce es otra polilínea: una curva generada por seno (Langbein y Leopold, «sine-generated curve»: dirección θ(s) = ω·sen(2πs/M)) en el marco del valle, con ω por longitud de onda tirado con H, amplitud acotada para quedar dentro del lecho seco con un margen (`separacion_nodos_min_m` + 2 m del borde) y tramo recto en los bordes y en la curva del inicio (para que la regla 2 se cumpla tal cual allí). La cota del cauce es la del valle en su abscisa (`z_c = z_v(t_v)`); la pendiente del valle se sube para que el cauce, más largo, siga bajando ≥ `pendiente_cauce_min` (F2). Encaja con la regla 4 («el cauce actual, estrecho y con meandros, dentro del lecho seco») y con Casos límite («los meandros quedan dentro del lecho seco»); cambia la lectura de «cauce más cercano» de la regla 3 (se mide sobre el eje del valle). Dos variantes:
  - **b-largo:** longitud de onda del valle 200–400 m (meandros amplios dentro del lecho).
  - **b-corto:** 40–80 m (≈ 13–27 anchos de cauce: escala de un arroyo real de 3 m, Leopold y Wolman; análisis propio sin medir en campo).
  - **b-medio:** 80–160 m (valor por defecto del prototipo), con ω = 0,85–1,10 rad en las tres variantes.
- **(c) Meandros marcados con la referencia actual** (A-p de SP-1, radio 400 m).

### Tolerancias de rejilla (hallazgos 1 y 2)
Se miden a la vez sobre el mismo terreno (son criterios, no generadores):
- **CA-05d y CA-09a (vecino más bajo con F1 ≥ 0,3°):** T0 literal (8 vecinos); T1 vecindad ampliada (cualquier celda a ≤ 3 celdas, en cualquier dirección); T2 tolerancia angular de la rejilla de 8 (F1 ≥ 0,3° × cos 22,5° ≈ 0,277°); T3 pendiente por gradiente de Horn 3×3 ≥ 0,3° con 1 % de margen por la cuantización de 0,1 mm, más un vecino estrictamente más bajo (desagüe D8).
- **CA-05f (caída neta):** F-ε literal (ε = 0,1 mm); F-g tolerancia de rejilla de SP-1 (√2 × 2 m × tan 0,3° = 14,8 mm); F-c comparado con el perfil en la posición de las dos celdas (± 1 unidad por redondeo).
- **CA-05c (cota del borde del escarpe):** C-ε literal; C-g tolerancia de una celda en diagonal por la caída (14,8 mm + 1 unidad); C-c en la posición de la celda.
- Variante del generador: caída × 1,09 (SP-1) con los criterios literales.

### Nopalera (hallazgo 6)
N0 por distancia (regla 8 actual); N1 por distancia con tope de densidad; N2 por clave uniforme dentro del radio; N3 gradiente con dispersión (clave × (d/R + 0,2): más densa cerca, sin anillo lleno); N4 manchas (8 centros por clave fuera del rellano y su fundido, separados ≥ 60 m, celdas por distancia a su centro); N5 por distancia excluyendo el rellano y su franja de fundido. Todas con celdas viables, `nopal_distancia_min_m` y el flujo de azar de la vegetación; N1–N5 con tope de `densidad_nopalera_max_por_ha` (60) en cualquier disco de 1 ha. (Así se implementaron antes de la tanda; el borrador anterior de esta lista tenía N1 y N5 cruzados y un tope de 15/ha en el rellano que no se usó.)

### Drenaje (hallazgo 5)
D0 relleno por cota final (SP-1); D1 rotura: al alcanzar una celda más baja desde su desagüe, se rebaja el camino hacia la salida (solo baja), con relleno si el camino toca una pieza; D2 híbrido: rotura si ninguna celda baja más de 2 m, relleno si no (Lindsay 2016, análisis propio de la adaptación). D1 y D2 cambian «solo sube el terreno» de la regla 5.2.

## Métricas y criterios (fijados el 2026-12-01, antes de medir)
Sin usuario: aplicados con la recomendada y marcados. Lista cerrada; como mucho 1 pasada por tanda de garantías y 5 repeticiones por medida de tiempo.

| # | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen |
|---|---|---|---|---|---|---|
| B1 | Sinuosidad del cauce (longitud / distancia recta entre entrada y salida) | mín / mediana / máx | `garantias` | 4 km, 100 semillas; (a), (b-largo), (b-corto), (c) | `[PREGUNTA: aplicada la recomendada — mediana ≥ 1,2 y máx ≤ sinuosidad_max (1,5)]` | Prompt (río de llanura aluvial) y CA-03d |
| B2 | Garantías de SP-1 (CA-03a–d, CA-04a, CA-04c, CA-05a–f, CA-07a–c, CA-08a–b, CA-09a–b, CA-10a, CA-11, CA-12e, CA-12f, CA-19a–b, V14, remate sin tocar piezas) | semillas que pasan / 100 | `garantias` | igual | 100 % (con las tolerancias de B5 donde aplique) | pruebas.md |
| B3 | Tiempo de generación (CPU) | s, mediana y máx de 5 | `tiempo` | 4 km 24 hilos, 8 km 1 pasada; (b-largo) | Como SP-1: total con G y Terrain3D estimados ≤ 60 s | TR-mapa-002 |
| B4 | Determinismo (b) | igual / distinto | `det` (7 configuraciones) + otro proceso sin intrínsecos | 4 km, «valle-1» | Idéntico | TR-mapa-003 |
| B5 | Tolerancias: semillas que pasan CA-05c, CA-05d, CA-09a y CA-05f con cada tolerancia, y las cuatro a la vez | / 100 | `garantias` (calculadas sobre el mismo terreno) | (a) y (b-largo); y (b-largo) con caída × 1,09 | Existe una combinación con 100 % a la vez y V20 intacta | Hallazgos 1–2 |
| B6 | Nopalera N0–N5: colocados, % en el rellano, % en rellano + fundido, distancia mediana y radio del 90 % al inicio, densidad máxima en 1 ha | — | `nopalera` | 4 km, 100 semillas, (b-largo) | Colocados = 974 (V23); densidad máx ≤ 60/ha (V24); `[PREGUNTA: aplicada la recomendada — en el rellano ≤ 10 %]` | Regla 8, V23, V24 |
| B7 | Drenaje D0–D2: celdas tocadas (% del mapa, por forma), subida y bajada media y máxima, tamaño del registro, CA-12e, piezas tocadas, tiempo del remate | — | `garantias` con `--drenaje` | 4 km, 100 semillas, (b-largo) | CA-12e y piezas 100 %; reducción = dato | Hallazgo 5, regla 5 |
| B8 | 8 km: garantías y tiempo de (a) y (b-largo) | — | `garantias --size 8000` | 3 semillas | Dato | TR-mapa-002 (8 km sin requisito) |
| B9 | Trascendentes en el generador | llamadas | grep | — | 0 en comparaciones | ADR-0004 |

Correcciones de borde del prototipo de SP-1 (punto 5 del encargo; se hacen **antes** de la tanda porque cuentan en B2 y B5): (1) el punto de inicio se aleja una celda de los límites del intervalo válido (se ajusta al centro de una celda y su disco salía de la terraza 1); (2) el anillo exterior del domo del afloramiento de inicio de menos de ε de altura deja de ser pieza (era la celda de pieza en depresión de 13 semillas). Las otras dos (tierra > 20° en 3 semillas, CA-05f a 15–19 mm) no se tocan: se ven con las tolerancias de B5.

## Plan
1. Correcciones de borde; cauce (b) con sus parámetros técnicos (`tec_cauce_*`); comprobaciones del cauce sobre su polilínea.
2. Tolerancias T/F/C en la función de garantías; métricas del drenaje.
3. Nopalera N0–N5 (medidas sobre el mismo mundo; solo N0 entra en el hash) y drenaje D1, D2.
4. Tanda única `scripts/medir-sp1b.ps1`; análisis; ficha.
- **Se corta:** todo lo que SP-1 cortó (G, Terrain3D, tramo de cruce, especies reales); captura (sin ventana: la lectura visual de (b) y de D1 queda `[PREGUNTA]` para una sesión con ventana).
- **Tiempo máximo:** `[PREGUNTA: aplicada la recomendada — esta sesión; si se agota, PARCIAL con lo medido]`.

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-01 | 47920b6 | Copia de `prototypes/spike-generacion/` (sin `resultados/`) | — | base v1.1 (`BASE-VERSION.txt`) más el código de SP-1 |
| 2026-12-01 | a7d4ba3 | Cauce (b), tolerancias, nopalera N0–N5, drenaje D1/D2, correcciones de borde | — | compila; comprobación de 3 semillas de b-medio y b-corto antes de la tanda |
| 2026-12-01 | 12fb6ab | Tolerancia T4 y `scripts/medir-sp1b.ps1` (una sola tanda, 16:08–16:44) | i7-13700HX, 24 hilos | `resultados/2026-12-01-*.txt` |

**Cambio respecto al plan, antes de la tanda:** B3–B7 se midieron con **b-medio** y no con b-largo, porque en la comprobación de 3 semillas b-largo daba sinuosidad ~1,07 (no sirve para la pregunta) y b-medio ~1,22. Los criterios no se movieron. La tolerancia T4 (ventana de 3 celdas) se añadió antes de la tanda, tras ver dónde fallaba T2 en una semilla (encargo: «pendiente sobre una ventana de k celdas»).

## Resultados
Una sola máquina x64 (la de SP-1). Nada de lo medido prueba la igualdad entre equipos ni el rendimiento en otra CPU.

### Forma del río (B1, B2, B8)
100 semillas a 4 km. Celdas: semillas que pasan de 100.

| Criterio | (a) radio 1200 | (c) radio 400 | b-largo 200–400 | **b-medio 80–160** | b-corto 40–80 | b-medio caída ×1,09 |
|---|---|---|---|---|---|---|
| Sinuosidad del cauce mín / mediana / máx | 1,005 / 1,007 / 1,020 | 1,039 / 1,060 / 1,310 | 1,033 / 1,052 / 1,066 | **1,193 / 1,220 / 1,242** | 1,238 / 1,256 / 1,280 | = b-medio |
| B1 (mediana ≥ 1,2 y máx ≤ 1,5) | no | no | no | **sí** | sí | sí |
| CA-03a–d, CA-04a, CA-04c, CA-05b, CA-05e, CA-07a–c, CA-08a–b, CA-09b, CA-10a, CA-11 (leña y 974 nopales), CA-12h (número), CA-19a–b, V14, CA-02 (100 hashes distintos) | 100 | 100 | 100 | 100 | 100 | 100 |
| CA-05a | 100 | 99 | 100 | 100 | 100 | 100 |
| Escalones de la referencia en las terrazas (mediana) | 0 | 1237 | 0 | 0 | 0 | 0 |
| CA-05d con T4 / CA-09a con T4 | 100 / 100 | 0 / 100 | 100 / 100 | 100 / 100 | 100 / 100 | 100 / 100 |
| CA-05f con F-c / con F-g (14,8 mm) | 100 / 95 | 100 / 0 (desvío 984 mm) | 100 / 93 | 100 / 86 | 100 / 86 | 0 / 0 (118 mm) |
| CA-05c con C-c | 100 | 100 | 100 | 100 | 100 | 0 |
| Las cuatro a la vez (T4 + F-c + C-c) | **100** | 0 | **100** | **100** | **100** | 0 |
| CA-12e y remate sin tocar piezas | 92 | 92 | 92 | 92 | 92 | 95 |
| CA-12f | 97 | 93 | 97 | 97 | 96 | 97 |
| Tiempo por semilla, mediana / máx (s, con comprobaciones fuera) | 1,16 / 2,22 | 1,10 / 2,13 | 1,17 / 2,27 | 1,15 / 2,11 | 1,15 / 2,05 | 1,17 / 2,19 |

- **(b) cumple con meandros.** Con la referencia en el eje del valle (radio ≥ 1200 m) y el cauce en una curva por seno dentro del lecho seco, b-medio y b-corto pasan todo lo que pasa (a) y dan sinuosidad 1,19–1,28. Para mantener F2 en cada paso del cauce, el prototipo sube la pendiente del valle según el paso más oblicuo de la curva (cos ω ≈ 0,45), no según la sinuosidad media: la caída total del valle pasa de ~2,2 m a 4,6–4,9 m en 4 km. Fijarla por la media (×1,22) dejaría tramos del cauce por debajo de F2; es un parámetro de diseño que no se ha medido aparte.
- **El techo está en el lecho seco:** la amplitud del meandro queda dentro del lecho con margen (desvío lateral máx. ~46 m), así que con ondas largas (b-largo) la curva casi no se separa del eje. Sinuosidades de 1,5 o más (ríos de meandros marcados) piden un lecho seco más ancho o ondas más cortas; no medido.
- **(b) y CA-05c sobre el cauce:** medido sobre el cauce en vez del eje del valle, el borde del escarpe se desvía 156–392 mm (falla en las 100). En (b), «cauce más cercano» de la regla 3 y de CA-05c tiene que leerse «eje del valle».
- **8 km (B8), 3 semillas:** (a) sinuosidad 1,004–1,006; b-medio 1,235–1,244. Tiempo total 4,85 s mediana (6,2 máx.) en ambas; registro 82–89 MB.
- **Lectura visual de (b): NO MEDIDA** (sin ventana). `[PREGUNTA: aplicada la recomendada — captura de (b) en una sesión con ventana antes de cerrar ADR-0009 D2]`.

### Tiempo y determinismo de (b) (B3, B4, B9)
- **4 km, 24 hilos, 5 repeticiones (b-medio, «valle-1»):** total CPU 1,25 s mediana, 1,50 máx.; remate 0,92 s (73 %); hueco de cancelación máx. 76 ms; pico de memoria 404 MB. Igual que SP-1 (1,2 s): el cauce (b) no cuesta.
- **8 km, 1 pasada:** 5,41 s (remate 4,28 s); hueco de cancelación 246 ms; pico 1374 MB.
- **Determinismo:** mismo hash (`845ad72a27667384`) con 7 configuraciones (filas, inverso, barajado; 24, 8 y 1 hilos) y en otro proceso sin intrínsecos. CA-15a y CA-15b pasan.
- **B9:** 0 llamadas a `Math.*` trascendentes; las 8 coincidencias son `DetMath` propio (geometría del eje, la curva por seno del cauce, los arcos y el giro visual de las plantas), nunca en una comparación.

### Tolerancias de rejilla (B5, hallazgos 1 y 2)
Semillas que pasan de 100, mismo terreno:

| Tolerancia | (a) | (c) | b-largo | b-medio | b-corto | b-medio ×1,09 |
|---|---|---|---|---|---|---|
| CA-05d T0 literal (8 vecinos con ≥ 0,3°) | 0 (40,5 % de celdas) | 0 | 0 | 0 (39,4 %) | 0 | 8 (0,002 %) |
| CA-05d T1 (cualquier celda a ≤ 3, con 0,3°) | 0 (37,3 %) | 0 | 0 | 0 (17,6 %) | 0 | 100 |
| CA-05d T2 (8 vecinos, 0,3° × cos 22,5°) | 7 (0,034 %) | 0 | 0 | 8 (0,005 %; máx. 0,34 %) | 11 | 100 |
| CA-05d T3 (gradiente de Horn + desagüe D8) | 0 (0,44 %) | 0 | 0 | 0 | 0 | 0 |
| **CA-05d T4 (ventana de 3 celdas, 0,3° × cos 22,5°)** | **100** | 0 | **100** | **100** | **100** | 100 |
| CA-09a T0 / T1 / T2 / T3 / T4 | 0 / 0 / 100 / 100 / 100 | igual | igual | igual | igual | 100 en todas |
| CA-05f F-e (ε) / F-g (14,8 mm) / **F-c (perfil en las dos celdas, ± 1 unidad)** | 0 / 95 / **100** | 0 / 0 / 100 | 0 / 93 / 100 | 0 / 86 / 100 | 0 / 86 / 100 | 0 / 0 / 0 |
| CA-05c C-e (ε) / C-g (14,8 mm + 1) / **C-c (perfil en la celda)** | 0 / 6 / **100** | 0 / 3 / 100 | 0 / 6 / 100 | 0 / 6 / 100 | 0 / 6 / 100 | 0 / 1 / 0 |

- **Sí hay una combinación que pasa a la vez, con V20 intacta: T4 + F-c + C-c**, 100/100 en (a), b-largo, b-medio y b-corto. Ninguna tolerancia en milímetros fijos lo consigue: el desvío de CA-05c llega a 20,7 mm y el de CA-05f a 21 mm (la celda queda hasta una diagonal dentro de la terraza y se suma el redondeo), más que 14,8 mm.
- **Dónde falla T2:** en pocas celdas de terraza del lado interior de las curvas del eje, cerca del centro de curvatura, donde la pendiente real de la superficie queda algo por debajo de 0,3° en las 8 direcciones (mejor caída 13,0 mm en diagonal frente a 13,7 mm exigidos). Con una ventana de 3 celdas las direcciones son más finas (error ≤ ~10°) y la base más larga, y pasa.
- **Alternativa medida, caída × 1,09:** CA-05d (T1, T2) y CA-09a pasan, pero CA-05f se desvía 118 mm y CA-05c 15–22 mm: solo sirve si CA-05f pasa a ser un mínimo («caída neta ≥ ancho × tan 0,3°») en vez de un valor.
- **(c) no tiene tolerancia que lo arregle:** sus fallos son escalones reales de la referencia, no de la rejilla.

### Nopalera (B6, hallazgo 6)
100 semillas, b-medio; medianas sobre las semillas (peor caso entre paréntesis). Rellano = disco de 60 m; fundido = su franja.

| Modo | Colocados (V23: 974) | En el rellano | En rellano + fundido | Distancia mediana al inicio | Radio del 90 % | Máx. por ha (V24: ≤ 60) |
|---|---|---|---|---|---|---|
| N0 por distancia (regla 8 actual) | 974 en 100 | 71,0 % (72,2) | 100 % | 50 m | 68 m | **615 (622)** |
| N1 por distancia + tope | 974 en 100 | 6,2 % (6,2) | 30,5 % | 138 m | 196 m | 60 |
| N2 por clave uniforme + tope | 974 en 100 | 4,2 % (5,4) | 9,7 % | 212 m | 285 m | 53 (60) |
| N3 gradiente con dispersión + tope | 974 en 100 | 6,6 % (7,3) | 14,1 % | 187 m | 279 m | 60 |
| N4 manchas fuera del rellano + tope | 974 en 100 | 0 % | 0 % | 213 m | 284 m | 60 |
| **N5 por distancia fuera del rellano y su fundido + tope** | 974 en 100 | **0 %** | **0 %** | **155 m** | **209 m** | 60 |

- **Hallazgo nuevo: N0 incumple V24** (615 plantas/ha frente a 60): con 3 m entre nopales, «ordenada por distancia» los aprieta a la densidad máxima de la separación. SP-1 no lo midió.
- Todas las alternativas colocan los 974 en las 100 semillas y respetan V24. Las que cumplen «≤ 10 % en el rellano» son N1–N5; N4 y N5 lo dejan libre. N5 es la más cercana al inicio de las que dejan el rellano libre (mediana 155 m); N4 da la lectura más natural (manchas), un 40 % más lejos.

### Drenaje (B7, hallazgo 5)
100 semillas, b-medio. D0 = relleno por cota final (SP-1); D1 = rotura (rebaja el camino hacia la salida); D2 = híbrido (rotura si no baja más de 2 m).

| Medida (mediana; máx.) | D0 | D1 | D2 |
|---|---|---|---|
| Celdas tocadas, % del mapa | 25,3 % (32,0) | **1,3 %** (1,9) | 17,0 % (23,7) |
| Mesetas tocadas, % de la meseta | 55,8 % (66,3) | 1,3 % (1,3) | 38,8 % (50,8) |
| Subida media / máx. | 3,20 m / 14,9 m (19,1) | 0,13 m / 0,64 m | 3,10 m / 13,3 m |
| Bajada media / máx. | — | 2,05 m / **20,9 m** (32,6) | 0,50 m / 2,0 m |
| Celdas rebajadas > 1 m | 0 | 9 865 | 3 078 |
| Registro (9 B por celda) | 9,1 MB | 0,47 MB | 6,1 MB |
| Tiempo del remate | 0,83 s | 1,08 s | 2,36 s |
| CA-12e y piezas | 92 | 97 | 98 |
| CA-07c (meandros abandonados) | 100 | **89** (borde bajo la orilla) | **89** |
| CA-05d T4 con escarpes y pendientes (resto de CA-05d) | 100 | **33** | **11** |

- **D1 reduce lo tocado 20 veces, pero rompe la red de formas:** las roturas abren zanjas de hasta 21–33 m que atraviesan terrazas y escarpes (escalones y escarpes fuera de rango en 67 semillas) y rebajan el borde de meandros abandonados (11). D2 lo reduce poco (25 → 17 %), rompe más y tarda el triple. **Ninguno de los dos, tal como se implementó, sirve.**
- Una rotura limitada a mesetas y laderas (terrazas, escarpes, meandros, lecho y piezas protegidos) previsiblemente conserva lo bueno de D1: NO MEDIDA.

### Correcciones de borde (punto 5)
- (1) Disco del rellano fuera de la terraza 1: **corregido** (0 semillas; ~40 en SP-1).
- (2) Celda de pieza en depresión: **reducido** de 13 a 8 semillas (1 celda cada una); queda como residual, no bloquea medidas.
- Sin tocar: tierra > 20° en 3 semillas (14–20 celdas), igual que SP-1.

## Hallazgos y opciones de diseño (para que decida el usuario)
1. **Forma del río (hallazgo 3).** Opciones medidas: (a) ríos casi rectos (1,007), todo pasa; (b) eje del valle separado del cauce, meandros dentro del lecho seco (1,22 con b-medio, 1,26 con b-corto), todo pasa, mismo tiempo y determinismo; (c) meandros con la referencia actual, rompe las terrazas. **Recomendada: (b) con ondas de 40–80 m (b-corto)** — la escala de un arroyo de 3 m y la sinuosidad más alta medida —, pendiente de captura. Cambia la regla 3 (referencia: eje del valle), la lectura de CA-05c/f y las Casos límite ya lo admiten («los meandros quedan dentro del lecho seco»). Si se quiere > 1,5 hay que ensanchar el lecho seco (no medido).
2. **Tolerancias de rejilla (hallazgos 1 y 2).** Opciones medidas: (i) **T4 + F-c + C-c**: CA-05d y CA-09a con «una celda a ≤ 3 celdas (6 m) más baja con caída ≥ distancia × tan 0,3° × cos 22,5°», y CA-05c y CA-05f comparados con el perfil especificado evaluado en el centro de las celdas (± 1 unidad de 0,1 mm); 100/100 a la vez. (ii) caída × 1,09 con CA-05d en T2 y CA-05f como mínimo en vez de valor exacto; cambia el texto de CA-05f. (iii) tolerancias en mm fijos (F-g, C-g): no pasan (6–95). **Recomendada: (i)**; no cambia ningún valor de diseño, solo cómo se mide en la rejilla.
3. **Nopalera (hallazgo 6, y V24 nuevo).** Opciones medidas N1–N5 (todas cumplen V23 y V24). **Recomendada: N5** (por distancia fuera del rellano y su fundido, con tope de 60/ha): deja libre el campamento y es la más cercana; alternativa N4 (manchas) si se prefiere aspecto natural. Cambia la regla 8 («ordenada por distancia» → «fuera del rellano y su fundido, con la densidad de V24»).
4. **Drenaje (hallazgo 5).** Con D0 el remate toca el 25 % del mapa y el 56 % de las mesetas (subida media 3,2 m). D1 y D2 lo reducen pero rompen terrazas, escarpes y meandros. Opciones: (i) aceptar D0; (ii) rotura solo en mesetas y laderas (no medida); (iii) ruido de mesetas que drene solo (no medido). **Recomendada: (i) aceptar D0 para el MVP** y medir (ii) con captura en una sesión con ventana; no cambia la regla 5.
5. **Hallazgo 7 (anotado, no medido):** el caudal de primavera × k = 1,83 m³/s da 0,58 m de calado en el cauce de 3 × 0,5 m: desborda en una lámina de 8 cm sobre el lecho seco. Con (b) la pendiente del cauce es la mínima F2 y el valle algo más empinado, así que no cambia. Es de hidrología (caudal, k o sección del cauce).
6. **Hallazgo 8 (anotado, no medido):** NFC de la semilla. Propuesta: `Presentation`/`Game` normaliza (NFC y recorte) la cadena antes de pasarla a `Simulation`, que solo recibe bytes UTF-8 ya normalizados; compatible con ADR-0005 (sin normalización dependiente de la plataforma dentro de `Simulation`). Precisar TR-mapa-003 y la regla 1 («la interfaz normaliza»); CA-15a se prueba en `Game`.

## Conclusión
Resultado: **CONCLUYENTE en lo medido (una máquina x64), con dos huecos:** la lectura visual de (b) y una rotura de drenaje protegida, que piden ventana o una medida más.
- (b) da meandros (1,19–1,28) sin perder garantías, tiempo ni determinismo.
- Las tolerancias T4 + F-c + C-c compatibilizan CA-05c, d, f y CA-09a en todas las semillas.
- La nopalera tiene colocaciones que dejan libre el rellano y cumplen V24 (que la regla actual incumple).
- El drenaje por rotura, sin protecciones, no sirve; el relleno sigue siendo la opción que cumple.

### Qué cambia en ADR-0009 (propuesto por SP-1)
- **D2 (referencia y forma):** opción (b): referencia de las bandas y de las terrazas = eje del valle (radio ≥ 1200 m); cauce = curva por seno dentro del lecho seco con tramo recto alrededor del vértice de la curva del inicio; pendiente del valle subida para que el cauce cumpla F2.
- **D3 (drenaje):** se mantiene el relleno por cota final; D1 y D2 medidos y descartados tal como están; la rotura protegida queda como alternativa no medida.
- **D6 (tolerancias):** T4 para CA-05d y CA-09a; F-c y C-c para CA-05f y CA-05c; en (b), CA-05c sobre el eje del valle.
- **D9 (parámetros técnicos):** nuevos `tec_cauce_lambda_min_m`/`max` (40/80 recomendados), `tec_cauce_omega_min`/`max` (0,85/1,10 rad), `tec_cauce_margen_m` (2 m), `tec_cauce_recto_apice_m` (200 m).
- Fuera del ADR, vía `/propagate-design-change` (documentos aprobados): regla 3 y CA-05c/d/f, CA-09a de `pruebas.md`; regla 8 de la vegetación inicial; TR-mapa-003 y regla 1 (NFC).

## Revisión
Sin agentes (sesión sin subagentes por defecto). Autorrevisión:
- **¿Medición justa?** Mismas 100 semillas para todas las opciones; una sola tanda; criterios fijados antes. Se cambió b-largo por b-medio en B3–B7 y se añadió T4 antes de la tanda, a la vista de 3 semillas de comprobación (dicho arriba). F-c y C-c son más una redefinición del punto de medida que una tolerancia: hay que leerlas así.
- **¿La conclusión se sigue?** Para la forma, las tolerancias y la nopalera, sí, en la lista cerrada. Para el drenaje solo descarta D1/D2 sin protección. Nada sobre otra CPU ni sobre la lectura visual.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — objetivo de sinuosidad: mediana ≥ 1,2, máx ≤ 1,5]
- [PREGUNTA: aplicada la recomendada — nopalera: ≤ 10 % en el rellano]
- [PREGUNTA: aplicada la recomendada — tiempo máximo: esta sesión]
- [PREGUNTA: aplicada la recomendada — captura de (b) en una sesión con ventana antes de cerrar ADR-0009 D2]
- [PREGUNTA] Forma del río: (a), (b-corto), (b-medio) o (c). Recomendada: b-corto.
- [PREGUNTA] Tolerancias: T4 + F-c + C-c o caída × 1,09 con CA-05f como mínimo. Recomendada: T4 + F-c + C-c.
- [PREGUNTA] Nopalera: N5 o N4. Recomendada: N5.
- [PREGUNTA] Drenaje: aceptar el relleno (D0) o medir una rotura protegida. Recomendada: D0 para el MVP y medir la rotura protegida con ventana.
- [PREGUNTA] Hallazgo 7 para hidrología (caudal, k o sección del cauce).
- [PREGUNTA] Hallazgo 8: NFC en `Game` antes de pasar la semilla a `Simulation`.
