---
titulo: Spike SP-7 — humedad del suelo y acuífero, ¿en la GPU junto al agua o en CPU?
sistema: transversal
estado: borrador
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/agua/hidrologia/pruebas.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/30-investigacion/sintesis-agua.md]
origen: SP-7 de vision-general (decisión 8); sesión en paralelo spike-humedad, sin usuario delante
resultado: "parcial; la GPU es 8,7 veces más barata que la CPU (2,1 frente a 18 ms por subpaso a 4 km) e igual bit a bit a su gemela entera, pero un día de juego cuesta 52 ms de GPU con los 25 subpasos que pide P8 y no cabe en R = 3 a 50x; la CPU densa (450 ms) no cabe en el cierre del día; la dispersa no ahorra (100 % de trozos activos); P8: cubo exponencial + lateral explícita con 4 subpasos por día natural, F5 exacta"
---

# Spike SP-7: humedad del suelo y acuífero

## Pregunta
¿Puede el paso diario de hidrología (F2 infiltración, F3 cubo, F4 evaporación, F5 acuífero, F7 humedad lateral) correr **en la GPU junto al agua** (A) o **en CPU** (B densa, C dispersa) en un mapa de 4 km con celda de 2 m (4·10⁶ celdas), con un coste por día de juego que quepa en los presupuestos aprobados, una lectura de vuelta que llegue a suelo y vegetación en la fase 3 sin esperas, y una gemela en CPU equivalente?

Dos preguntas acopladas (mismo prototipo):
- **P8 de ADR-0002:** ¿cuántos subpasos fijos por día natural hacen falta para que cada tasa lenta (E, T, P, D, lateral) cumpla el invariante de la regla 17 (CA-28) con `dias_por_estacion` = 10, 15 y 90?, ¿y vale la solución exacta en F5?
- **P11 de ADR-0002 (solo datos):** ¿la gemela del agua y el núcleo de humedad dan el mismo hash con distintas extensiones de la CPU (AVX-512, AVX2, solo SSE) y compilación por niveles, como sustituto de «otro equipo»?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-017 | Humedad del suelo y acuífero: la opción más optimizada, previsiblemente en la GPU junto al agua, con gemela en CPU y lectura de suelo y vegetación en la fase 3 | hidrología, Pendiente; ADR-0001 pregunta 9 |
| TR-agua-009 | Presupuesto de coste por tick del agua, la humedad y el acuífero (parte de humedad y acuífero) | hidrología, Pendiente |
| TR-suelo-007 | Coste de la actualización diaria de todo el mapa con capa fértil; activación dispersa coherente con hidrología | suelo, Pendiente |
| TR-tiempo-005 / TR-suelo-002 | Tasas de varios días naturales en un paso diario (P8) | ADR-0002 D5 |

## Decisiones que alimenta
ADR-0013 «Humedad del suelo y acuífero» (no se escribe aquí). P8 y P11 de ADR-0002 (criterios de validación).

## Restricciones
- `src/Simulation` sin Godot; la GPU solo en `src/WaterGpu` detrás de `IWaterSolver` (ADR-0001 D13, A1). Balance en `data/`.
- ADR-0001: celda de 2 m, agua en enteros de 0,1 L con balance 0, lectura asíncrona con R = 3, presupuesto de agua por fotograma de **10 ms** al repartir (D14), gemela obligatoria (D10), solo despacho directo.
- ADR-0002: paso de 60 s; cierre del día en la fase 3 con particiones fijas (D6), **≤ 50 ms con 10⁵ plantas** para todo el cierre; paso diario diferido (C3) en p + R; el agua en el hilo principal por cola.
- ADR-0004: lo que se conserva (el agua del suelo y del acuífero es agua) es entero en 0,1 L; reales en `double` con `DetMath`; `float` y `System.Numerics.Vector` prohibidos en `Simulation`.
- ADR-0008: trozos de 16×16; las capas de humedad tienen sitio reservado y las posee su sistema.
- Determinismo: mismo hash en la misma máquina; entre GPU y gemela, tolerancia (ADR-0001 D11) salvo que la aritmética sea entera.
- **Una sola máquina x64:** portátil i7-13700HX (16 núcleos, 24 hilos), 32 GB, RTX 4070 Laptop (driver 581.57, 8 GB), Windows 11 10.0.26300; .NET SDK 8.0.428 (consola, `Release`); Godot 4.7.2 mono con ventana (driver real) para la GPU. Hardware objetivo: [PREGUNTA] (R-04).
- Base de spikes copiada: **v1.1** (`BASE-VERSION.txt`), partes banco y godot.

