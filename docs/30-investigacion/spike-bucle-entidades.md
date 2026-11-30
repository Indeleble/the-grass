---
titulo: Spike — bucle y coste por paso (SP-2) y almacenamiento de entidades (SP-3)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/agua-nucleo.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/30-investigacion/spike-numeros-deterministas.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: SP-2 y SP-3 de vision-general.md (fase 2 de /create-architecture), con el mismo banco; decisiones pendientes 1 a 3; conflictos C2, C5 y C8
resultado: concluyente
---

# Spike: bucle y coste por paso (SP-2) y almacenamiento de entidades (SP-3)

Sesión en paralelo `spike-bucle`, sin usuario delante: alcance, cargas y criterios son los recomendados, aplicados y marcados `[PREGUNTA: aplicada la recomendada …]`. El spike informa; ADR-0002 y ADR-0006 los decide el usuario.

## Pregunta
**SP-2.** Con la colonia del MVP (500 colonos vivos, margen ×2 → se mide también 1.000), un mapa de 4 km y el día de 600 s: ¿qué `paso_mundo_s` (12, 15, 30 o 60 s) y qué modelo de hilos (hilo principal o hilo propio) sostienen 50x, cuánto cuesta cada paso y el cierre del día (vegetación, suelo, foto del clima, diarios de colonos), cabe el paso en el fotograma con los 10 ms de agua de ADR-0001 D14 (C8), y qué paso hace falta para los viajes cortos (C2)?

**SP-3.** ¿Arch, Friflo o tablas propias (structs en arrays) para colonos, plantas (10⁵–10⁷) y montones, con creación y destrucción, consultas típicas, orden de iteración estable (mismo hash con la misma semilla y tras guardar y cargar) y exportación canónica, con el trabajo de SP-2?

## Requisitos que lo motivan
- SP-2: TR-tiempo-001, 004, 010; TR-nec-001; TR-veg-003; TR-clima-004; TR-colonos-001; TR-ltrans-003 (C2).
- SP-3: TR-veg-001; TR-trab-004; TR-atrib-003; TR-ciclo-003; TR-colonos-001; TR-alm-001; TR-determinismo-005.

## Decisiones que alimenta
- **ADR-0002** bucle de pasos, fases, orden y hash: decisiones pendientes 2 (paso y velocidades lentas) y 3 (dónde corre el paso); conflictos C2, C5, C8.
- **ADR-0006** almacenamiento de entidades: decisión pendiente 1.
No los escribe este spike.

