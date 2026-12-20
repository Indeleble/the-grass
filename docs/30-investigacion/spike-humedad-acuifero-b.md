---
titulo: Spike SP-7b — humedad y acuífero, tanda de medición del borrador ADR-0013
sistema: transversal
estado: borrador
fecha: 2026-12-01
relacionados: [docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/30-investigacion/spike-humedad-acuifero.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/30-investigacion/spike-agua-fotogramas-optimizacion.md]
origen: criterios 1–4 de «Antes de aprobar» del borrador ADR-0013; sesión en paralelo spike-humedad-b, sin usuario delante
---

# Spike SP-7b: humedad y acuífero, tanda de medición de ADR-0013

## Pregunta
¿Se sostiene la recomendada A1 del borrador ADR-0013 cuando se mide lo que solo razona? En concreto:
1. ¿El cubo exponencial **entero** (tabla de e^−x generada con la exp determinista de ADR-0004), con n = 4 subpasos por día natural, cumple CA-28 con 10, 15 y 90 días por estación, da en la GPU el mismo hash que su gemela y cuesta ≤ 2,5 ms por subpaso a 4 km?
2. ¿El calendario A1 (subpasos repartidos en el día, dentro de la petición del agua) a 50x, en el `RenderingDevice` principal con el render y el agua (G) activos, no pierde tiempo real, cabe en 10 ms de agua por fotograma y deja la foto de H a tiempo para el cierre? ¿Cómo se compara con A2 (bloque diario)? ¿Qué tamaño tiene el «golpe de medianoche» de la descarga del acuífero en el cauce?
3. ¿La infiltración al empezar la tormenta vertiendo solo el exceso (decisión D4) conserva el ejemplo de F2 y cambia la escorrentía de ladera frente a F2 diario, con balance exacto y un coste añadido pequeño?
4. ¿Con la infiltración de la lámina como tasa lenta (× k), la recarga bajo una lámina permanente deja de depender de `dias_por_estacion`?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-017 | Humedad y acuífero en la GPU junto al agua, gemela, lectura para la fase 3 | ADR-0013 D1, D2, D8 |
| TR-agua-009 (resto) | Presupuesto de la humedad | ADR-0013 «Rendimiento» (≤ 2,5 ms por subpaso, propuesto) |
| TR-tiempo-005 | P8 de ADR-0002: tasas de varios días naturales | ADR-0013 D5 |
| TR-determinismo-004 | Cantidades exactas | ADR-0013 D3 |

## Decisiones que alimenta
ADR-0013 (borrador): criterios de validación 1 a 4, preguntas abiertas 1, 3, 4, 6, 7, 10. No se escribe el ADR aquí.

## Restricciones
- ADR aprobados leídos por secciones: 0001 (D6, D11, D13, D14: 10 ms de agua por fotograma al repartir; solo despacho directo), 0002 (D7 cola del agua y R; D8 tope T = 4 a 50x; D9: 50x = 120 pasos/s, 2 por fotograma; se pierde tiempo real, nunca pasos), 0004 (agua en 0,1 L; `DetMath` con `+ − × ÷`), 0006, 0008 (trozos 16×16), 0010 (foto diaria de Humedad).
- `Simulation` sin Godot: la gemela y las tablas se calculan en la consola .NET y se enlazan en el proyecto Godot (mismo fuente).
- **Una sola máquina x64:** portátil i7-13700HX (16 núcleos, 24 hilos), 32 GB, RTX 4070 Laptop 8 GB, Windows 11 10.0.26300; .NET SDK 8 (consola `Release`); Godot 4.7.2 mono con ventana y Vulkan. Hardware objetivo: [PREGUNTA] (R-04). El reloj de la GPU del portátil varía con la carga (spikes 4, 5 y 9).
- Base de spikes: **v1.1**, copiada a través del spike 9 (`spike-agua-fotogramas-optimizacion`: G en el dispositivo principal, reparto en fotogramas, marcas de tiempo) más el núcleo de SP-7. `DetMath` no existe aún en `src/`: se usa la exp propia de SP-4 (`OwnMath.Exp`, solo `+ − × ÷`, `Round` y `ScaleB`) como sustituto, dicho.