## Hallazgo previo al diseño (análisis propio, se comprueba al medir)
El paso diario **lee y escribe la lámina**: F2 quita agua de la lámina, F4 (E_libre) la evapora, F7 cede la lámina de una celda con agua a su vecina y F5 descarga en las celdas del cauce. En CPU (B y C) la lámina por celda solo existe tras leerla de la GPU (llega en p + R) y lo que el paso diario quita o pone vuelve a la GPU como `CellDeltas` del paso siguiente, cuando el agua ya se ha movido R + 1 pasos: el núcleo recorta lo que no haya (ADR-0001 pregunta 5), y si recorta, **el suelo habría recibido agua que la lámina no perdió**. B y C necesitan devolver el recorte por celda. En A el núcleo diario corre en la cola de la GPU justo tras los subpasos del paso p, sobre la lámina exacta, sin recortes. La nota C3 de hidrología dice que «los pasos 1 a 6 no se difieren»: con la GPU, ninguna opción puede leer la lámina de p en la fase 3 de p. → Pregunta nueva.

## Opciones
### A. GPU junto al agua (dirección del usuario)
Núcleo diario entero (0,1 L, fracciones en punto fijo Q16) en compute shaders del mismo `RenderingDevice`, encolado por la simulación como una petición más de la cola del agua tras el paso p. La humedad W vive en la GPU junto a la lámina; el acuífero (unos pocos tramos) en CPU con la solución exacta, alimentado por sumas de percolación por trozo leídas de vuelta. Suelo y vegetación leen H (o W) leída de vuelta en p + R. La gemela es la misma aritmética entera en C#. Origen: dirección del usuario + análisis propio. Ganaría si el día cabe en el presupuesto de 10 ms (o se reparte) y la gemela es igual bit a bit. Se descarta si la lectura de vuelta diaria o el núcleo no caben.

### B. CPU densa en el hilo de simulación
El mismo núcleo entero en C#, en el cierre del día (diferido a p + R porque necesita la lámina de p), con particiones fijas por bandas de trozos (ADR-0002 D6). Pide cada día la lámina completa (16 MB) y devuelve por celda infiltración, evaporación libre, lateral desde la lámina y descarga como `CellDeltas` (con devolución del recorte). Origen: análisis propio. Ganaría si cabe en el cierre del día con pocos hilos. Se descarta si su coste se come el cierre (≤ 50 ms en total).

### C. CPU dispersa
B solo en los trozos activos (con lámina, con cambio de W o con plantas). Origen: TR-suelo-007, catálogo («la activación dispersa no ahorra si la escorrentía es de parches»). Ganaría si la fracción activa es pequeña. Se descarta si tras las tormentas casi todo el mapa cambia cada día.

### No medidas (descartadas por análisis)
- **D. Mixta** (lo que toca la lámina en GPU y el cubo en CPU): F2 necesita el hueco del cubo y el cubo la infiltración; obliga a dos viajes por día y suma los costes de A y B.
- **Paso explícito de un día de juego** (sin subpasos): la propia especificación muestra que rompe CA-28 y CA-10c (F3, F5 y F7); se mide solo como fila de referencia (n = 1 por día de juego) en M1.

### Método de integración (P8), para las tres
- **E-n:** subpasos fijos, N = ⌈n × `factor_calendario`⌉ por día de juego (n por día natural, n ∈ {1, 2, 4, 8}), en la aritmética entera de A/B.
- **F5 exacto:** V ← V·e^(−k·t) + ΣP/k·(1 − e^(−k·t)) por tramo, en `double`.
- Fuera de F5 no hay forma cerrada práctica (topes con `min`, capacidad de campo, vecinos).