## Restricciones
- `Simulation` en C# puro: el banco es una consola .NET 8 **sin Godot**; lo medido vale para `Simulation`. Godot, la GPU y el render no se miden aquí (el agua entra como presupuesto fijo de 10 ms por fotograma, ADR-0001 D14; el `RenderingDevice` y la cola al hilo principal de C5 se razonan, no se miden).
- Determinismo: misma semilla → mismo hash en la misma máquina (R-04 D2, ADR-0001 D11). Azar por clave **A-3** de ADR-0005 (xxHash64 sobre clave de 4 palabras, implementación propia de unas 60 líneas, con el vector oficial de la entrada vacía como comprobación). Números de SP-4: `double` con `Exp` propia (opción B, copiada de `spike-numeros-deterministas`) y cantidades en `long` (cm³, g, ms) con acumulador racional de k = 1461/240.
- Rejillas (humedad, suelo, foto del clima) en arrays propios en las tres opciones (hipótesis de la decisión pendiente 1): no se comparan, son trabajo común.
- **Fuera de alcance:** rutas (SP-6; el movimiento es en línea recta), asignación e índices espaciales (ADR-0015), agua real (presupuesto fijo), humedad y acuífero (SP-7), render (SP-8), formato del guardado (SP-9; aquí solo la exportación canónica que pide `IHashableState`), puestos y edificios (mismas estructuras que montones; no se miden aparte).
- Máquina: **una sola**, Intel Core i7-13700HX (24 hilos lógicos), 32 GB, Windows 11 Home 10.0.26300, .NET SDK 8.0.428, x64. No hay otra CPU ni el equipo de referencia (decisión 12, `[PREGUNTA]`): las cifras son de esta máquina, un portátil de gama alta.
- Base de spikes **v1.1**, parte `banco` (Args, Registro, Medida, Hash). La carga `valle` no se usa (el terreno no influye en lo medido; la humedad sale de un campo por clave).
- Dependencias, solo en `prototypes/spike-bucle-entidades/sim`:
  - **Arch 3.0.0** (NuGet, Apache-2.0, https://github.com/genaray/Arch; paquete publicado el 2026-11-27 según la fecha de sus binarios). Arrastra Arch.LowLevel 1.1.5, Collections.Pooled 2.0.0-preview.27, CommunityToolkit.HighPerformance 8.2.2, Microsoft.Extensions.ObjectPool 7.0.0, ZeroAllocJobScheduler 2.0.1. Destinos net6.0/net8.0/netstandard2.1: compatible con el .NET 8 de Godot 4.7.2 mono.
  - **Friflo.Engine.ECS 3.6.0** (NuGet, MIT, https://github.com/friflo/Friflo.Engine.ECS). Arrastra Friflo.Json.Fliox 1.0.4. Destinos net6.0/7.0/8.0/netstandard2.1.
  - Sin probar dentro de Godot (no hace falta: no tocan el motor).

## Opciones

### SP-3 — almacenamiento
- **S. Tablas propias (structs en arrays).** Una tabla por tipo (colonos, plantas, montones) con un array por grupo de campos e identidad estable `long`. Borrado con **marca y compactación en orden** durante la pasada diaria; altas al final con id creciente: el orden de iteración es siempre el de id, sea cual sea la historia. Mapa id → fila para colonos y montones. Es la opción más simple que podría bastar. Origen: `vision-general.md`, decisión 1. Ganaría por orden estable sin coste y exportación directa; se descartaría por coste de mantener código.
- **A. Arch 3.0.0.** Arquetipos y chunks; consultas con `QueryDescription` y lambdas; `Entity` con id reciclado y versión. Identidad estable propia en un componente `Id` y mapa id → `Entity`. Borrado diferido fuera de la consulta. Origen: decisión 1 («rápido, arquetipos»). Ganaría por coste de iteración y ergonomía; se descartaría si el orden de iteración depende de la historia de altas y bajas de modo que cambie el resultado o el hash tras cargar.
- **F. Friflo.Engine.ECS 3.6.0.** Arquetipos; consultas `Query<T1,T2>()` por chunks; `CommandBuffer` para cambios diferidos; ids de entidad enteros. Identidad estable propia también (`Id`), por igualdad con A. Origen: decisión 1 («consultas y serialización integradas»). Mismos criterios que A.

El trabajo es idéntico en las tres y escrito de forma idiomática en cada una (A y F por consulta sobre chunks; S por bucles sobre arrays). Ninguna recibe optimización especial; si alguna la recibe, se anota.

### SP-2 — paso y hilos
- `paso_mundo_s` ∈ {12, 15, 30, 60} s (`rendimiento.md`); hipótesis de partida 60 s (decisión 2).
- Hilos: (a) paso en el hilo principal con presupuesto por fotograma; (b) hilo propio con publicación doble y el agua despachada al principal; (c) repartir el paso diario en varios pasos. El banco mide lo que decide entre ellas (coste del fotograma y del cierre del día); (b) y (c) no se construyen.
- C2 (viajes cortos): (i) sin crédito: el colono que llega espera al paso siguiente para que se aplique su comando; (ii) **con crédito de tiempo** (propuesta nueva de este spike, análisis propio): el comando se sigue aplicando en k + 1, pero el colono conserva el tiempo de movimiento que le sobró en el paso de llegada y lo gasta en el siguiente tramo.

### Carga sintética (igual para las tres opciones; valores de prueba en `sim/params.json`, no de balance)
- **Paso (fase 1–2):** por colono, 4 necesidades que bajan con el flujo × k (acumulador racional), decisión de servicio al cruzar el umbral, movimiento en línea recta hacia el destino y, al llegar, un comando (recoger, dejar, servirse). Mitad de los colonos acarrean entre montones: recoger y dejar crean y destruyen montones. Fase 1: comandos ordenados por clave (origen, id del emisor, secuencia del emisor) y aplicados por el dueño. Publicación: copia de posición y actividad de los colonos a un búfer (lo que haría el hilo propio con publicación doble).
- **Cierre del día (fase 3 y 5):** vegetación (por planta: humedad de su celda, crecimiento con `Exp` propia, muerte y dispersión por clave, reclamación de celda por la clave menor —independiente del orden—, altas al final, hojarasca a la rejilla del suelo); suelo (4 M celdas, 3 capas); foto del clima (media de cota en un radio con tabla de sumas, 4 M celdas); diarios de colonos (10 atributos con `Exp`, edad); deterioro de montones (× k).
- **Fallecidos:** 5.000 fichas fuera de las consultas de vivos (TR-ciclo-003).
- Escalas: colonos 100, 500, 1.000; plantas 10⁵ (la de la especificación), 10⁶ y 10⁷ (pedido de la sesión principal); rejilla de 2.000 × 2.000 celdas (4 km, 2 m).

## Métricas y criterios (fijados el 2026-11-30, antes de medir)
`[PREGUNTA: aplicada la recomendada]` en toda la tabla: no hay presupuesto aprobado de CPU (equipo de referencia y fps, decisión 12). El único presupuesto citable es C8: 16,7 ms por fotograma a 60 fps menos los 10 ms de agua de ADR-0001 D14 → **6,7 ms** para el resto del paso en el hilo principal (sin restar la CPU del render, que no se mide aquí; tratar los 10 ms de GPU como tiempo del hilo principal es la lectura de C8, no un dato medido).

| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Fuente |
|---|---|---|---|---|---|---|
| M1 | Coste por paso (fases 1–2 + publicación) | µs, mediana y p99 | `Banco partida`, cada paso cronometrado; 1 día de calentamiento + 2 medidos | S/A/F × 100/500/1.000 colonos × paso 12/15/30/60; plantas 10⁵ | Dato; entra en M3 | TR-nec-001 |
| M2 | Coste del cierre del día, por parte | ms, mediana y máx. de 3 cierres | `Banco partida` | S/A/F × 1.000 colonos × plantas 10⁵/10⁶/10⁷ | 10⁵ ≤ 6,7 ms → cabe en un fotograma (decisión 3 a); si no, dato para (b)/(c) | TR-veg-003, TR-clima-004, TR-tiempo-004, C8 |
| M3 | Fotograma simulado | ms por fotograma (p50, p99, máx.), fotogramas > 6,7 y > 16,7 ms, carga de CPU por segundo real | Pasos medidos de M1/M2 repartidos en fotogramas de 60 fps a 1x, 5x y 50x con el acumulador del bucle | Las de M1 y M2 | 500 y 1.000 colonos: p99 de los fotogramas sin cierre ≤ 6,7 ms a 50x → cabe en el principal; el del cierre se juzga con M2 | C8, C4 (margen ×2) |
| M4 | Determinismo | hash | `partida` dos veces en procesos distintos; con 1 y 24 hilos en las rejillas y las plantas de S | S/A/F, 500 colonos, 10⁶ plantas, paso 60, 4 días | Idéntico | TR-determinismo-005 |
| M5 | Continuidad tras guardar y cargar | hash | 4 días seguidos frente a 2 + exportar + importar en un mundo nuevo + 2 | S/A/F, con reclamación por clave y con la variante «primero que llega» (control) | Por clave: idéntico en las tres. Control: se informa | TR-determinismo-005; ADR-0002 (`IHashableState`) |
| M6 | Altas, bajas y consultas | ns por operación; MB por planta | `Banco micro`: 10⁶ plantas creadas, 50 % destruidas por clave, recreadas; recorrido de 2 componentes; búsqueda por id; memoria del proceso antes y después | S/A/F | Dato | TR-veg-001, TR-alm-001 |
| M7 | Exportación e importación canónicas (orden de id) | ms | `partida` (M5) a 10⁶ y 10⁷ | S/A/F | Dato | TR-guardado (vía ADR-0002) |
| M8 | Cierre del día con N hilos (particiones fijas) | ms y aceleración | `partida --threads 24` frente a 1 | S y rejillas, 10⁶ y 10⁷ plantas | Dato; hash igual (M4) | TR-tiempo-004 |
| M9 | Viajes cortos | % de tiempo perdido por tramo | `Banco viajes`: cálculo exacto por distancia (5–500 m a 1,3 m/s) y desfase de llegada, (i) y (ii) | Paso 12/15/30/60 | Dato `[PREGUNTA]`: sin tolerancia aprobada | TR-ltrans-003, C2 |
| M10 | Latencia a 0,1x y 0,25x | s reales por paso | Cálculo: paso / (144 · velocidad) | Paso 12/15/30/60 | Frente a TR-tiempo-010 (≤ 12 s o `paso_real_max_s` ≥ 4,167 o excepción) | TR-tiempo-010 |
| M11 | Ergonomía con TDD | cualitativo | Lo que costó escribir cada opción: líneas de las tres implementaciones, trampas encontradas | — | Dato | SP-3 |

**Reglas:** Release, calentamiento, mediana y máximo (nunca la mejor). Misma semilla (12345) y mismos parámetros para las tres opciones. **Pasadas máximas: 3 por medida** (lista cerrada; lo que no está aquí no se mide y va a «Pendiente»).

## Plan
1. Núcleo común: parámetros, xxHash64 con su vector, `Exp` de SP-4, rejillas, comandos y exportación canónica.
2. Las tres opciones con la misma interfaz de mundo (S primero; A y F después). Prueba de humo: misma semilla → mismo hash en las tres (deben coincidir entre sí, porque el trabajo es independiente del orden).
3. `partida` (M1–M5, M7, M8), `micro` (M6) y `viajes` (M9, M10).
4. Un único script `scripts/medir-bucle.ps1` que compila en Release y lanza toda la tanda en una pasada, con salidas en `resultados/`.
5. Cerrar: resultados, veredicto, propuestas para ADR-0002 y ADR-0006.

Se corta: Godot, GPU, rutas, asignación, guardado a disco, paralelismo dentro de Arch y Friflo (sus planificadores propios). Tiempo máximo: una sesión `[PREGUNTA: aplicada la recomendada]`.

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-11-30 | 8905b57 | prueba de humo: `partida` y `continuidad` pequeñas (sin archivo) | i7-13700HX, 24 hilos, Win 11, .NET 8.0.34 | Arch daba otro hash: recorre cada chunk al revés y la lista de comandos pendientes se exportaba en orden de emisión. Corregido antes de medir: los pendientes se exportan en orden de clave y la publicación se indexa por id (no cambia el comportamiento, solo la exportación) |
| 2026-11-30 | 8905b57 | `scripts/medir-bucle.ps1` (build Release + viajes, micro, 36 `partida` de M1, 6 de M2, 2 con 24 hilos, 3 de repetición, 9 `continuidad`) | ídem | Tanda completa en una pasada, sin fallos; salidas en `prototypes/spike-bucle-entidades/resultados/2026-11-30-*.txt` (commit c658bd0) |

Base de spikes copiada: **v1.1**, parte `banco` (`BASE-VERSION.txt`). No se modificó la base.

## Resultados
Todas las cifras: una máquina (i7-13700HX, portátil de gama alta, núcleos P y E mezclados), una pasada por configuración salvo lo indicado. Mediana y máximo o p99, nunca la mejor.

### M1 — coste por paso (fases 1–2 + publicación), plantas 10⁵
Mediana en µs (p99 entre paréntesis). Archivos `partida-<opción>-c<colonos>-p<paso>.txt`.

| Colonos | Paso | S | A | F |
|---|---|---|---|---|
| 100 | 12 / 60 s | 20,5 (27,6) / 23,3 (31,6) | 5,1 (29,2) / 28,2 (55,0) | 9,1 (16,3) / 24,3 (45,1) |
| 500 | 12 / 60 s | 10,9 (14,6) / **125,1 (196,7)** | 11,4 (16,3) / 38,4 (63,3) | 11,4 (15,9) / 25,5 (36,6) |
| 1.000 | 12 / 15 / 30 / 60 s | 21,8 / 22,8 / 25,5 / 37,5 | 23,5 / 24,3 / 28,0 / 34,9 | 22,8 / 23,7 / 27,1 / 32,5 |

- El paso sintético cuesta **decenas de µs** con 1.000 colonos en las tres opciones; las diferencias entre ellas (±30 %) están dentro del ruido de la máquina (el 125 µs de S con 500 colonos y paso de 60 s es un valor aislado: con 1.000 colonos el mismo caso da 37,5 µs; probablemente el planificador en un núcleo E; no se repitió). Máximos aislados de 0,4–0,7 ms en todas.
- El coste por paso apenas depende del tamaño del paso; por segundo de mundo, un paso de 12 s cuesta **unas 4–5 veces** lo que uno de 60 s.
- **No incluye** rutas (SP-6), asignación (ADR-0015) ni el agua: es el suelo del coste, no su techo.

### M2 y M8 — cierre del día, 1.000 colonos, paso de 60 s
Mediana de 3 cierres en ms (máximo entre paréntesis). Archivos `cierre-<opción>-pl<plantas>[-t24].txt` y, para 10⁵, los `partida-*-c1000-p60`.

| Plantas | Parte | S | A | F | S con 24 hilos |
|---|---|---|---|---|---|
| 10⁵ | total | 54,3 | 54,4 | 51,9 | NO MEDIDO (lista cerrada) |
| | vegetación | 14,0 | 12,4 | 10,9 | |
| 10⁶ | total | 126,8 (130,1) | 129,7 (152,2) | 110,7 (116,7) | **21,8** |
| | vegetación | 85,5 | 91,4 | 70,0 | 12,1 |
| 10⁷ | total | 586,1 | 585,3 | 561,6 | **106,3** |
| | vegetación | 547,3 | 547,6 | 521,2 | 97,7 |
| todas | suelo (4 M celdas) | 8,5–10,3 | 8,3–10,9 | 8,7–9,9 | 2,1–2,3 |
| todas | foto del clima (4 M celdas, radio 25) | 29,3–32,3 | 29,3–33,6 | 30,1–32,2 | 6,1–7,0 |
| todas | diarios de colonos (10 atributos) | 0,28–0,43 | 0,27–0,57 | 0,27–0,41 | 0,41 |

- Con 10⁵ plantas el cierre **ya no cabe en 6,7 ms** (ni en 16,7): lo dominan las rejillas (clima ~30 ms + suelo ~9 ms), no las entidades.
- Vegetación: ~85–90 ns por planta y día en un hilo; las tres opciones están a ±10 %, dentro del ruido de una sola pasada. Con 24 hilos y particiones fijas, S baja 7x (10⁶) y 5,6x (10⁷); el clima y el suelo, 4–5x.
- A y F no se midieron con hilos (sus planificadores propios quedaron fuera); el trabajo por planta es el mismo, así que cabe esperar una escala parecida, **sin medir**.

### M3 — fotograma simulado
Pasos medidos (M1/M2) repartidos en fotogramas de 60 fps. Fotogramas sin cierre: p99; con cierre: el peor.

| Caso | 5x p99 | 50x p99 | 50x fotograma con cierre | Carga de CPU a 50x (sin agua) | Velocidad máxima media en 6,7 ms/fotograma |
|---|---|---|---|---|---|
| S, 1.000 col., paso 60, 10⁵ pl. | 0,04 ms | 0,11 ms | 55,1 ms | 0,9 % | 2.217x (solo pasos 4.423x) |
| S, 1.000 col., paso 12, 10⁵ pl. | 0,03 ms | 0,35 ms | 53,0 ms | 1,8 % | 1.146x (1.498x) |
| A / F, 1.000 col., paso 12 | 0,04 / 0,03 ms | 0,38 / 0,38 ms | 50,8 / 50,3 ms | 1,9 / 1,8 % | 1.085x / 1.113x |
| S, 1.000 col., paso 60, 10⁶ pl. | 0,03 ms | 0,11 ms | 136,8 ms (24 hilos: 22,9) | 1,4 % | 1.449x |
| S, 1.000 col., paso 60, 10⁷ pl. | 0,05 ms | 0,14 ms | 602 ms (24 hilos: 110) | 5,4 % | 373x |

- **Pasos normales:** caben con mucho margen en cualquier paso candidato (p99 ≤ 0,4 ms a 50x frente a 6,7 ms). El límite no es la media: es **el fotograma del cierre del día**, que llega cada 12 s reales a 50x (y cada 120 s a 5x, cada 600 s a 1x) y en todos los casos medidos supera 16,7 ms: un tirón visible si corre en el hilo principal.

### M4 y M5 — determinismo y continuidad
- **M4:** mismo hash en dos procesos (S, A y F, 1.000 colonos, 10⁶ plantas, 3 días; **cambio frente a la tabla de criterios**, que fijaba 500 colonos y 4 días: se repitió la ejecución de M2 para reutilizarla; la carga de 500 colonos y 4 días sí se ejecutó en M5, también en procesos distintos); mismo hash con 1 y 24 hilos (S y rejillas, 10⁶ y 10⁷). **Y el mismo hash entre las tres opciones** en las 42 configuraciones: el trabajo independiente del orden da el mismo resultado con cualquier almacenamiento.
- **M5:** 4 días seguidos = 2 + exportar + importar + 2 en las tres opciones, con 10⁶ y 10⁷ plantas.

| | S | A | F |
|---|---|---|---|
| Rupturas del orden de id al recorrer plantas (10⁶), seguido / tras cargar | 0 / 0 | 998.563 / 999.105 (recorre cada chunk al revés) | 1.086 / 545 (depende de la historia de altas y bajas) |
| Continuidad, reclamación por clave | igual | igual | igual |
| Control «primero que llega» (comandos en orden de emisión y reclamación de celda en orden de recorrido) | igual; hash = F | igual; **hash distinto de S y F** | igual; hash = S |

- El orden de recorrido de A y F **no es el de id** y en F cambia al guardar y cargar. En estos 4 días el control no llegó a romper la continuidad (con 10⁶ plantas, las reclamaciones que chocan en la misma celda son raras), pero sí cambió el resultado de A frente a S/F: cualquier regla «el primero gana» atada al recorrido de un ECS hace que el resultado dependa de la librería, de su versión y de la historia del mundo.

### M6 — altas, bajas y consultas (10⁶ plantas, 3 rondas tras 1 de calentamiento)
| ns por operación (mediana) | S | A | F |
|---|---|---|---|
| Crear | 8,4 | 52,2 (máx. 180) | 34,4 |
| Recorrer (2 componentes) | 1,2 | 2,2 | 1,5 |
| Destruir (50 %, por clave) | 28,6 (marca + compactación) | 53,2 | 111,1 |
| Recrear | 1,6 | 42,1 | 19,9 |
| Recorrer tras las bajas | 1,0 | 2,2 | 1,3 |
| Acceso aleatorio | 2,6 (por fila; no es un asa estable) | 50,1 (por `Entity`) | 45,5 (por `Entity`) |
| Bytes por planta (gestionados) | 33,6 | 68,7 | 62,9 |

Con 10⁷ plantas, memoria del proceso: S 937 MB, A 1.123 MB, F 1.299 MB; poblar: S 0,45 s, F 1,1 s, A 1,6 s.

### M7 — exportación e importación canónicas (orden de id)
| Plantas | S exportar / importar | A | F | Bytes |
|---|---|---|---|---|
| 10⁶ | 61–63 / 45–46 ms | 108–109 / 89–93 ms | 105–108 / 75 ms | 94,6 MB |
| 10⁷ | 411 / 277 ms | 949 / 1.446 ms | 966 / 713 ms | 328,6 MB |

A y F tienen que recoger y ordenar por id para exportar; S ya está en orden.

### M9 y M10 — viajes cortos y latencia (cálculo exacto, `viajes.txt`)
Tiempo perdido por tramo a 1,3 m/s, **sin crédito** (el tramo empieza en el límite de un paso):

| Distancia (tiempo real) | Paso 12 s | 15 s | 30 s | 60 s |
|---|---|---|---|---|
| 10 m (8 s) | +56 % | +95 % | +290 % | +680 % |
| 20 m (15 s) | +56 % | +95 % | +95 % | +290 % |
| 50 m (38 s) | +25 % | +17 % | +56 % | +56 % |
| 100 m (77 s) | +9 % | +17 % | +17 % | +56 % |
| 200 m (154 s) | +1 % | +7 % | +17 % | +17 % |

**Con crédito de tiempo:** el colono no pierde tiempo (+0 %); lo único que se retrasa es el efecto en el mundo (el montón cambia al inicio del paso siguiente): de media paso/2 y como mucho un paso. El banco lo implementa (`--credito`) sin coste medible.

Latencia (s reales por paso): 0,1x → 0,83 s (12 s), 1,04 s (15 s), 2,08 s (30 s), 4,17 s (60 s); a 1x, 0,08–0,42 s.

### M11 — ergonomía
- Líneas de cada almacenamiento sobre la misma lógica compartida (`Model.cs`, 302): S 165, A 124, F 156, cada una para las tres tablas (colonos y fallecidos, montones, plantas).
- **S:** lo más largo de escribir (columnas, compactación, mapa id → fila), pero sin sorpresas; el orden y la exportación salen gratis. Se prueba con arrays normales.
- **A:** lo más corto; la consulta con lambda es cómoda. Trampas encontradas: recorre al revés (dio otro hash en la prueba de humo), cambios estructurales prohibidos dentro de la consulta, `Entity` reciclado (hace falta id propio).
- **F:** API por chunks cómoda; `ChunkEntities` devuelve ids enteros (hace falta `EntityAt`); componentes con interfaz marcadora `IComponent`; orden que cambia con la historia.
- Las tres permiten TDD con la misma facilidad si la lógica va en funciones sobre `ref` de structs (como aquí): el almacenamiento queda detrás de un adaptador fino.

## Hipótesis del análisis propio
| Hipótesis | Origen | Veredicto | Dato |
|---|---|---|---|
| El cierre del día puede no caber en un fotograma a 50x | decisión 3, TR-tiempo-004 | **CONFIRMADA** | 50–55 ms con 10⁵ plantas en un hilo; 22 ms con 24 hilos y 10⁶ |
| La foto del clima es un pico de coste (TR-clima-004) | clima, Pendiente | **CONFIRMADA** | ~30 ms en un hilo (4 M celdas, un radio); es la mayor parte del cierre con 10⁵ plantas |
| Un paso de 12 s encarece los procesos por paso ×5 | `rendimiento.md` | **CONFIRMADA** (4–5x por segundo de mundo) | Pero en valor absoluto sigue siendo < 2 % de CPU a 50x con 1.000 colonos sintéticos |
| Rejillas en arrays propios y ECS solo para entidades | decisión 1 | **NO PROBADA** como alternativa (se aplicó en las tres) | Las rejillas pesan más que las entidades en el cierre con 10⁵ plantas |
| Arch y Friflo son más rápidos que tablas propias | decisión 1 («rápido») | **NO CONFIRMADA** para esta carga | Recorrido 1,2 / 2,2 / 1,5 ns y vegetación ±10 %, dentro del ruido; solo crear, destruir, memoria y exportar separan las opciones, a favor de S |
| Un ECS da orden de iteración estable | SP-3 (pregunta) | **REFUTADA** para A y F | A recorre al revés; F cambia con la historia y tras cargar |
| C2 se resuelve con un paso más corto | C2 recomendada | **REFUTADA en parte** | Con 12 s un tramo de 10–20 m aún pierde +56 %; el crédito de tiempo lo deja en +0 % con cualquier paso |

## Conclusión
**Resultado: CONCLUYENTE** para lo que pregunta la ficha en esta máquina, con dos límites: una sola máquina de gama alta (el equipo de referencia sigue abierto) y una carga sintética sin rutas, asignación ni agua real.

**SP-2 — bucle:**
- **El paso normal no es el problema.** Con 1.000 colonos sintéticos, cualquier `paso_mundo_s` candidato cabe a 50x con > 95 % de margen sobre 6,7 ms. El margen real lo fijarán rutas y asignación (SP-6, ADR-0015), que multiplican el coste por paso; por eso un paso de 60 s (5 veces menos pasos) es la opción con más margen futuro (análisis propio, no medido).
- **El cierre del día no cabe en un fotograma** en ningún caso medido (≥ 50 ms en un hilo con 10⁵ plantas; ≥ 22 ms con 24 hilos y 10⁶). Lo domina la rejilla (clima + suelo) con 10⁵ plantas y la vegetación desde 10⁶. Por la regla de la decisión 3, eso apunta a **(b) hilo propio** o **(c) repartir el cierre**, no a (a).
- **C2:** acortar el paso no basta para los viajes cortos; el **crédito de tiempo** (comandos en k + 1, el colono conserva el tiempo sobrante) quita la pérdida con cualquier paso, sin excepción para operaciones de un único dueño.
- **Latencia a 0,1x:** solo un paso de 12 s la deja por debajo de 1 s (0,83 s); con 60 s son 4,17 s, que es justo el umbral de la opción (c) de la decisión 2. Si se mantiene 60 s, hace falta la excepción de la opción (b) (congelar la interpolación en pausa) para las velocidades lentas.

**SP-3 — entidades:**
- **Coste:** empate práctico en recorrido y en el trabajo de SP-2 (±10 %, dentro del ruido); S gana en crear (4–6x), destruir (2–4x), memoria (½) y exportar/importar (2–5x). Sesgos: el acceso aleatorio de S es por fila (no es un asa estable) y no se compara con el de A y F por `Entity`; el paralelismo solo se midió en S, así que las cifras con 24 hilos no distinguen opciones.
- **Determinismo:** las tres dan el mismo hash **si la lógica es independiente del orden** (claves y orden de id explícito). Solo S recorre en orden de id siempre; con A o F, toda regla que dependa del orden tiene que ordenar o usar claves, y la exportación tiene que ordenar.
- **Ergonomía:** A es lo más corto; S lo más predecible. Con la lógica en funciones sobre `ref` de structs, cambiar de almacenamiento es un adaptador de 124–165 líneas para los tres tipos.

### Orden según los datos (la elección es del usuario)
**ADR-0006 (entidades):**
1. **S — tablas propias** con orden de id garantizado (altas al final, marca y compactación en orden). Gana en orden estable, memoria, altas y bajas, exportación; empata en recorrido. Coste: escribir y mantener las tablas y su índice (165 líneas aquí para las tres tablas); sin consultas genéricas ni cambios de componentes en caliente (añadir o quitar componentes a una entidad, que aquí no hizo falta).
2. **F — Friflo 3.6.0** (MIT). En vegetación y recorrido, empatado con los demás (dentro del ruido); peor en destruir (111 ns) y memoria. Exige: id propio, ordenar en la exportación y en toda regla dependiente del orden, y fijar la versión (su orden cambia con la historia).
3. **A — Arch 3.0.0** (Apache-2.0). El más corto de escribir; el más lento en crear, importar (1,4 s con 10⁷) y memoria. Mismas exigencias que F, más el recorrido inverso.
Variante a considerar en el ADR: **S para plantas y montones** (muchas, con altas y bajas diarias) y un ECS para colonos y edificios si se quiere su flexibilidad; los datos no la piden (los colonos cuestan decenas de µs en cualquier opción).

**ADR-0002 (bucle):**
- **Paso:** el coste medido **no distingue** los pasos candidatos (todos caben con > 95 % de margen). 60 s (recomendada en la decisión 2 (b)) se prefiere por margen futuro para rutas y asignación (análisis propio: 5 veces menos pasos por segundo de mundo); 12 s solo se justifica por la latencia a 0,1x. Con crédito de tiempo, C2 no necesita un paso corto.
- **Hilos:** **(b) hilo propio con publicación doble** (y el agua despachada al hilo principal por cola, C5) o **(c) cierre repartido en varios pasos con estado doble**. (a) queda descartada por los datos para el cierre del día (≥ 50 ms), aunque bastaría para los pasos normales. (c) evita el hilo pero obliga a que cada parte del cierre lea un estado congelado; (b) lo da de serie. Combinables: (b) con el cierre en paralelo de particiones fijas (M8: 5–7x, hash igual).

## ADR propuesto
- **ADR-0006 «Almacenamiento de entidades»** (transversal, Fable). TR: TR-veg-001; TR-trab-004; TR-atrib-003; TR-ciclo-003; TR-colonos-001; TR-alm-001; TR-cult-001; TR-proc-001; TR-rec-001; TR-determinismo-005. Alternativas: S, F, A y la mixta, con M4–M7 y M11. Debería fijar en cualquier caso: id estable propio (`long`, nunca el de la librería); lógica sobre `ref` de structs detrás de un adaptador; toda regla dependiente del orden por clave o por id explícito, nunca por el orden de recorrido; exportación en orden de id.
- **ADR-0002 «Bucle de pasos, fases y orden»** (transversal, Fable). TR: los de `vision-general.md`, bloque 1, más TR-ltrans-003 (C2). Alternativas: paso 60 s + excepción de las velocidades lentas, o 12 s; hilos (b) o (c) (con (a) descartada para el cierre); C2 con crédito de tiempo (propuesta nueva) o con la excepción de un único dueño. Debería fijar: el cierre del día fuera del fotograma, paralelismo con particiones fijas (TR-determinismo-005) y la regla «comandos en k + 1 con crédito de tiempo» si se adopta.

## Preguntas nuevas
- ¿Se acepta el **crédito de tiempo** en `partida/tiempo` y logística (cambia la regla 12 en su efecto, no en su orden)? Requiere `/propagate-design-change` si se adopta.
- ¿El cierre del día puede ir **un paso por detrás** (hilo propio, publicación del día d visible en d + 1 durante unos fotogramas)? Encaja con el paso diario diferido de C3.
- ¿Foto del clima en rejilla gruesa (TR-clima-003, ADR-0023)? Con la rejilla de 2 m cuesta ~30 ms; una de 8 m costaría ~1/16 (no medido).

## Pendiente
- Paralelismo dentro de Arch y Friflo (sus planificadores) y en el resto de opciones del cierre.
- Medir con rutas y asignación reales (SP-6, ADR-0015) y repetir M1 en el equipo de referencia.
- Repetir el caso aislado de S con 500 colonos y paso de 60 s (125 µs) fijando la afinidad a núcleos P.
- Para la base de spikes (propuesta a la principal): `XxHash` (xxHash64 con su vector y la clave de 4 palabras) y el patrón «lógica sobre `ref` + adaptador por almacenamiento» como piezas del catálogo.

## Revisión
**technical-director (2026-11-30), CONCERNS → correcciones de texto aplicadas, sin medidas nuevas.** Medición justa en lo esencial (mismo trabajo, mismo hash en las 42 configuraciones, cortes declarados). Sesgos señalados y ahora anotados: acceso aleatorio por fila frente a asa; paralelismo solo en S; una pasada por configuración en una CPU con núcleos P y E (±10 % es ruido; el caso de 125 µs no se repitió); carga sintética como suelo de coste; M4 con otra carga que la fijada. Sobredichos corregidos: «60 s confirmado por coste» (el coste no distingue), «REFUTADA» → «NO CONFIRMADA» en la velocidad de los ECS, líneas por tipo, «F por delante». El orden S > F > A de ADR-0006 se apoya en memoria, orden por id y M7, que superan el ruido.

## Preguntas abiertas
1. [PREGUNTA: aplicada la recomendada] Criterios y cargas de la tabla de métricas (sin usuario delante).
2. [PREGUNTA] Equipo de referencia y fps (decisión 12): las cifras son de una sola máquina de gama alta.
3. [PREGUNTA: aplicada la recomendada] Presupuesto de 6,7 ms por fotograma para el paso en el hilo principal (lectura de C8).
4. [PREGUNTA] Tolerancia de los viajes cortos (C2): sin cifra aprobada.
5. [PREGUNTA] ¿Se adopta el crédito de tiempo para C2 (propuesta nueva de este spike)?
6. [PREGUNTA] ¿El cierre del día puede verse un paso (o unos fotogramas) por detrás con un hilo propio?