## Opciones medidas
- **Integración (P8):** E-exp entero con tabla (recomendada) frente a la referencia `double` convergida; salida E-n explícito con n ≈ 16 solo si E-exp entero falla (no se mide si no falla).
- **Calendario:** A1 (un subpaso de humedad cada ⌊1.440 / N⌋ pasos, dentro de la petición del agua de ese paso, foto de H pedida en p − R_h) frente a A2 (N subpasos seguidos tras el último paso del día, repartidos en fotogramas con el presupuesto) y frente a una base sin humedad.
- **Tormenta:** (a) D4: pasada de tormenta al empezar (I = min(lluvia, capacidad, hueco)), exceso como lluvia pendiente vertida con el hietograma; (b) cupo que la lluvia de cada paso va gastando; (c) F2 una vez al día sobre la lámina que quede (lo de SP-7).
- **Infiltración bajo lámina:** F2 como evento diario (especificación actual, SP-7) frente a D4 (tasa lenta × Δt).

### Construcción (análisis propio, se comprueba al medir)
El cubo exponencial con coeficientes fijos al inicio del subpaso se reduce a evaluar las fórmulas explícitas de E, T y P con la **humedad media del subpaso** W̄ = W·φ(x) + μ·Δt·ψ(x), con x = λ·Δt, φ(x) = (1 − e^−x)/x y ψ(x) = (x − 1 + e^−x)/x². Así no hay división por λ ni enteros de 64 bits en la GPU: dos tablas Q16 (φ y ψ) con interpolación lineal, paso 2⁻⁸ en x ∈ [0, 16), 4.097 entradas cada una. Fuera del dominio, φ ≈ 1/x y ψ ≈ 1/x (error < 2⁻¹⁵ para x ≥ 16 con el término exponencial despreciado; se comprueba).

## Métricas y criterios (fijados el 2026-12-01, antes de medir)
Lista cerrada; como mucho 3 pasadas por medida (1 en las de un año de juego); mediana y máximo. Criterios de ADR-0013 «Antes de aprobar» salvo donde se dice.

| # | Métrica | Unidad | Cómo se mide | Escala o carga | Criterio | Origen |
|---|---|---|---|---|---|---|
| N1 | Error de las tablas φ y ψ (y de e^−x implícita = 1 − xφ) frente a la exp determinista en `double` | absoluto, Q16 | `Banco.dll tablas` | x ∈ [0, 64], 10⁶ puntos | ≤ 2⁻¹⁵ | ADR-0013 criterio 1 (propuesto) |
| N2 | M1 de SP-7 con E-exp entero | fracción | `Banco.dll p8b` | casos de CA-28 de SP-7; 10, 15 y 90 días; n = 1, 2, 4 (el criterio es n = 4); semántica de SP-7 (F2 diario) y semántica D4 | ≤ 0,02 × máx(\|ref\|, 5 mm) en todo proceso con n = 4 | regla 17 / CA-28; piso de SP-7 [PREGUNTA: aplicada la recomendada de SP-7, 5 mm] |
| N2b | CA-10c | sí/no | `p8b` | año, 4 sustratos | se cumple en todos | CA-10c |
| N3 | Hash GPU = gemela con E-exp entero + infiltración D4 | hash | Godot `bench=humedad` (dispositivo local) | 4 km, día de tormenta de 10 mm; N = 5, 25, 37 | idéntico | ADR-0013 D1 |
| N4 | Coste por subpaso en GPU | ms | `bench=humedad` (local, Submit + Sync) y marcas de tiempo en el dispositivo principal con render (C1) | 4 km | ≤ 2,5 ms | ADR-0013 «Rendimiento» (propuesto) |
| C1 | Tiempo real perdido a 50x | % del tiempo ideal (120 pasos/s) | Godot `bench=render` con humedad, `spf=2`, 60 fps, sin vsync | 4 km, G en estiaje; base sin humedad, A1, A2 | A1: pérdida atribuible a la humedad (A1 − base) = 0 [PREGUNTA: aplicada la recomendada, tolerancia de 1 fotograma por día por ruido] | ADR-0013 criterio 2 |
| C2 | Esperas por la humedad | nº de fotogramas en que un paso no se autoriza por falta de foto de H o porque el bloque diario ocupa la cola | ídem | ídem | A1: 0 | ídem |
| C3 | Agua + humedad por fotograma | ms de GPU (marcas de tiempo) | ídem | ídem | ≤ 10 ms (p99 y máximo informados) | ADR-0001 D14 |
| C4 | Latencia de la foto de H (8 MB `uint16`, asíncrona) | pasos y fotogramas desde la petición | ídem | ídem | llega en ≤ R_h = 20 pasos (10 fotogramas a 50x) | ADR-0013 D2 |
| C5 | Cierre del día | ms de CPU del hilo principal y espera | ídem | ídem | dato; en A1 sin espera | ADR-0002 (cierre ≤ 50 ms) |
| C6 | Hash del calendario | hash de W, lámina de humedad y P | A1 en el dispositivo principal a 50x y a otra velocidad (`spf=1`) frente a la gemela con el mismo calendario | 4 km, 2 días de juego | idéntico | ADR-0013 criterio 2 |
| C7 | Año de juego | C1–C4 | A1 durante 60 días de juego (un año con 15 días por estación) | 4 km | C1 y C2 = 0 | ADR-0013 criterio 2 |
| G1 | Golpe de medianoche | pico de caudal y de lámina en el cauce aguas abajo frente al caudal base | consola, gemela entera del agua (`IntWater`) en el valle de 1 km | descarga del acuífero de 6.000 m³/día (ejemplo de F5) en las celdas de cauce de un tramo: de golpe a medianoche (A2), N = 25 pulsos (A1 sin caudal) y repartida por paso (D6) | dato (sin umbral aprobado) | ADR-0013 análisis 2 |
| T1 | Ejemplo de F2 | mm | `Banco.dll tormenta` | celda de limo del ejemplo (70 mm) | 62,5 infiltrados, 7,5 de exceso, exacto | hidrología F2 |
| T2 | Escorrentía de ladera y balance | mm por celda y unidades de 0,1 L | ídem | ladera 1D de 200 celdas (400 m, 5 %), limo y arena, cobertura 0 y 1, 70 mm en 1 h y 3 h; (a), (b), (c) | dato; balance exactamente 0 | ADR-0013 análisis 3 |
| T3 | Coste añadido por paso de tormenta | % del paso de agua de tormenta | GPU: pasada de tormenta (una vez) y vertido de la lluvia pendiente por celda frente al núcleo de lluvia uniforme de G | 4 km | ≤ 5 % | ADR-0013 criterio 3 (propuesto) |
| I1 | Lo que cede una fuente permanente por estación | mm | `p8b` caso «fuente» (lámina permanente que percola e infiltra) | grava, arena, limo; 10, 15 y 90 días | máx/mín − 1 ≤ 0,02 con D4 (hoy 690 frente a 1.646 mm) | ADR-0013 criterio 4 |