### Formulación paralela de F7 (necesaria en A y para particiones en B)
La especificación descuenta pareja a pareja «en el orden fijo de celdas», secuencial. Se mide una variante por recolección: cada cara calcula q con el estado del inicio del subpaso y lo limita a un cuarto del agua cedible de a y a un cuarto del hueco de b; ambas celdas calculan el mismo entero, así que el balance es 0 y el resultado no depende del orden ni de los hilos. Cambia la semántica de «descontar pareja a pareja» (→ pregunta nueva para hidrología; la especificación ya deja «vecinos y orden» al ADR).

## Métricas y criterios (fijados el 2026-12-01, antes de medir)
Lista cerrada; como mucho 3 pasadas por medida; mediana y máximo.

| # | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| M1 | Error del total de una estación por proceso (E, T, P, D, lateral) frente a la referencia convergida | fracción | `Banco.dll p8` (doble y entero) | cubo de grava, arena, limo y arcilla; con y sin vegetación; verano y primavera; acuífero k = 0,01 y 0,05; tira lateral junto a agua permanente; `dias_por_estacion` 10, 15, 90; n = 1, 2, 4, 8 | ≤ 0,02 × máx(\|ref\|, piso) | regla 17 / CA-28; `tolerancia_balance_frac` = 0,02 (hipótesis de tiempo). Piso: **[PREGUNTA: aplicada la recomendada, 5 mm por celda y estación, el del CA-40 de tiempo]** |
| M1b | Orden del pilar 1 (CA-10c): percolación anual con cobertura 1 ≥ con cobertura 0 | sí/no | `p8` | mismos casos | Se cumple en todos | CA-10c |
| M2 | Coste del núcleo diario en CPU denso | ms por día de juego | `Banco.dll cpu` | 4 km (2000×2000), N del n elegido en M1 con `dias_por_estacion` 10 y 15; 1, 8 y 16 hilos | Dato; referencia: el cierre del día entero ≤ 50 ms | ADR-0002 (el reparto del cierre entre sistemas no está aprobado: [PREGUNTA]) |
| M3 | Coste del núcleo diario en la GPU | ms de GPU por día de juego | Godot `bench=gpu` | 4 km, mismos N | Cabe en un fotograma de 10 ms de agua o se reparte en ≤ R = 3 fotogramas sin esperas | ADR-0001 D14 y D5 |
| M4 | Lectura de vuelta | ms (y fotogramas hasta llegar) | Godot `bench=gpu`: H en `uint16` (8 MB), W en `int32` (16 MB) y sumas por trozo (61 KB) asíncronas; subida de `CellDeltas` por celda (B) | 4 km | Llega en ≤ R fotogramas sin bloquear | ADR-0001 D5 |
| M5 | Equivalencia GPU–gemela | hash | mismo estado inicial y 1 día de juego en Godot y en la consola | 4 km | **Hash idéntico** (aritmética entera); si no, tolerancia de ADR-0001 | ADR-0001 D11 y criterios |
| M6 | Determinismo del núcleo y de la gemela del agua (P11, datos) | hash | `Banco.dll cpu` y la gemela del agua copiada, con 1/8/16 hilos y con `DOTNET_EnableAVX512F=0`, `DOTNET_EnableAVX2=0`, `DOTNET_EnableAVX=0`, `DOTNET_TieredCompilation=0` | 4 km (núcleo), 1 km (agua) | Mismo hash en todas | ADR-0002 P11 (un solo equipo: sustituto parcial, dicho) |
| M7 | Fracción de trozos activos por día | % de trozos | `Banco.dll anio` | 1 km (500×500), un año con tormentas de clima y sustratos por parches | C vale la pena si la mediana < 25 % **[PREGUNTA: aplicada la recomendada]** | análisis propio |
| M8 | Balance | unidades de 0,1 L | todas las ejecuciones | — | Exactamente 0 | ADR-0001 D4 |

