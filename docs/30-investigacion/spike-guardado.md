---
titulo: Spike — Guardado (mini), SP-9
sistema: transversal
estado: borrador
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0009-generacion-del-mapa.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/30-investigacion/spike-generacion-b.md]
origen: nuevo (SP-9 de vision-general.md)
resultado: respondida (T-B con F y Deflate rápido; G-2 en segundo plano; determinismo igual en todos los casos)
---

# Spike: Guardado (mini), SP-9

## Pregunta
¿Cuánto ocupan y cuánto tardan en guardarse y cargarse una partida de 4 km y una de 8 km (500 colonos ×2, 10⁶–10⁷ plantas, agua y humedad en todo el mapa) y qué parte del terreno conviene guardar como diferencias por trozo frente a una instantánea completa, sin romper el hash de ADR-0002 al guardar, cargar y seguir?

Partes: (1) tamaño y tiempo de guardar y cargar, instantánea frente a semilla + trozos; (2) compresión con la BCL; (3) guardado en segundo plano (copia en frontera frente a congelar); (4) determinismo de guardar → cargar → seguir.

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-guardado-002 | Guardado en frontera de paso con todo lo que hace falta para el mismo hash al cargar | partida/tiempo, ADR-0001 D13 y D16 |
| TR-guardado-004 | Tamaño a 4 y 8 km (lámina y caudales por cara, suelo, plantas, uso de caminos, fallecidos) y tiempo de guardar y cargar | ADR-0001 D16, ciclo de vida P3, atributos P3 |
| TR-mapa-005 | Guardado del mapa: semilla más ediciones | generación del mapa, ADR-0008 D10 |

## Decisiones que alimenta
ADR-0012 «Guardado y carga» (lo escribe `/architecture-decision`; este spike no lo escribe). En particular: respaldo con estado completo (ADR-0008 D10), formato por trozos o diferencias (vision-general §9), compresión, guardado en segundo plano, archivado de fallecidos (ADR-0006 P7, solo tamaño), registro de órdenes (ADR-0003 P13, solo tamaño).

## Restricciones
- Premisas de CLAUDE.md: C# puro sin Godot (consola .NET 8), sin `DateTime` ni `Random` en el estado (la fecha solo nombra el archivo de resultados), parámetros por argumentos.
- ADRs aprobados que se respetan en el banco:
  - ADR-0002 D11: escritor canónico (enteros little-endian de ancho fijo, colecciones con su número delante, textos como longitud + UTF-8), hash por sistema combinado en orden ordinal de sistema; el guardado reutiliza el escritor. Entran en el hash los R = 8 resúmenes del agua y la lámina pedida pendiente. Hash: xxHash64 propio (implementación del spike, sin paquete).
  - ADR-0003: la cola pendiente y los contadores de secuencia se guardan; el registro de órdenes, con códec a mano por tipo.
  - ADR-0004: cantidades `long`, restos de acumulador racional como estado; agua del suelo en unidad fina f.
  - ADR-0005: ningún estado de azar en el guardado (solo semilla y versión). El banco usa H con clave (`KeyedRandom` de la base) para el estado sintético.
  - ADR-0006: tablas propias en columnas, exportación en orden de id, `siguiente_id` por tabla; contenido por posición ordinal con la lista de IDs de texto delante (P4).
  - ADR-0007: IDs de texto, hash de `data/`, versiones de esquema y mods en la cabecera.
  - ADR-0008: celda de 2 m, `int32` en 0,1 mm, trozos de 16×16, base de la columna inmutable y regenerable; D10 (a) semilla + trozos editados (decidida); la lista de trozos editados se guarda pero no entra en el hash.
  - ADR-0009: regeneración desde el texto normalizado de la semilla; el guardado lleva la semilla normalizada, la versión del generador y el hash del valle.
  - ADR-0010: la publicación no se guarda; su mecanismo de copia es el modelo de la opción «copia en frontera».
  - ADR-0013: `W_f` (uint32) y resto (uint16) por celda; `subpasos_por_dia_natural` en la cabecera.