Reglas: `Release`, calentamiento, mismas semillas y cargas en todas las opciones. La humedad en Godot (C1–C7) usa su propia lámina (el campo sintético de SP-7), no la de G: el coste es el mismo y así su hash se puede comparar con la gemela (la lámina de G no es igual bit a bit a la suya, ADR-0001 D11). La G de C1 da la carga real del agua en el mismo dispositivo.

## Plan
- Se construye: tablas φ/ψ y E-exp entero en la gemela y en GLSL; infiltración D4 (tasa con resto por celda; pasada de tormenta y lluvia pendiente); experimentos de consola `tablas`, `p8b`, `tormenta`, `golpe`; en Godot, `bench=humedad` (local: N3, N4, T3) y la humedad dentro de `RenderBench` (principal: C1–C7) con calendario A1/A2.
- Se corta: acuífero en la GPU (va en CPU, exacto, SP-7), tope del hueco del acuífero, caras cerradas de F7, edición de columna, riego, acoplamiento de la humedad a la lámina de G (ver Reglas), terreno del generador, 8 km.
- Orden: N1 → N2/I1 (pueden activar la salida n ≈ 16) → T1/T2 → N3/N4/T3 → C1–C7 → G1.
- Tiempo máximo: una sesión **[PREGUNTA: aplicada la recomendada, sin usuario]**.
- Código: `prototypes/spike-humedad-acuifero-b/` · Salidas: `prototypes/spike-humedad-acuifero-b/resultados/`.

## Registro de ejecución
Máquina de todas las filas: la de Restricciones.

