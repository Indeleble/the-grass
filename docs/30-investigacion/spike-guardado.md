---
titulo: Spike — Guardado (mini), SP-9
sistema: transversal
estado: borrador
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0009-generacion-del-mapa.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/30-investigacion/spike-generacion-b.md]
origen: nuevo (SP-9 de vision-general.md)
resultado: pendiente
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
| 2026-12-01 | 28cc84f | `pwsh scripts/medir-guardado.ps1` (tanda única G1–G6) | i7-13700HX, 24 hilos, 31,7 GB | ver Resultados |

## Resultados
Pendiente.

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| T-C (diferencias) comprime mejor que T-B (trozos completos) | NO PROBADA | — |
| El terreno no es lo que más pesa del guardado: pesan el agua, la humedad y las plantas | NO PROBADA | — |
| Con la copia en frontera la simulación casi no se para | NO PROBADA | — |
| Regenerar el valle domina la carga de T-B/T-C | NO PROBADA | — |

## Conclusión
Pendiente.

## ADR propuesto
Pendiente.

## Preguntas nuevas
Pendiente.

## Revisión
Pendiente.