Cambios posteriores a los criterios: ninguno en métricas ni umbrales. Dos añadidos tras la primera pasada de M1 (2026-12-01), anotados porque cambian lo medido, no lo que cuenta como «sirve»:
- **Unidad del agua del suelo.** Con W en 0,1 L, los flujos pequeños de cada subpaso se truncaban a 0 y el error *crecía* con n (`resultados/2026-12-01-p8-u.txt`, núcleo v1 en `resultados/Nucleo-v1-unidad-u.cs.txt`). Se pasó W a una unidad fina f = 0,1 L / 65 536; la lámina sigue en 0,1 L y lo que pasa entre las dos va en 0,1 L enteros.
- **Método E-exp** (cubo resuelto de forma exponencial en cada subpaso, coeficientes fijos al inicio del subpaso; F7 sigue explícita), añadido porque E-n necesitaba n ≈ 12–16. Se midió solo en `double`.
- La medida lateral de M1 se aisló (la celda de agua fuente sin percolación ni infiltración) tras ver que dependía de `dias_por_estacion` por otra causa (hallazgo 4).

## Plan
- Se construye: `sim/` (consola .NET 8, sin Godot): núcleo diario entero (gemela), referencia en `double`, experimentos `p8`, `cpu`, `anio`; copia de la gemela del agua (`IntWater`) para M6. `godot/`: los mismos núcleos en GLSL con `RenderingDevice` local; comparte con `sim/` el código del estado inicial. La lectura asíncrona en el dispositivo principal no se construyó (se cita el spike 4).
- Se corta: render, interfaz, tramos reales de acuífero (tramos sintéticos por bandas), tope del hueco del acuífero en P (se informa), muros y escalones en F7, cobertura de la orilla (entra como dato por celda), terreno real (campo sintético con semilla), suelo y vegetación (solo se mide que reciben H).
- Orden: M1 (puede cambiar N y descartar el paso explícito) → M2/M6/M7 → M3/M4/M5.
- Tiempo máximo: una sesión **[PREGUNTA: aplicada la recomendada, sin usuario]**. Si la GPU no corre sin usuario, se estima con los spikes del agua y se dice.
- Código: `prototypes/spike-humedad-acuifero/` · Salidas: `prototypes/spike-humedad-acuifero/resultados/`.

## Registro de ejecución
Máquina de todas las filas: la de Restricciones. Consola con afinidad 0xFFFF (16 hilos lógicos, como los spikes del agua) salvo P8 (un hilo). Comandos desde `prototypes/spike-humedad-acuifero/`.

| Fecha | Commit del código | Comando | Resultado (`resultados/`) |
|---|---|---|---|
| 2026-12-01 | 80f16f2 + núcleo v1 | `dotnet sim/bin/Release/net8.0/Banco.dll p8` (W en 0,1 L) | `2026-12-01-p8-u.txt`: el error crece con n (truncado) |
| 2026-12-01 | 94a3604 | `p8` (W en unidad fina; la fuente lateral percola) | `2026-12-01-p8-fina-fuente-percola.txt` (hallazgo 4) |
| 2026-12-01 | e451f8c | `p8` (fuente aislada; E-n y E-exp) | `2026-12-01-p8.txt` |
| 2026-12-01 | 80656d5 | `pwsh scripts/medir-cpu.ps1` (M2, M6, M7, M8) | `2026-12-01-cpu-4km.txt`, `2026-12-01-hash-humedad-*.txt`, `2026-12-01-hash-agua-*.txt`, `2026-12-01-anio.txt` |
| 2026-12-01 | b025d19 | `pwsh scripts/medir-gpu.ps1` (Godot 4.7.2 con ventana, .NET 10 dentro de Godot; M3, M4, M5) | `2026-12-01-gpu-4km.txt` |

## Resultados
4 km = 2000 × 2000 celdas de 2 m. «N» = subpasos por día de juego; con `dias_por_estacion` = 15, N = 7 es n = 1 por día natural y N = 25 es n = 4; N = 37 es n = 4 con 10 días. **M** = medido, **E** = estimado.

