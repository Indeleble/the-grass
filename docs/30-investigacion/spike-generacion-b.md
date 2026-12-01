---
titulo: Spike — generación del mapa, continuación (SP-1b): cauce con meandros en el lecho, tolerancias de rejilla, nopalera y drenaje
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-12-01
relacionados: [docs/30-investigacion/spike-generacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md]
origen: SP-1 (spike-generacion.md, resultado PARCIAL), hallazgos 1, 2, 3, 5 y 6
resultado: pendiente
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
- **(c) Meandros marcados con la referencia actual** (A-p de SP-1, radio 400 m).

### Tolerancias de rejilla (hallazgos 1 y 2)
Se miden a la vez sobre el mismo terreno (son criterios, no generadores):
- **CA-05d y CA-09a (vecino más bajo con F1 ≥ 0,3°):** T0 literal (8 vecinos); T1 vecindad ampliada (cualquier celda a ≤ 3 celdas, en cualquier dirección); T2 tolerancia angular de la rejilla de 8 (F1 ≥ 0,3° × cos 22,5° ≈ 0,277°); T3 pendiente por gradiente de Horn 3×3 ≥ 0,3° con 1 % de margen por la cuantización de 0,1 mm, más un vecino estrictamente más bajo (desagüe D8).
- **CA-05f (caída neta):** F-ε literal (ε = 0,1 mm); F-g tolerancia de rejilla de SP-1 (√2 × 2 m × tan 0,3° = 14,8 mm); F-c comparado con el perfil en la posición de las dos celdas (± 1 unidad por redondeo).
- **CA-05c (cota del borde del escarpe):** C-ε literal; C-g tolerancia de una celda en diagonal por la caída (14,8 mm + 1 unidad); C-c en la posición de la celda.
- Variante del generador: caída × 1,09 (SP-1) con los criterios literales.

### Nopalera (hallazgo 6)
N0 por distancia (regla 8 actual); N1 por distancia excluyendo el rellano y su franja de fundido; N2 por clave uniforme dentro del radio; N3 gradiente con dispersión (clave × (d/R + 0,2): más densa cerca, sin anillo lleno); N4 manchas (8 centros por clave fuera del rellano, separados ≥ 60 m, celdas por distancia a su centro); N5 por distancia con tope de densidad en el rellano (`densidad_arranque_max_por_ha`, 15/ha). Todas con celdas viables, `nopal_distancia_min_m` y el flujo de azar de la vegetación.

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

## Resultados
Pendiente de la tanda.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — objetivo de sinuosidad: mediana ≥ 1,2, máx ≤ 1,5]
- [PREGUNTA: aplicada la recomendada — nopalera: ≤ 10 % en el rellano]
- [PREGUNTA: aplicada la recomendada — tiempo máximo: esta sesión]