- Determinismo exigido: mismo hash con y sin guardar/cargar (misma máquina). El agua se simula en CPU (SimCli fuerza `CpuWaterSolver`, ADR-0002 D11).
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · **Máquina de medición (una sola, x64):** Windows 11 Home 10.0.26300, Intel Core i7-13700HX (24 procesadores lógicos), 31,7 GB de RAM, NVIDIA RTX 4070 Laptop (no se usa), SSD interno, .NET SDK 8.0.428. Los tiempos valen para esta máquina.
- Arranque: normal (descripción y especificaciones base aprobadas; los ADR de las restricciones, aprobados).
- Base de spikes: **v1.1** (`prototypes/spike-guardado/BASE-VERSION.txt`, partes: banco). Generador copiado de `spike-generacion-b/sim` (técnica A con cauce b-medio, `tec_cauce_modo=1`, la de ADR-0009), con sus defectos anotados en su ficha; aquí solo se usa para regenerar el valle, no se mide su fidelidad.

## Opciones
### Terreno (parte 1)
- **T-A. Instantánea completa.** Altura actual (`int32`), base de la columna (2 × `byte` + `int32`) y referencia de F3 (`int32`): 14 B por celda (56 MB a 4 km, 224 MB a 8 km). Carga sin generador. Origen: ADR-0008 D10 (b) (40 MB; aquí +16 MB de la referencia de F3, que sin ella seguiría pidiendo el generador). Ganaría como respaldo ante un cambio del generador; se descarta si su tamaño o su tiempo de carga dominan.
- **T-B. Semilla + trozos editados (ADR-0008 D10 a, decidida).** Lista de trozos editados y, de cada uno, la altura completa (16 × 16 `int32`). Carga = regenerar el valle (R1) + sobrescribir trozos. Origen: ADR-0008.
- **T-C. Semilla + diferencias por trozo.** Lo mismo que T-B, pero cada trozo editado guarda `altura − altura generada` (ceros donde no hubo edición). Origen: vision-general §9 (c), análisis propio: comprime mejor. Se descarta si no gana tamaño frente a T-B una vez comprimido.
- Las tres llevan iguales las capas dispersas de la rejilla (pila, subidas, canales) y el resto del estado.
- Regeneración por trozo (R2, 0,33 ms por trozo en SP-1): no se usa para cargar (las capas densas piden todo el mapa; R1 regenera 4 km en ~1,25 s); queda como estimación para 8 km bajo demanda.

### Compresión (parte 2), solo BCL (`System.IO.Compression`, .NET 8, MIT, sin paquete)
- **C0** sin comprimir · **C1** Deflate `Fastest` · **C2** Deflate `Optimal` · **C3** Brotli calidad 1 · **C4** Brotli calidad 5 (ventana 22).
- Filtro previo **F** (análisis propio): en rejillas densas `int32`, diferencia horizontal + separación de los 4 planos de bytes antes de comprimir. Se mide con C1 y C3.
- Bloques de 4 MB comprimidos por separado (permiten hilos y lectura por partes).

### Guardado sin parar la simulación (parte 3)
- **G-1. Congelar:** la simulación espera en la frontera mientras se serializa, comprime y escribe.
- **G-2. Copia en frontera + segundo plano:** en la frontera de paso se copian los arrays del estado a búferes reservados (como la copia por valor de ADR-0010 D4 A); un hilo en segundo plano serializa, comprime y escribe mientras la simulación sigue.
- **G-3. Copia perezosa por trozo** (trozos inmutables compartidos, alternativa de ADR-0010): NO se construye (lista cerrada); se cita.

## Métricas y criterios (fijados el 2026-12-01, antes de medir)
Sin usuario delante: criterios aplicados con la opción recomendada. `[PREGUNTA: aplicada la recomendada — sin presupuesto aprobado de tamaño ni de tiempo de guardado (TR-guardado-004 está en [PREGUNTA]); los valores se informan como dato y se comparan con las referencias de la tabla, que no son umbrales aprobados]`.