| Métrica | Escala | A (GPU) | B (CPU densa) | C (CPU dispersa) | Criterio |
|---|---|---|---|---|---|
| M1, método E-n (subpasos explícitos) | casos de CA-28; 10, 15 y 90 días | peor error 0,20 / 0,11 / 0,062 / 0,029 con n = 1 / 2 / 4 / 8 (P de grava y arena en verano); ≈ 0,23/n → n ≈ 12–16 (**E**) | igual (mismo núcleo) | igual | ≤ 0,02 → **no cumple hasta n = 8** |
| M1, método E-exp (`double`) | ídem | peor error 0,050 / 0,027 / **0,014** con n = 1 / 2 / 4 (lo fija F7 en grava; el cubo solo: 0,040 / 0,024 / < 0,02) | igual | igual | **cumple con n = 4** con 10, 15 y 90 días |
| M1, F5 | k = 0,01 y 0,05; 10, 15 y 90 días | exacta: error < 1e-6; explícita de un paso por día de juego: ≤ 0,0057; con n ≥ 1: ≤ 0,0006 (el acuífero va en CPU en todas las opciones) | | | cumple (exacta y explícita) |
| M1, un paso explícito por día de juego | ídem | error 1,0 con 10 y 15 días (la grava pierde toda la percolación) | | | no cumple |
| M1b CA-10c | año, 4 sustratos | se cumple con todos los métodos, n y `dias_por_estacion` | | | cumple |
| M2 coste del día en CPU | 4 km | — | 18,0 ms por subpaso con 8 y 16 hilos (86–99 ms con 1): **131 / 451 / 636 ms** por día con N = 7 / 25 / 37 (**M**) | sin ahorro (M7) | dato; el cierre entero ≤ 50 ms → **B no cabe** |
| M3 coste del día en GPU | 4 km, `RenderingDevice` local, sin render | 2,06 ms por subpaso: **16,4 / 51,6 / 61,8 ms** por día con N = 7 / 25 / 37 (Submit + Sync, cota superior) (**M**) | | | ≤ 10 ms por fotograma en ≤ 3 fotogramas → **no cumple con N = 25** (52 ms ≈ 6 fotogramas enteros de agua, ~9 con el pico del agua a la vez) |
| M4 lectura de vuelta (bloqueante, dispositivo local) | 4 km | H en `uint16` (8 MB): 3,4 ms; W (16 MB): 6,6 ms; sumas por trozo (61 KB): 0,07 ms (**M**). Asíncrona en el dispositivo principal: NO MEDIDO aquí; el spike 4 trajo 16 MB en 1 fotograma | lámina completa (16 MB): 6,6 ms + subida de `CellDeltas` por celda: 32 MB en 12,9 ms (16 MB: 5,7 ms) (**M**) | como B | llega en ≤ R sin bloquear → A: sí con lectura asíncrona (por el spike 4, **E**) |
| M5 equivalencia GPU–gemela | 4 km, día de tormenta de 10 mm en todo el mapa | **hash idéntico** con N = 7, 25 y 37; 0 celdas distintas; sumas por trozo iguales (**M**). La gemela dentro de Godot (.NET 10) y en la consola (.NET 8) da el mismo hash | — | — | cumple (más que la tolerancia de ADR-0001) |
| M6 determinismo | 4 km y 1 km | núcleo de humedad: mismo hash con 1, 8 y 16 hilos, con AVX-512, AVX2 o AVX desactivados, sin compilación por niveles y sin ReadyToRun ni PGO; gemela del agua (`intlag`, 1 km, 60 pasos): mismo hash en las 6 variantes y con 1, 8 y 16 hilos (**M**) | | | cumple en esta máquina |
| M7 trozos activos por día | 1 km, un año, n = 4 | — | — | mediana **100 %**, mínimo 87,5 % (verano: la roca se seca); el 99,9 % de las celdas tiene agua a fin de año (**M**) | < 25 % → **C no vale la pena** |
| M8 balance | todas las ejecuciones | 0 exacto | 0 exacto | — | cumple |