| Fecha | Commit del código | Comando | Resultado (`resultados/`) |
|---|---|---|---|
| 2026-12-01 | a175009 | `dotnet sim/bin/Release/net8.0/Banco.dll tablas` | `2026-12-01-N1-tablas.txt` |
| 2026-12-01 | a175009 | `Banco.dll ladera` | `2026-12-01-T-ladera.txt` |
| 2026-12-01 | a175009 | `Banco.dll p8b` (n = 1, 2, 4; I1 con n = 4) | `2026-12-01-N2-p8b.txt` |
| 2026-12-01 | dea8a63 | `Banco.dll p8b --n 8,16 --n-fuente 16` (la salida «n ≈ 16», medida con E-exp porque el fallo de n = 4 está en la infiltración D4) | `2026-12-01-N2-p8b-salida-n8-16.txt` |
| 2026-12-01 | 9731a0f | `Banco.dll golpe` (16 hilos) | `2026-12-01-G1-golpe.txt` |
| 2026-12-01 | 9731a0f | humo: `bench=render hum=a2 dias-juego=1` (descartado; enseñó que G se para a 50x con R = 3) | — |
| 2026-12-01 | 9731a0f | Godot `bench=humedad size=2000 reps=3` (dispositivo local: N3, N4, T3) | `2026-12-01-L-local.txt` |
| 2026-12-01 | 9731a0f | Godot `bench=render flow=estiaje fps=60 frame-ms=10 dias-juego=3`, `hum=off / a1 / a2`, R = 3 (lag del agua de ADR-0002), 2 pasadas | `R0-base-1/2`, `R1-a1-1/2`, `R2-a2-1/2` |
| 2026-12-01 | 9731a0f | ídem con `hum=a1 pps=60` (25x, C6) | `R3-a1-25x` |
| 2026-12-01 | 9731a0f | ídem con `lag=8`, `hum=off / a1 / a2` (1 pasada) | `R5-base-lag8`, `R6-a1-lag8`, `R7-a2-lag8` |
| 2026-12-01 | 9731a0f | ídem con `hum=a1 lag=8 dias-juego=60` (un año, C7; 1 pasada) | `R4-a1-anio` |

## Resultados
**M** = medido, **E** = estimado. 4 km = 2000 × 2000 celdas de 2 m. N = subpasos por día de juego (n = 4: 5 / 25 / 37 con 90 / 15 / 10 días por estación).

### 1. Cubo exponencial entero (criterio 1)
| Métrica | Resultado | Criterio |
|---|---|---|
| N1 tablas | φ: 2,28·10⁻⁵; ψ: 2,27·10⁻⁵ de error máximo en [0, 64] (**M**). 2 tablas de 4.098 entradas (32 KB). La e^−x implícita (1 − xφ) no la usa el núcleo; su error crece con x (8,5·10⁻⁵ en x = 4) | ≤ 2⁻¹⁵ = 3,05·10⁻⁵ → **cumple** |
| N2, semántica de SP-7 (F2 diario) | peor error 0,047 / 0,024 / **0,0147** con n = 1 / 2 / 4 (n = 4: 0,0120 / 0,0138 / 0,0147 con 10 / 15 / 90 días; lo fija la P de arcilla) (**M**) | ≤ 0,02 con n = 4 → **cumple** |
| N2, semántica D4 (tormenta + infiltración × Δt) | n = 4: **0,032 / 0,026 / 0,0147** con 10 / 15 / 90 días; todo lo que falla es la evaporación libre de la charca (9,74 frente a 10,05 mm en otoño con 10 días). n = 8: la charca cumple, pero la P de arcilla falla (0,023) (**M**) | → **no cumple** con 10 y 15 días |
| N2, la salida «n ≈ 16» | n = 8: 0,023–0,026; n = 16: **0,051–0,059** (lateral de grava y P de arcilla), con las dos semánticas (**M**) | → **no cumple**; el error *crece* con n |
| N2b CA-10c | se cumple con todos los n (1–16), días y semánticas (**M**) | cumple |
| N3 hash GPU = gemela (E-exp + D4, día de tormenta de 10 mm) | idéntico con N = 5, 25 y 37; 0 celdas distintas, sumas por trozo iguales, balance 0 (**M**) | **cumple** |
| N4 coste por subpaso a 4 km | dispositivo local (Submit + Sync): 1,494 ms el explícito de SP-7, 1,522 E-exp, **1,500 E-exp + D4** (máx. 1,54). Dispositivo principal con render y G (marcas de tiempo): mediana 0,85–1,30, máx. **1,71 ms** (**M**). La tabla no cuesta nada medible: el núcleo está limitado por memoria | ≤ 2,5 ms → **cumple** |

