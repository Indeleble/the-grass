---
titulo: Spike — bucle y coste por paso (SP-2) y almacenamiento de entidades (SP-3)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/agua-nucleo.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/30-investigacion/spike-numeros-deterministas.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: SP-2 y SP-3 de vision-general.md (fase 2 de /create-architecture), con el mismo banco; decisiones pendientes 1 a 3; conflictos C2, C5 y C8
resultado: pendiente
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

Base de spikes copiada: **v1.1**, parte `banco` (`BASE-VERSION.txt`). No se modificó la base.

## Resultados
Pendiente de medir.

## Preguntas abiertas
1. [PREGUNTA: aplicada la recomendada] Criterios y cargas de la tabla de métricas (sin usuario delante).
2. [PREGUNTA] Equipo de referencia y fps (decisión 12): las cifras son de una sola máquina de gama alta.
3. [PREGUNTA: aplicada la recomendada] Presupuesto de 6,7 ms por fotograma para el paso en el hilo principal (lectura de C8).
4. [PREGUNTA] Tolerancia de los viajes cortos (C2): sin cifra aprobada.