NO MEDIDO:
- E-exp en aritmética entera y en GPU (solo `double`): hace falta e^−x entera (tabla Q16) y repetir M1 y M5 con ella. Coste por subpaso estimado parecido al de E-n (**E**: una consulta de tabla y una división más por celda).
- Lectura asíncrona y coste con el render del juego a la vez en el dispositivo principal (se midió el local aislado, como en el spike 3).
- B completa (devolución del recorte por celda) y la mixta D: B se descarta antes por coste.
- Tope del hueco del acuífero sobre P, muros y escalones en F7, tramos reales, terreno del generador, 8 km.
- Determinismo entre equipos y entre fabricantes de GPU (una sola máquina x64; las variantes de ISA son un sustituto parcial: no cambian la biblioteca matemática del sistema ni el fabricante de la CPU).
- Empaquetado de las capas estáticas (sustrato como índice): el núcleo está limitado por memoria en CPU (8 y 16 hilos dan lo mismo) y en GPU (~200 GB/s efectivos); bajar los ~100 bytes por celda y subpaso podría reducir el coste hasta ~2 veces (**E**).

### Hallazgos
1. **La GPU es la opción más barata y puede ser exacta.** Con aritmética entera (lámina en 0,1 L, agua del suelo en unidad fina, fracciones Q16, productos con `umulExtended`) la GPU da el mismo hash que la gemela: la humedad no necesita tolerancia, a diferencia del agua superficial (ADR-0001 D11).
2. **El agua del suelo necesita una unidad más fina que 0,1 L.** Con 0,1 L por celda de 2 m (0,025 mm), la transpiración de invierno y otros flujos de cada subpaso se truncan a 0 y el error crece con los subpasos (0,25 → 1,0). Con f = 0,1 L / 65 536 (900 mm caben en 32 bits) converge. Lo que entra o sale de la lámina va en 0,1 L enteros; la evaporación libre lleva un resto por celda, y la percolación se mueve en múltiplos de 1/16 de 0,1 L para que la suma por trozo quepa en 32 bits. Es una unidad mínima nueva (ADR-0004 D1 permite declararla).
3. **P8: los subpasos explícitos solos son caros.** La percolación de grava y arena (constante de tiempo de ~1 día natural) pide n ≈ 12–16 por día natural (≈ 75–100 subpasos por día de juego con 15 días). Resolver el cubo de forma exponencial en cada subpaso lo baja a **n = 4** (N = ⌈4 k⌉: 25 con 15 días, 37 con 10, 5 con 90); lo que queda lo pone F7 en grava. F5 tiene solución exacta (error nulo), y con los valores por defecto incluso el paso explícito cumple.
4. **Bajo una lámina permanente, la regla rompe el invariante por sí misma.** Con agua encima, la celda percola de forma continua (P es una tasa, × k), pero solo se recarga con F2, un evento diario sin escalar: la recarga bajo cauces y charcas cambia con `dias_por_estacion` (en la prueba, lo que cedía la fuente pasaba de 690 a 1646 mm por estación entre 10 y 90 días). No depende del método ni de la opción: es de la especificación de hidrología.
5. **La dispersión no ahorra:** tras las tormentas casi todo el mapa cambia cada día (la evaporación y la transpiración no paran del todo). TR-suelo-007 no gana nada con activación dispersa en este régimen.
6. **El día no cabe en R = 3 a 50x.** A 1x un paso dura 25 fotogramas y a 5x, 5: el día de humedad (52 ms) llega de sobra en R = 3 pasos. A 50x (2 pasos por fotograma) R = 3 son 1,5 fotogramas. Hace falta un retardo propio para la lectura de H, o perder tiempo real en el cierre del día a 50x (como la tormenta en ADR-0001 D6).
7. **P11 (datos):** la gemela del agua prototipada da el mismo hash con todas las variantes de CPU probadas, pero usa `float` y `MathF.Cbrt` (biblioteca del sistema), que ADR-0004 prohíbe en `Simulation`. La que hay que medir entre equipos es la gemela reescrita con `double` y `DetMath`; el núcleo de humedad, entero, no tiene ese riesgo.
8. **F7 en paralelo:** la forma por recolección, con un cuarto del agua cedible y del hueco, da balance 0, el mismo resultado con cualquier número de hilos y en la GPU, y converge a la misma referencia; cambia la semántica de «descontar pareja a pareja en el orden fijo de celdas».

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| La GPU junto al agua es la opción más optimizada (dirección del usuario) | CONFIRMADA en coste | 2,06 frente a 18,0 ms por subpaso (8,7×); C no ahorra |
| B y C necesitan devolver el recorte por celda | NO PROBADA | B no se construyó entera; se descarta antes por coste |
| Fuera de F5 no hay forma cerrada práctica | REFUTADA | E-exp por subpaso cumple CA-28 con n = 4 (`double`) |
| Un paso explícito por día de juego rompe CA-28 y CA-10c | CONFIRMADA para CA-28 (error 1,0); REFUTADA para CA-10c | CA-10c se cumple con todos los métodos medidos |
| La activación dispersa no ahorra | CONFIRMADA | mediana de trozos activos 100 % |
| Con aritmética entera, GPU y gemela son iguales bit a bit | CONFIRMADA | hash idéntico con N = 7, 25 y 37 a 4 km |