Estado sintético (igual para todas las opciones, mismas claves): mapa de 4 y 8 km con el valle de la semilla `valle-1`; 1000 colonos vivos (500 ×2) con ficha completa; 5000 fallecidos; 10⁶ y 10⁷ plantas (28 B por planta en la exportación); 5000 montones, 500 edificios, 2000 puestos, 2000 lotes; registro de órdenes de 20 000 órdenes y cola pendiente de 200 comandos; agua: lámina `int32` y caudales por cara `float32` en todo el mapa (agua en cauce y charcas, 0 fuera), R = 8 resúmenes por trozo y una lámina pendiente; humedad `W_f` `uint32` + resto `uint16` en todas las celdas (con ruido de celda en los bits bajos); suelo (2 × `uint16`), zonas (2 × `uint16`), ocupación (`byte`); 0 %, 5 % y 25 % de trozos editados (manchas contiguas alrededor del inicio, la mitad de las celdas de cada trozo editado).

| Id | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| G1 | Tamaño por sección, sin comprimir y con C0–C4 (y F con C1, C3); tiempo de compresión y descompresión de 1 hilo | MB, MB/s | `secciones` | 4 y 8 km; 10⁶ y 10⁷ plantas; terreno T-A/T-B/T-C con 0/5/25 % | Dato | TR-guardado-004 ([PREGUNTA]) |
| G2 | Guardar de extremo a extremo (serializar, comprimir con 4 hilos, escribir el archivo) | s, MB en disco | `guardar` | 4 y 8 km × 10⁶/10⁷ × 0/5/25 % × T-A/T-B/T-C × C0/C1 | Dato; referencia: un paso a 1x = 0,417 s (día de 600 s / 1440 pasos) | `[PREGUNTA: aplicada la recomendada — sin presupuesto]` |
| G3 | Cargar de extremo a extremo (leer, descomprimir, regenerar el valle si T-B/T-C, comprobar el hash del valle, aplicar trozos, reconstruir índices derivados) | s | `guardar` (mismo comando) | Igual que G2 | Dato; referencia: ≤ 60 s a 4 km (presupuesto de crear partida de TR-mapa-002) | `[PREGUNTA: aplicada la recomendada — análogo a TR-mapa-002]` |
| G4 | Segundo plano: parada de la simulación (G-1 frente a G-2), duración del guardado en segundo plano y frenada de los pasos simulados mientras dura | ms, s, % | `fondo` | 4 km 10⁶ 5 % y 8 km 10⁷ 25 %, T-C, C1 | Dato; referencia: parada ≤ 0,417 s (un paso a 1x) | `[PREGUNTA: aplicada la recomendada]` |
| G5 | Determinismo: N pasos seguidos = N/2 + guardar + cargar + N/2 (mismo hash); estado cargado = estado en la frontera; dos guardados del mismo estado = mismos bytes; el guardado en segundo plano da el hash de la frontera aunque la simulación siga | igual / distinto | `det` | 4 km 10⁶ 5 % con T-A/T-B/T-C × C0/C1; 8 km 10⁷ 25 % con T-C × C1 | **Igual en todos** | ADR-0002 D11, ADR-0006 criterio 5, ADR-0003 |
| G6 | Pico de memoria del proceso | MB | `PeakWorkingSet64` en G2–G4 | Igual | Dato | — |

