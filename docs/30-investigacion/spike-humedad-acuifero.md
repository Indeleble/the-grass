---
titulo: Spike SP-7 — humedad del suelo y acuífero, ¿en la GPU junto al agua o en CPU?
sistema: transversal
estado: borrador
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/agua/hidrologia/pruebas.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/30-investigacion/sintesis-agua.md]
origen: SP-7 de vision-general (decisión 8); sesión en paralelo spike-humedad, sin usuario delante
resultado: pendiente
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

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: `sim/` (consola .NET 8, sin Godot): núcleo diario entero (gemela), referencia en `double`, experimentos `p8`, `cpu`, `anio`; copia de la gemela del agua (`IntWater`) para M6. `godot/`: los mismos núcleos en GLSL con `RenderingDevice` local y lectura asíncrona; comparte con `sim/` el código del estado inicial.
- Se corta: render, interfaz, tramos reales de acuífero (tramos sintéticos por bandas), tope del hueco del acuífero en P (se informa), muros y escalones en F7, cobertura de la orilla (entra como dato por celda), terreno real (campo sintético con semilla), suelo y vegetación (solo se mide que reciben H).
- Orden: M1 (puede cambiar N y descartar el paso explícito) → M2/M6/M7 → M3/M4/M5.
- Tiempo máximo: una sesión **[PREGUNTA: aplicada la recomendada, sin usuario]**. Si la GPU no corre sin usuario, se estima con los spikes del agua y se dice.
- Código: `prototypes/spike-humedad-acuifero/` · Salidas: `prototypes/spike-humedad-acuifero/resultados/`.

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|

## Resultados
Pendiente.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada] Piso del invariante: 5 mm por celda y estación (M1).
- [PREGUNTA: aplicada la recomendada] Umbral de interés de C: mediana de trozos activos < 25 % (M7).
- [PREGUNTA: aplicada la recomendada] Tiempo máximo: una sesión.
- [PREGUNTA] Reparto del presupuesto del cierre del día (50 ms) entre sistemas.