## Conclusión
Resultado: **PARCIAL.** Los datos separan las opciones de lugar (A frente a B y C), pero A no cumple M3 tal como se fijó (cabe a 1x y 5x, no a 50x con R = 3), E-exp solo se midió en `double`, y la lectura asíncrona con el render a la vez no se midió.

Recomendación (la decisión es del usuario), en el orden de los datos:
1. **A — GPU junto al agua, con retardo propio para H.** El núcleo diario entero corre en la cola del agua tras el último paso del día, sobre la lámina exacta; la gemela es la misma aritmética en C#. El acuífero (pocos tramos) va en CPU con F5 exacta y las sumas de percolación por trozo (61 KB). Suelo, vegetación y cultivos leen H en un paso diferido p + R_h, con R_h en `data/` y elegido para 50x (≈ 20 pasos con el coste medido; menos si el empaquetado lo baja). Coste: 52 ms de GPU por día repartidos en fotogramas, unas pocas capas de 16 MB más en la GPU a 4 km (el prototipo usa 20; con el sustrato como índice, ~6–8, **E**), y la lectura de H (8 MB) una vez al día. Riesgo: los sistemas diarios leen la humedad con retardo (C3 ampliado).
2. **A′ — GPU con R_h = R = 3:** como A, pero a 50x el cierre del día pierde tiempo real mientras se reparte el núcleo (como la tormenta en ADR-0001 D6). No toca ADR-0002, a cambio de un tirón diario a velocidad alta.
3. **B — CPU densa:** 450 ms por día con 16 hilos, 9 veces el cierre entero (50 ms). Solo cabría repartida a lo largo del día, lo que cambia la regla de F0 (paso diario) y exige además leer la lámina entera y subir 32 MB de cambios por día.
4. **C — CPU dispersa:** sin ahorro medible en este régimen; descartada por los datos.

Integración (P8 de ADR-0002), con cualquier opción: **cubo exponencial por subpaso + F7 explícita, n = 4 subpasos por día natural (N = ⌈4 k⌉ por día de juego, en `data/`), F5 exacta.** Alternativa: solo subpasos explícitos con n ≈ 16 (unas 4 veces el coste).