Por qué el error crece con n (sin medir, **E**): lo que falla con n = 8–16 es el lateral (F7 con el tope de un cuarto) y la P de arcilla, que se mueve en múltiplos de 4.096 f (D3); con más subpasos cada uno mueve menos y el redondeo pesa más. Hipótesis, no comprobada.

### Infiltración bajo lámina (criterio 4)
| Métrica | Resultado | Criterio |
|---|---|---|
| I1, semántica de SP-7 | lo que cede la fuente cambia 0,13–1,6 veces entre 10 y 90 días (grava en verano: 691 / 792 / 1.646 mm; reproduce el hallazgo 4 de SP-7) (**M**) | rompe CA-28 |
| I1, semántica D4 (n = 4) | referencia: 0,0000–0,0001 de dispersión; entero: **≤ 0,0174** (grava en primavera) (**M**). Pero el nivel queda bajo: grava 2.066–2.101 frente a 2.280 mm (−8 a −9 %), arena −4 %, limo −1 % | ≤ 0,02 → **cumple el invariante**; la exactitud frente a la referencia, no (≈ 0,09 en grava) |
| I1, D4 con n = 16 | dispersión ≤ 0,009; nivel −3 % en grava (**M**) | cumple |

### Tormenta (criterio 3)
| Métrica | Resultado | Criterio |
|---|---|---|
| T1 ejemplo de F2 | 62,5 mm infiltrados y 7,5 de exceso, exactos (2.500 y 300 unidades) (**M**) | cumple |
| T2 ladera de 400 m al 5 %, 70 mm | limo sin cubierta, 1 h: escorrentía (a) 14,2 / (b) 9,8 / (c) **70,0** mm; limo con cubierta 0,5: 4,3 / 2,2 / 70,0; con cubierta 1: 0 / 0 / 70; arena (hueco de 27 mm): 37,9 / 38,5 / 70,0. Con 3 h: (a) 11,5 y (b) 13,9 en limo desnudo. Balance **0 exacto** en todos (**M**) | dato; (c) pierde toda la tormenta en ladera y con ella el efecto de la vegetación |
| T3 coste añadido (dispositivo local, 4 km) | pasada de tormenta: 0,641 ms, **una vez** por tormenta. Vertido de la lluvia pendiente: 0,348 ms por paso frente a 0,052 de la lluvia uniforme de G → **+0,30 ms por paso = +15 %** del paso de agua en estiaje (1,96–1,99 ms) (**M**). En tormenta el paso de agua cuesta más, así que el porcentaje real es menor (**E**). Si el vertido se funde en la entrada de lluvia del núcleo del agua, queda una lectura de 16 MB por paso: unos 0,05–0,1 ms, 3–5 % (**E**, sin medir) | ≤ 5 % → **no cumple** como despacho aparte |

### Calendario en el dispositivo principal (criterio 2)
Godot 4.7.2 con ventana, Vulkan, 60 fps sin vsync, 50x = 120 pasos/s (2 por fotograma), tope T = 4, 10 ms de agua por fotograma, G en estiaje en el mismo `RenderingDevice` que el render; N = 25 (15 días por estación), R_h = 20. Pérdida de tiempo real = 1 − pasos hechos / pasos de 50x.

| Ejecución | Tiempo real perdido | Pasos tirados por T | Esperas por la humedad (foto / bloque A2) | Agua + humedad por fotograma, p99 / máx. (ms) | Subpaso en el principal, mediana / máx. (ms) | Hash humedad GPU = gemela |
|---|---|---|---|---|---|---|
| Base, R = 3 (2 pasadas) | 39,6 % / **25,0 %** | 2.680 / 1.361 | — | 4,74 / 5,38; 4,09 / 4,12 | — | — |
| A1, R = 3 (2) | 28,6 % / **25,0 %** | 1.634 / 1.364 | 0 / 0 | 5,11 / 5,50; 5,20 / 5,60 | 1,13 / 1,60 | idéntico |
| A2, R = 3 (2) | 25,2 % / **25,2 %** | 1.386 / 1.386 | 0 / **12** | 4,09 / 8,74; 4,09 / 8,67 | 1,11 / 1,57 | idéntico |
| Base, R = 8 | **0,07 %** | 3 | — | 3,55 / 3,57 | — | — |
| A1, R = 8 | **0,07 %** | 3 | 0 / 0 | 4,57 / 5,01 | 1,09 / 1,52 | idéntico |
| A2, R = 8 | **0,47 %** | 25 | 0 / **13** | 3,55 / 8,40 | 1,07 / 1,49 | idéntico |
| A1, R = 3, 25x (C6) | 0,02 % | 0 | 0 / 0 | 3,33 / 4,19 | 1,30 / 1,71 | idéntico, **mismo hash que a 50x** |
| A1, R = 8, **60 días** (C7) | **0,03 %** | 4 | 0 / 0 | 3,48 / 5,00 | 0,85 / 1,52 (1.500 subpasos) | idéntico |