Reglas: build `Release`; 1 calentamiento y **3 pasadas** por medida (mediana y máximo); los tamaños son deterministas (1 pasada). Hilos de compresión en G2/G4: 4 (`[PREGUNTA: aplicada la recomendada — 4 hilos para no quitar núcleos a la simulación]`). La simulación sintética de G4/G5 es un paso mínimo propio (agua entera explícita de 4 vecinos, crecimiento de plantas, movimiento de colonos, acumuladores, ediciones de terreno por comando), no la simulación real: mide la interferencia y la continuidad del hash, no el coste del juego.

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: consola .NET 8 en `prototypes/spike-guardado/sim/` con el estado sintético, el escritor canónico (hash y guardado), xxHash64 propio, las tres formas del terreno, los cinco compresores, el formato de archivo mínimo (cabecera + secciones en bloques), el paso sintético y los comandos `secciones`, `guardar`, `fondo`, `det`; una sola tanda `scripts/medir-guardado.ps1`.
- Se corta: interfaz, formato final del archivo, migraciones, mods reales, agua en GPU (la lectura de la lámina de la GPU, 8–9 ms según el spike de multirresolución, se cita, no se mide), G-3, archivado de fallecidos (solo se mide el tamaño por ficha).
- Orden: 1) G5 (puede descartar un diseño); 2) G1; 3) G2/G3; 4) G4.
- Tiempo máximo: una sesión; la tanda, ≤ 60 min (`[PREGUNTA: aplicada la recomendada]`). Si se agota, se cierra con lo medido.
- Código: `prototypes/spike-guardado/` · Salidas: `prototypes/spike-guardado/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-01 | 28cc84f | prueba: `det --size 4000 --pasos 6 --modos A,B,C --codecs C1` y `guardar --reps 1 --warm 0` (sin archivo) | i7-13700HX, 24 hilos, 31,7 GB | Banco correcto: continuidad igual en T-A/T-B/T-C; no cuenta como medida |
| 2026-12-01 | 28cc84f | `pwsh scripts/medir-guardado.ps1` (tanda única G1–G6) | i7-13700HX, 24 hilos, 31,7 GB | G5 completo; G2/G3 completos salvo T-C a 8 km 10⁷ 25 % (la tanda se paró a petición del usuario); G1 cortado por un fallo del banco (Brotli q5 en bloques ruidosos); G4 sin lanzar |
| 2026-12-02 | 1956cd5 + arreglo de `Archivo.cs` | `guardar --size 8000 --plantas 10000000 --editados 0.25 --modos C`; `fondo` a 4 y 8 km; `secciones` a 4 km (3 pasadas) y 8 km (1 pasada) | misma máquina | Completan la lista cerrada. Lo ya medido no se repitió |

Arreglo del banco (no cambia métricas ni criterios): `BrotliEncoder` en modo flujo devolvía `DestinationTooSmall` con bloques de 4 MB de la humedad (ruido de celda); se cambia a `BrotliEncoder.TryCompress` con margen. Solo afecta a C3/C4 en G1; G2–G5 no usan Brotli. Los archivos `2026-12-01-g1-*` quedan como registro del corte; valen los `2026-12-02-g1-*`.

## Resultados
Archivos: `prototypes/spike-guardado/resultados/`. Una sola máquina x64 (i7-13700HX, 24 hilos lógicos, 31,7 GB, SSD, .NET 8.0.34, GC de estación); los tiempos valen para ella. «4 km» y «8 km» son el lado del mapa (2000² y 4000² celdas de 2 m; 15 625 y 62 500 trozos). Mediana/máximo de 3 pasadas salvo que se diga.

### G5 — Determinismo: PASA (criterio «igual en todos»)
| Caso | Mismos bytes en dos guardados | Cargado = frontera | N/2 + guardar + cargar + N/2 = N | Segundo plano = frontera y la simulación sigue igual |
|---|---|---|---|---|
| 4 km 10⁶ 5 %, T-A/T-B/T-C × C0/C1, 20 pasos | sí (6/6) | sí (6/6) | sí (6/6), hash `5a500ced8d10f123` | sí |
| 8 km 10⁷ 25 %, T-C × C1, 10 pasos | sí | sí | sí, hash `fde2d46f5fc85f15` | sí |

Controles: el volumen de agua se conserva, el hash cambia con los pasos, 1 hilo = 24 hilos, y un control negativo (olvidar guardar un resto de acumulador) se detecta. G3 da `hash_igual=si` en las 42 cargas.

### G1 — Peso por sección (MB sin comprimir → Deflate rápido C1; 5 % editado, 10⁶ plantas salvo «plantas 10⁷»)
| Sección | 4 km crudo | 4 km C1 | 8 km crudo | 8 km C1 | Nota |
|---|---|---|---|---|---|
| Plantas 10⁶ / 10⁷ | 26,7 / 267,0 | 11,6 / 104,6 | 26,7 / 267,0 | 11,6 / 114,1 | 28 B por planta; ×2,3–2,6 |
| Agua (lámina, caudales por cara, R = 8, lámina pendiente) | 46,7 | 1,95 | 186,9 | 7,6 | ×24: ceros fuera del cauce |
| Humedad (`W_f` + resto) | 22,9 | 15,8 | 91,6 | 62,4 | ×1,45: el ruido de celda no comprime |
| Suelo | 15,3 | 7,5 | 61,0 | 29,6 | ×2 |
| Zonas | 15,3 | 0,08 | 61,0 | 0,30 | casi vacías |
| Rejilla T-A (instantánea) | 57,8 | 32,6 (F: 11,9) | 231,2 | 134,5 (F: 32,0) | |
| Rejilla T-B 0 / 5 / 25 % | 3,8 / 5,2 / 10,5 | 0,02 / 0,54 / 2,67 | 15,3 / 20,6 / 41,9 | 0,07 / 2,20 / 10,6 | 0 %: solo capas dispersas y lista de trozos |
| Rejilla T-C 0 / 5 / 25 % | igual que T-B | 0,02 / 0,48 / 2,43 | igual que T-B | 0,07 / 1,98 / 9,1 | |
| Colonos (1000 vivos + 5000 fallecidos) | 1,67 | 0,86 | igual | igual | ≈ 0,28 KB por ficha |
| Registro de órdenes (20 000) + cola (200) | 0,51 | 0,25 | igual | igual | |
| Montones, edificios, cabecera | 0,13 | 0,06 | igual | igual | |

Compresores (8 km, rejilla T-C 25 %, crudo 41,9 MB): C1 9,1 MB · C3 Brotli q1 8,8 · con filtro F: C1+F 5,0 · C3+F 4,8. C2 y C4 ganan 10–35 % más de tamaño a costa de 3–7× el tiempo de compresión (plantas 10⁷ con C4: 90 MB en 6,8 s de 1 hilo). Brotli q1 comprime ~2× más rápido que C1 pero descomprime ~2× más lento. El filtro F gana ×2–4 en rejillas de altura (T-A, T-B, T-C) y pierde en agua (×24 → ×14) y humedad: solo sirve por sección.

### G2/G3 — Guardar y cargar de extremo a extremo (C1, 4 hilos de compresión)
| Caso | Modo | Disco MB (crudo) | Guardar s | Cargar s | De la carga, regenerar el valle |
|---|---|---|---|---|---|
| 4 km 10⁶ 5 % | T-A | 70,7 (187,1) | 0,78 | 0,12 | — |
| 4 km 10⁶ 5 % | T-B / T-C | 38,6 / 38,6 (134,5) | 0,40 / 0,36 | 1,26 / 1,26 | 1,18 s |
| 4 km 10⁶ 25 % | T-B / T-C | 40,8 / 40,6 | 0,35 / 0,35 | 1,26 / 1,27 | 1,17 s |
| 4 km 10⁷ 5 % | T-A | 163,8 (427,5) | 1,31 | 0,34 | — |
| 4 km 10⁷ 5 % | T-B / T-C | 131,7 / 131,6 (374,8) | 1,03 / 1,02 | 1,43 / 1,44 | 1,22 s |
| 8 km 10⁶ 5 % | T-A | 247,2 (660,9) | 2,49 | 0,38 | — |
| 8 km 10⁶ 5 % | T-B / T-C | 114,9 / 114,7 (450,3) | 1,01 / 0,98 | 5,30 / 5,26 | 5,03 s |
| 8 km 10⁷ 5 % | T-A | 349,7 (901,2) | 2,71 | 0,62 | — |
| 8 km 10⁷ 5 % | T-B / T-C | 217,4 / 217,2 (690,6) | 1,69 / 1,70 | 5,44 / 5,45 | 5,09 s |
| 8 km 10⁷ 25 % | T-B / T-C | 225,9 / 224,5 (711,9) | 1,80 / 1,85 | 5,46 / 5,75 | 5,09–5,34 s |

Sin comprimir (C0): guardar 0,16–0,47 s a 4 km y 0,47–0,95 s a 8 km, con archivos ×3–3,5 mayores; cargar casi igual (la carga la domina la regeneración). Todos los casos quedan muy por debajo de la referencia de 60 s. Pico de memoria del proceso (G6, con generador y estado): 1,8–4,6 GB a 4 km; 5,2–9,3 GB a 8 km.

Terreno con 0 % editado: T-B = T-C = 3,8 MB crudo / 0,02 MB C1 a 4 km. Regeneración por trozo (R2, 0,33 ms/trozo de SP-1, no medida aquí): 15 625 trozos ≈ 5,2 s y 62 500 ≈ 20,6 s en serie, más lenta que regenerar el valle entero (R1: 1,2 s y 5,0 s medidos); R2 solo tendría sentido para trozos sueltos.

### G4 — Guardado sin parar la simulación (T-C, C1; paso sintético con 20 hilos)
| Caso | Paso basal | G-1 congelar: parada | G-2 copia: parada | G-2: duración en segundo plano | Pasos durante | Frenada del paso | Hash cargado = frontera | Pico de memoria |
|---|---|---|---|---|---|---|---|---|
| 4 km 10⁶ 5 % | 10,3 ms | 493 ms (máx. 534) | **21,7 ms** (máx. 26,5) | 0,74 s | 360 | −43 % (artefacto: el paso basal se midió sin calentar) | sí | 2,2 GB |
| 8 km 10⁷ 25 % | 31,2 ms | 2190 ms (máx. 2198) | **122 ms** (máx. 146) | 3,5 s (máx. 4,4) | 321 | +12,6 % (máx. del paso 80,5 ms) | sí | 10,3 GB |

Referencia (un paso a 1x = 0,417 s): G-1 la supera a 4 km (0,49 s) y la multiplica por 5 a 8 km; G-2 queda en el 5 % y el 29 % de ella. El precio de G-2 es la memoria: la copia duplica los arrays del estado (+3 GB de pico a 8 km 10⁷ frente a G2).

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| T-C (diferencias) comprime mejor que T-B (trozos completos) | CONFIRMADA, por poco | Sección de terreno −5…−14 % con C1 (8 km 25 %: 9,1 frente a 10,6 MB) y −6 % con F (5,0 frente a 5,35 MB); en el archivo entero, < 1 % (224,5 frente a 225,9 MB) |
| El terreno no es lo que más pesa del guardado: pesan el agua, la humedad y las plantas | CONFIRMADA con matiz | Con T-B/T-C el terreno es el 0–7 % del archivo comprimido. Pesan las plantas (48–53 % con 10⁷) y la humedad (54 % a 8 km con 10⁶; 29 % con 10⁷); el agua pesa mucho sin comprimir (187 MB a 8 km) pero comprime ×24 |
| Con la copia en frontera la simulación casi no se para | CONFIRMADA | Parada 22 ms a 4 km y 122 ms a 8 km; frenada del paso +12,6 % durante 3,5 s a 8 km |
| Regenerar el valle domina la carga de T-B/T-C | CONFIRMADA | 93 % de la carga (1,18 de 1,26 s a 4 km; 5,0 de 5,3 s a 8 km) |

## Conclusión
**Veredicto: el guardado cabe con holgura; la pregunta queda respondida.** Con semilla + trozos editados (ADR-0008 D10 a) y Deflate rápido, una partida ocupa 39–134 MB a 4 km y 115–226 MB a 8 km (10⁶–10⁷ plantas), se guarda en 0,35–1,85 s y se carga en 1,3–1,4 s a 4 km y 5,3–5,8 s a 8 km, con el mismo hash al guardar, cargar y seguir en todos los casos (G5).

1. **Terreno, qué guardar como diferencias:** solo los trozos editados; dentro de ellos, guardar la diferencia con el generado (T-C) apenas ahorra (< 1 % del archivo). Lo que sí ahorra es el filtro F en la sección de altura (×2). El terreno no decide el tamaño.
2. **Instantánea completa (T-A):** carga 4–14 veces más rápido (0,12–0,62 s, sin generador) a cambio de +32 MB a 4 km y +132 MB a 8 km con C1 (+12 y +30 MB con F). Es la única forma de cargar si el generador cambia de versión.
3. **Compresión:** Deflate rápido de la BCL reduce ×3–3,5 por 0,2–1,1 s más al guardar con 4 hilos; ninguna dependencia nueva. Lo que no comprime son la humedad (ruido de celda) y las plantas.
4. **Segundo plano:** copiar en la frontera y escribir en otro hilo para la simulación 22–122 ms frente a 0,5–2,2 s congelando; cuesta duplicar la memoria del estado durante el guardado.

Límites: estado sintético (la compresión de agua, humedad, suelo y plantas depende de lo que tenga de verdad la partida); paso sintético, no la simulación real; agua en CPU (la lectura de la GPU, 8–9 ms, se suma a la parada de G-2 y no se midió); una sola máquina con SSD; G6 incluye el generador y las estructuras del banco.

## ADR propuesto
ADR-0012 «Guardado y carga» (lo escribe `/architecture-decision`; este spike propone, no decide). Alternativas por punto, con la recomendada primero:

| Punto | Recomendada | Alternativas | Dato |
|---|---|---|---|
| Terreno | **T-B + F**: semilla normalizada + versión del generador + hash del valle + trozos editados enteros, con filtro F en la sección de altura | T-C (diferencias por trozo): −6 % del terreno, pide la altura generada al guardar y al cargar · T-A como formato único: carga rápida, +32/+132 MB | G1, G2/G3 |
| Respaldo ante cambio del generador (ADR-0008 D10) | **Sección T-A opcional y desactivada por defecto**, escrita solo al migrar o si la versión del generador va a cambiar | T-A siempre (carga 0,1–0,6 s, +12/+30 MB con F) · sin respaldo (una partida con generador antiguo no se carga) | G2/G3 |
| Formato | **Cabecera + secciones por sistema en bloques de 4 MB** comprimidos por separado, xxHash64 del bloque crudo, escritor canónico de ADR-0002 | Un solo flujo comprimido (más simple, sin hilos ni lectura por partes) | G2 |
| Compresión | **Deflate `Fastest` (C1) con 4 hilos**, filtro F solo en rejillas de altura | Brotli q1 (−0…−20 % en algunas secciones, descomprime 2× más lento) · Brotli q5/Deflate `Optimal` para «guardar y salir» (−10…−35 %, 3–7× más lento) · sin comprimir (×3 en disco) | G1 |
| Segundo plano | **G-2: copia de los arrays en la frontera + hilo de escritura** (parada 22/122 ms) | G-1 congelar (0,5/2,2 s; simple, sin memoria extra) para el guardado manual · G-3 copia perezosa por trozo (menos memoria; no medida) | G4 |
| Archivado de fallecidos (ADR-0006 P7) | **No separar por tamaño**: ≈ 0,28 KB por ficha (10 000 fallecidos ≈ 3 MB) | Archivo aparte de fallecidos si otra razón lo pide (consultas, memoria viva) | G1 |
| Registro de órdenes (ADR-0003 P13) | **Guardarlo entero**: 20 000 órdenes ≈ 0,5 MB, 0,25 MB comprimido | Recortarlo a una ventana | G1 |

Riesgos para el ADR: el pico de memoria a 8 km con 10⁷ plantas (9–10 GB en el banco) pide medirlo en la simulación real; la carga a 8 km depende de la velocidad del generador (5 s aquí).

## Preguntas nuevas
- [PREGUNTA] Presupuestos de tamaño de archivo y de tiempo de guardar/cargar (TR-guardado-004): ¿se fijan con estos datos? Aquí se usaron referencias, no umbrales.
- [PREGUNTA] ¿Las plantas necesitan una exportación más compacta (28 B por planta, 104–114 MB con 10⁷)? Un filtro por columna (diferencias de posición, cuantización) no se midió; afectaría a ADR-0006.
- [PREGUNTA] El ruido en los bits bajos de la humedad impide comprimirla (×1,45). Si la partida real no lo tiene, el archivo baja; conviene medirlo con la simulación de ADR-0013 cuando exista.
- [PREGUNTA] ¿Se acepta duplicar la memoria del estado durante un guardado en segundo plano a 8 km, o se estudia G-3?
- [PREGUNTA] ¿El guardado automático (frecuencia, número de ranuras) se decide en ADR-0012 o en la especificación de partida/tiempo?

## Revisión
Pendiente (la hace la sesión principal o el usuario). Cambios posteriores a los criterios: ninguno; el arreglo de Brotli en el banco está en el registro de ejecución.