## ADR propuesto
- **Título:** ADR-0013 — Humedad del suelo y acuífero: núcleo diario entero en la GPU junto al agua, con gemela y lectura diferida.
- **Ubicación:** `docs/40-decisiones/` (transversal: agua, suelo, vegetación).
- **TR:** TR-agua-017, TR-agua-009 (humedad y acuífero), TR-suelo-007; cierra P8 de ADR-0002 y aporta datos a P11.
- **Alternativas que llevar:** A (retardo propio R_h), A′ (R_h = R y pérdida de tiempo real a 50x), B (CPU densa repartida en el día), C (dispersa, descartada con datos); E-exp + F7 explícita con n = 4 frente a E-n con n ≈ 16; unidad fina del agua del suelo; F7 por recolección.
- **Toca a:** ADR-0001 (`IWaterSolver` recibe la petición del día y entrega H y las sumas por trozo), ADR-0002 (D5: pasos diarios que leen H diferidos; P8), ADR-0004 (unidad mínima nueva), ADR-0008 (capas de humedad: W en unidad fina y resto de la evaporación libre), ADR-0010 (publicación de H con su número de paso).

## Revisión
Sin subagentes (regla de ahorro de la sesión). `technical-director` existe y conviene que revise esta ficha antes de redactar el ADR. Autorrevisión:
- **¿La medición es justa?** Mismo campo, semilla y núcleo en CPU y GPU (el mismo archivo C# compilado en los dos lados). La GPU se midió aislada (dispositivo local, sin render), como en los spikes 3 y 9, y Submit + Sync es una cota superior. CPU y GPU recibieron el mismo esfuerzo (ninguna empaquetada). El campo es sintético y el mismo para todas: no sesga el coste (núcleo denso), pero sí podría la fracción activa de M7 (sin agua superficial la escorrentía se quita, lo que tiende a *reducir* la actividad, a favor de C). E-exp se midió en `double`, no en la aritmética que iría a la GPU.
- **¿La conclusión se sigue de los datos?** Sí para el orden A > B > C y para «la GPU puede ser exacta». La recomendación de R_h sale de una cuenta con lo medido (52 ms frente a 10 ms por fotograma), no de una medida a 50x con el render. P8 queda con una recomendada medida en `double`.

## Preguntas nuevas
1. [PREGUNTA] Nota C3 de hidrología: «los pasos 1 a 6 no se difieren» no se puede cumplir con el agua en la GPU (la lámina del paso p llega en p + R). Con A, el núcleo corre sobre la lámina de p en la GPU, pero H llega en p + R_h: suelo, vegetación y cultivos pasan a ser diarios diferidos o leen la H del día anterior. ¿Cuál?
2. [PREGUNTA] Hallazgo 4: bajo una lámina permanente, la infiltración (evento diario) no repone la percolación (tasa). ¿Infiltración bajo agua como tasa (× k), o percolación limitada a lo infiltrado ese día? Es de hidrología (`/propagate-design-change`).
3. [PREGUNTA] F7 por recolección con límites de un cuarto (cambia «pareja a pareja en el orden fijo de celdas»). ¿Se acepta? La especificación deja «vecinos y orden» al ADR.
4. [PREGUNTA] Valor de R_h, y si a 50x se acepta perder tiempo real en el cierre del día (A′).
5. [PREGUNTA] Unidad fina del agua del suelo (0,1 L / 65 536) como unidad mínima nueva de ADR-0004, y la evaporación libre con resto por celda.
6. [PREGUNTA] Tope del hueco del acuífero sobre P (F3) en paralelo: sin medir. Propuesta a estudiar: un factor por tramo con el hueco del inicio del día.
7. [PREGUNTA] P11: la gemela del agua reescrita (`double` + `DetMath`, sin `MathF.Cbrt`) debe medirse en otro equipo; esta máquina solo da el dato de las variantes de ISA.
8. [PREGUNTA] E-exp en aritmética entera (tabla de e^−x): repetir M1 y M5 antes de cerrar P8 del todo.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada] Piso del invariante: 5 mm por celda y estación (M1).
- [PREGUNTA: aplicada la recomendada] Umbral de interés de C: mediana de trozos activos < 25 % (M7).
- [PREGUNTA: aplicada la recomendada] Tiempo máximo: una sesión.
- [PREGUNTA] Reparto del presupuesto del cierre del día (50 ms) entre sistemas.
- [PREGUNTA] Hardware objetivo (R-04).
- Las ocho de «Preguntas nuevas».