(**M** todas.) La primera pasada de base y de A1 con R = 3 tuvo 27 y 8 fotogramas de ~450 ms (tirones de la máquina al empezar, sin otro proceso de .NET o Godot); se informa y se usa la segunda.

| Métrica | Resultado | Criterio |
|---|---|---|
| **Hallazgo: R = 3** | Con R = 3 **el agua sola** (base, sin humedad) pierde el 25 % del tiempo real a 50x: ~1.358 fotogramas por medida en que el resumen de k − R no ha vuelto. Con R = 8, 0,07 %. Explicación probable (**E**): en el dispositivo principal la lectura asíncrona vuelve al fotograma siguiente como pronto, y 2 pasos por fotograma agotan R = 3. **No es de la humedad**, pero toca ADR-0001/0002 (S-4 midió 0 esperas con R = 3 sin render en el principal) | fuera del alcance; se informa |
| C1 pérdida atribuible (A1 − base) | R = 3: 0,04 puntos; R = 8: **0,00**; año: 0,03 % con 4 pasos tirados en 60 días (**M**) | ≤ 1 fotograma/día → **cumple** |
| C1 A2 | R = 8: +0,40 puntos, 22 pasos más tirados en 3 días ≈ **3,7 fotogramas por día** (**M**) | **no cumple** |
| C2 esperas | A1: **0** en 3 y 60 días. A2: 12–13 fotogramas con el bloque en la cola en 3 días (**M**) | A1 cumple |
| C3 agua + humedad por fotograma | A1: máx. **5,6 ms**; A2: máx. **8,7 ms** (el bloque) (**M**) | ≤ 10 ms → cumplen las dos; A1 con margen |
| C4 foto de H (7,6 MB + sumas por trozo, asíncrona) | llega en **1 fotograma** (1–4 pasos) siempre; margen antes del cierre: 17–21 pasos de los 20 de R_h (**M**). Leída de forma bloqueante cuesta 6,9 ms (local) | ≤ R_h → **cumple** |
| C5 cierre del día (callback de la foto, CPU) | 0,9–3,2 ms en los 60 cierres del año y en las tandas con R = 8; sin espera en A1. Valor raro de 46–64 ms solo en el **último** cierre de las tandas con R = 3 (**M**); coincide con el fin del banco, sin aislar (**E**) | dato; sin espera → cumple |
| C6 hash del calendario | GPU = gemela con A1 y A2, a 50x y a 25x, con R = 3 y R = 8: el mismo hash (`2a1a9abe…` en 3 días; `1efcffb5…` en 60) (**M**) | **cumple** |
| C7 año de juego | 60 días: C1 = 0,03 %, C2 = 0, foto a tiempo en los 60 cierres, hash idéntico (**M**) | **cumple** (con R = 8) |

### Golpe de medianoche (G1)
Valle de la base a 1 km, gemela entera del agua (`IntWater`), caudal base de estiaje 0,183 m³/s; descarga de 6.000 m³ por día de juego (0,069 m³/s de media) en las 147 celdas de cauce entre 50 y 200 m. Caudal y lámina máxima del cauce en las caras de 248, 496 y 752 m durante un día (**M**; balance 0 exacto en las cuatro):

| Reparto de la descarga | Q máx. (m³/s) en 248 / 496 / 752 m | Lámina máx. (m) en 248 / 496 / 752 m | Q medio del día en 496 m |
|---|---|---|---|
| Sin descarga | 0,183 / 0,183 / 0,183 | 0,30 / 0,31 / 0,27 | 0,183 |
| A2: de golpe a medianoche | **3,09 / 0,82 / 0,60** (17 / 4,5 / 3,3 veces el base) | **0,70 / 0,59 / 0,53** | 0,222 (parte queda en la llanura) |
| A1 sin caudal: 25 pulsos | 0,51 / 0,35 / 0,29 (oscila cada ~58 min entre 0,21 y 0,35 en 496 m) | 0,46 / 0,41 / 0,35 | 0,251 |
| D6: aporte igual en cada paso | 0,252 / 0,252 / 0,252 (constante tras ~1 h) | 0,37 / 0,37 / 0,33 | 0,251 |

Lectura: la descarga de golpe es una ola de 17 veces el caudal base cerca del vertido y sube la lámina 0,4 m; con D6 no hay ola (+38 % constante). A1 sin D6 deja 25 pulsos visibles. El golpe lo quita D6, no el calendario.

### No medido
- Pasada de tormenta y vertido en el dispositivo **principal** (T3 solo en local); tormenta real de G junto a la humedad.
- Acuífero con tope del hueco, F7 con caras cerradas, edición de columna, riego (capa dispersa de D8), agua visible (D9), 8 km.
- Reparto de los 50 ms del cierre entre sistemas (solo el callback de la foto).
- Otro equipo ni otra GPU: todo es del portátil de Restricciones.

## Veredicto: **PARCIAL**
- **Criterio 2 (calendario A1): se sostiene.** 0 esperas atribuibles a la humedad en un año a 50x, foto en 1 fotograma, ≤ 5,6 ms por fotograma, hash idéntico a cualquier velocidad. A2 pierde ~3,7 fotogramas por día y mete picos de 8,7 ms. **Condición:** solo se ha medido 50x sin pérdidas con R = 8; con R = 3 el agua sola ya pierde un 25 %.
- **Criterio 1: cumple a medias.** Tabla, hash y coste cumplen; el error del cubo con n = 4 cumple con la semántica de SP-7, pero **no con la de D4** con 10 y 15 días por estación (evaporación libre de la charca, 0,032). La salida n ≈ 16 **no sirve**: el error crece con n.
- **Criterio 3: cumple a medias.** El ejemplo de F2 sale exacto y D4 (a) conserva el efecto de la vegetación en ladera (F2 diario lo pierde todo); el vertido como despacho aparte cuesta +15 % (> 5 %).
- **Criterio 4: cumple el invariante** (≤ 0,0174), pero con n = 4 la recarga de una fuente sobre grava queda un 8–9 % por debajo de la referencia.

## Qué cambia en ADR-0013 (propuesta; decide el usuario)
**Confirmadas por medida**
- **D1:** núcleo entero en la GPU con gemela idéntica bit a bit (N = 5/25/37 y 1.500 subpasos de un año).
- **D2 / A1:** sin esperas, foto a tiempo, mismo hash con cualquier velocidad. Cambiar el dato de coste de D2: **0,9–1,5 ms** por subpaso medido (no 2,06). R_h = 20 deja 17 pasos de margen: se puede mantener **[PREGUNTA: aplicada la recomendada, mantener 20]**.
- **D5, la tabla:** cumple, con otra forma de la que dice el ADR. En vez de una tabla de e^−x hay **dos tablas Q16, φ y ψ** (4.097 entradas, paso 2⁻⁸, x < 16; error ≤ 2,3·10⁻⁵ ≤ 2⁻¹⁵). Así no hay que dividir por λ en la GPU.
- **D4, la parte de la tormenta:** el resultado es exacto y el balance es 0.
- **D4, la parte de la lámina:** el invariante de `dias_por_estacion` se cumple.
- **D6:** la descarga repartida en cada paso evita la ola de 17 veces el caudal base. G1 apoya D6.
- **D8:** la foto asíncrona llega en un fotograma. Conviene añadir que nunca se lee de forma bloqueante (6,9 ms).
- **«Rendimiento»:** ≤ 2,5 ms por subpaso se cumple con margen (máx. 1,71 en el principal).

**No confirmadas o que cambian**
- **D5, n = 4 con D4:** falla la evaporación libre de la charca con 10 y 15 días por estación. Además hay que **quitar la salida «n ≈ 16»**, porque el error sube con n (0,051–0,059). Propuesta **[PREGUNTA: aplicada la recomendada]**: antes de aprobar, un spike corto que (a) confirme la causa (redondeo del lateral y de la P en múltiplos de 4.096 f, **E**) y (b) mida E_libre integrada dentro del cubo exponencial en vez de explícita (D12). Si (b) basta, n = 4 se mantiene.
- **D4, coste:** el vertido de la lluvia pendiente debe ir **fundido en la entrada de lluvia del núcleo del agua**, no como despacho aparte. Hay que medir eso para el criterio 3 (estimado 3–5 %).
- **D4, nivel:** con n = 4, la recarga bajo una lámina queda un 8–9 % baja en grava (3 % con n = 16). Va unida al punto de D5.
- **Criterio 2:** dice «a 50x con la cola real». Hay que añadir que depende de R. **Hallazgo para ADR-0001/0002 (fuera de ADR-0013):** con el render en el dispositivo principal, R = 3 no da 50x ni sin humedad. Con R = 8 sí. Lo debe revisar la principal: ¿se sube R (8 pasos son 8 min de mundo, en `data/`) o se mira el banco del spike 9? **[PREGUNTA]**
- **A2:** se descarta por medida. Pierde tiempo real (C1 no cumple) y casi agota el presupuesto (8,7 de 10 ms).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada] Piso del invariante: 5 mm (el de SP-7).
- [PREGUNTA: aplicada la recomendada] Tolerancia de C1: un fotograma por día de juego.
- [PREGUNTA: aplicada la recomendada] Tiempo máximo: una sesión.
- [PREGUNTA] Hardware objetivo (R-04).
- [PREGUNTA: aplicada la recomendada] R_h se mantiene en 20 pasos.
- [PREGUNTA: aplicada la recomendada] Spike corto sobre el error de n = 4 con D4: causa del crecimiento con n y E_libre dentro del cubo.
- R de ADR-0001/0002 con el render en el dispositivo principal (antes `[PREGUNTA]`): **decidido por el usuario el 2026-12-01, R = 8** (ADR-0001, nota del 2026-12-01; fila W10).

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Adoptado por el usuario al decidir ADR-0013 (2026-12-01). Historias de `production/stories/hidrologia/` salvo que se diga otra cosa. Los dos «criterios de validación pendientes» de ADR-0013 (W11, W12) van al bloque «Pendiente» de la épica de hidrología (abierta), filas HP2 y HP3; el spike corto propuesto aquí no se hizo y 037 solo acota el error (CA-28c).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| W1 | Núcleo de humedad entero en la GPU, idéntico bit a bit a la gemela | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D1 | hidrologia | 020 (gemela), 039a, 039b, 039c (Lista) | A |
| W2 | Calendario A1 con R_h = 20 pasos; coste 0,9–1,5 ms por subpaso | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D2 | hidrologia | 022 | A |
| W3 | Calendario A2 | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D2 | — | ninguna | D (motivo: descartado por medida: pierde tiempo real y picos de 8,7 ms) |
| W4 | Dos tablas Q16 φ y ψ en lugar de e^−x | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D5 (línea 146) | hidrologia | 019 | A |
| W5 | n = 4 subpasos por día natural; se quita la salida n ≈ 16 | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D5 (línea 149) | hidrologia | 020, 022 | A |
| W6 | Error de la evaporación libre con 10 y 15 días por estación: excepción documentada | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D5 (línea 150) | hidrologia | 037 (CA-28c, Lista) | A |
| W7 | Vertido de la lluvia pendiente fundido en la entrada de lluvia del agua, no como despacho aparte | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D4 (línea 140) | hidrologia | 018, 032b (Lista) | A |
| W8 | Descarga del acuífero repartida en cada paso del día siguiente (D6) | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D6 (línea 155) | hidrologia | 023 | A |
| W9 | La foto de H nunca se lee de forma bloqueante | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D8 (línea 164) | hidrologia | 034a, 034b, 039b (Lista) | A |
| W10 | R de 3 a 8 pasos (hallazgo para ADR-0001) | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-01; `data/water/core/core.jsonc` (`read_delay_steps`) | hidrologia | 001 | A |
| W11 | Recarga bajo lámina sobre grava con n = 4 un 8–9 % baja (arena −4 %, limo −1 %): riesgo aceptado, criterio de validación pendiente | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D4 «Riesgo aceptado» (línea 141) | hidrologia | ninguna todavía (fila HP2 del bloque «Pendiente») | B (epica aplazada: hidrologia — épica abierta, fila pendiente HP2) |
| W12 | Confirmar la causa del error de la evaporación libre con n = 4 (redondeo en múltiplos de 4.096 f) y medirla integrada dentro del cubo (D12) | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D5 «Pendiente, no bloquea» (línea 150) | hidrologia | ninguna todavía (fila HP3 del bloque «Pendiente») | B (epica aplazada: hidrologia — épica abierta, fila pendiente HP3) |
