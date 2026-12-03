---
titulo: Manifiesto de control
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
  - docs/40-decisiones/adr-0005-azar-determinista.md
  - docs/40-decisiones/adr-0006-entidades.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
  - docs/40-decisiones/adr-0008-rejilla-del-terreno.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0010-publicacion-a-la-vista.md
  - docs/40-decisiones/adr-0011-presentacion-sin-godot.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/capas.md
  - docs/20-arquitectura/rendimiento.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
---

# Manifiesto de control

> **Versión del manifiesto:** 2026-12-03c (las historias guardan esta versión; `/story-readiness` detecta las escritas con reglas antiguas). Cambios en «Cambios por versión», al final.
> **ADRs incluidos (16, todos aprobados):** 0001 a 0013, 0016, 0022 y 0023 · **ADRs fuera:** ninguno de los escritos · **Regenerar con:** `/create-control-manifest actualizar`
> Documento derivado: no se edita a mano. El porqué de cada regla está en su ADR. Las «Notas posteriores» de cada ADR mandan sobre su texto antiguo.
> «A-0004» = ADR-0004; «D5» = punto de su Decisión; «nota» = nota posterior.

## Globales

### Enlaces (no se repiten aquí)
- Premisas: `CLAUDE.md` (arquitectura, datos y mods, calidad, definición de hecho).
- Reglas por carpeta: `.claude/rules/` (`simulation.md`, `codigo.md`, `data.md`, `game.md`, `tests.md`, `docs.md`, `shell.md`, `sesiones.md`, `assets.md`, `production.md`).
- Formato del caso «datos» de `data.md`: lo decidió A-0007 (**JSONC + JSON Schema 2020-12**).

### Alcance y puerta (decisiones del usuario, 2026-12-02)
- **Puerta parcial:** se pueden abrir las épicas de la **Base**; los ADR de Núcleo siguen en paralelo (revisión, decisión 7).
- **Mods en el MVP:** solo el registro de contenido con parches y la frontera de `ModApi`, **sin cargador** (revisión, decisión 6; `capas.md`).
- **Sin ADR aprobado no se programa:** rutas (0014), índices y asignación (0015), render (0017–0019), canales (0020), mods (0021). Este manifiesto no tiene reglas propias de ellos (`CLAUDE.md`).

### Convenciones de nombres
- C#: las que fija `.editorconfig` (namespaces por archivo, `using` fuera del namespace, llaves obligatorias, CA1502 como error).
- Proceso del bucle: ID de texto estable `<sistema>.<proceso>` (A-0002 D4). Propósito de azar: `<sistema>.<propósito>` (A-0005); los de mods, `mod:<id>/<nombre>`.
- Datos: IDs ASCII en minúsculas y `_`; unidad en el nombre del campo; `_mundo` al final, tras la unidad (A-0007).

### Librerías aprobadas
- **JsonSchema.Net 7.4.0**, solo en `TheGrass.Content`; única dependencia externa del producto (A-0007). Comprobar versión, API y licencia antes de la primera historia de datos (A-0007, nota).
- **xUnit** en tests (A-0011, `capas.md`). **GodotSharp** solo en `Game` y `WaterGpu` (A-0001 D13).
- BCL para lo demás: xxHash64 propio (A-0005), compresión `System.IO.Compression` (A-0012), `System.Reflection.Metadata` en el test de arquitectura (A-0004).
- Sin ECS (A-0006). Terrain3D no tiene ADR que lo apruebe (pendiente A-0017). Cualquier otra dependencia, se pregunta.

### Referencias entre ensamblados
| Ensamblado | Puede referenciar | Nunca |
|---|---|---|
| `TheGrass.ModApi` | BCL | Godot, `Simulation`, `Presentation`, `Game` |
| `TheGrass.Simulation` | `ModApi`, BCL | Godot, `Content`, `Presentation`, `WaterGpu`, `Game`, JsonSchema.Net, librerías de ECS |
| `TheGrass.Content` | `Simulation`, `ModApi` (tipos), JsonSchema.Net | Godot, `Presentation`, `Game`, `WaterGpu` |
| `TheGrass.Presentation` | `Simulation`, `ModApi` | Godot, `Content`, `Game`, JsonSchema.Net |
| `TheGrass.WaterGpu` | `Simulation` (contrato), GodotSharp | `data/`, reglas de juego |
| `TheGrass.Game` | todos los anteriores, GodotSharp | — |
| `tools/SimCli` | `Simulation`, `Content`, `Presentation` (solo normalizar la semilla) | Godot, `WaterGpu` |

Fuentes: `capas.md`; A-0001 D13, A-0007, A-0009 D7, A-0011 y su nota. `src/Content`, `src/Presentation`, `src/WaterGpu`, `tests/Presentation.Tests` y `tools/SimCli` no existen todavía: los crea la primera historia que los use, con permiso del usuario.

### Presupuestos de rendimiento
Todos medidos o fijados en una sola máquina (portátil i7-13700HX, RTX 4070 Laptop). **Sin presupuesto aprobado** para el fotograma completo ni para la memoria total y de GPU (R-04, `rendimiento.md`). Las cifras por sistema están en su sección.

### APIs de Godot y del motor sin verificar
- Modelo de hilos de render: el `RenderingDevice` principal puede exigir `RenderingServer.CallOnRenderThread` — A-0001 (nota, M1).
- Hilo en que llega la retrollamada de `BufferGetDataAsync` y tamaño del búfer de transferencia — A-0001 (nota, M2), A-0010.
- Driver por defecto en Windows; los sombreadores de cómputo exigen Forward+ o Mobile (esto sí confirmado) — A-0001 (nota, M3).
- Biblioteca de clases con GodotSharp que compila sombreadores desde texto; otra marca de GPU — A-0001.
- Hilo .NET propio con Godot mono al cerrar o recargar la partida — A-0002.
- JsonSchema.Net y sus transitivas dentro de Godot mono y del juego exportado; `data/` fuera del `.pck` — A-0007.
- Vectores dorados de `DetMath` y del azar en otra CPU x64, en ARM64 y en el juego exportado — A-0004, A-0005.
- Terrain3D con 4.7.2 mono (importación, `update_maps`, colisión, altura en centro o vértice) — A-0008, A-0009.
- Ruta de la carpeta de datos del jugador — A-0012. `Presentation` (net8) enlazada desde `Game` — A-0011.

---

## TheGrass.Simulation — Base
Bucle, comandos, azar, números, entidades, registro de contenido, geometría, publicación, guardado y hash, estado de la partida.

### Obligatorio

**Bucle, fases y orden**
- **Paso de mundo de 60 s** (`paso_mundo_s`, en `data/`, se guarda con la partida, los mods no lo parchean); contador `long`; fecha y hora derivadas en enteros y `Ratio`; `pasos_por_s_max` = 2.400 — fuente: A-0002 D1
- **Fases del paso fijas:** 1 comandos, 2 procesos por paso, 3 diarios y diferidos, 4 suscriptores externos (solo leen y emiten), 5 reloj y clima, 6 avisos, 7 publicación y hash — fuente: A-0002 D2
- **Cada proceso declara un `ProcessDescriptor`** con ID estable, fase, cadencia, antes/después y ancla opcional; orden topológico con desempate ordinal; ciclo, ID inexistente o ancla doble fallan al arrancar — fuente: A-0002 D4
- **Un proceso escribe solo el estado de su sistema**; lo ajeno se pide por comando — fuente: A-0002
- **Los procesos por paso aplican `StepSeconds`**; solo los diarios usan la diferencia de días naturales; cada proceso diario declara su método de integración — fuente: A-0002 D5
- **El paso diario diferido corre en p + R** con la lámina pedida en p; el diferido pendiente es estado — fuente: A-0002 D5
- **Todo paralelismo usa `IPartitionRunner`** con particiones definidas por los datos; lo que cruza particiones va a un búfer por partición y se combina en orden de partición; los conflictos se resuelven por clave — fuente: A-0002 D6
- **Entre hilo principal e hilo de simulación solo cruzan colas o intercambios seguros**; una excepción del hilo de simulación detiene el ejecutor y se muestra — fuente: A-0002 D7
- **El ejecutor en línea (SimCli, tests) y el de hilo propio dan el mismo hash** — fuente: A-0002 D7
- **Tope de pasos autorizados sin terminar** T = máx(1, ⌈2 × pasos_por_s / 60⌉); el ejecutor para tras un paso con aviso crítico nuevo — fuente: A-0002 D8
- **Crédito de tiempo y viaje encadenado:** el crédito del colono es estado (ms), no supera un paso; los traspasos siguientes del viaje se emiten con su instante dentro del paso siguiente — fuente: A-0002 D10

**Comandos**
- **El estado de otro sistema cambia solo por comando** — fuente: A-0003
- **Comando = `readonly record struct` inmutable sin lógica**, en el namespace de su dueño, con `ICommand<TOwner>`, ID de texto, versión y códec a mano sobre el escritor canónico — fuente: A-0003 D1, D11
- **Validar forma al emitir y estado al aplicar (el dueño)**; `Validate` no muta, `Apply` no falla; se aplica entero o nada — fuente: A-0003 D2, D6
- **Una sola cola ordenada por (paso, etapa, instante, origen, emisor, secuencia)**; etapas `Terrain` y `General`; origen jugador → sistemas → mods; instante ≠ 0 solo en tipos `ITimedCommand` — fuente: A-0003 D3, D4
- **Emisión en orden determinista**; cada emisor tiene su `ICommandSink` y su contador de secuencia guardado — fuente: A-0003 D4, D10
- **Cantidades de comando en `long` de unidad mínima y referencias como IDs** — fuente: A-0003
- **Recursos es el dueño único de las cantidades**; rechaza toda entrada o salida sin tipo o cuyo emisor no sea su dueño declarado; dos dueños del mismo par fallan al arrancar — fuente: A-0003 D6, D10
- **Las interfaces de escritura entre dueños se inyectan solo en manejadores** — fuente: A-0003 D6
- **Todo comando del jugador nacido de una vista previa lleva huella**; si no coincide se rechaza entero — fuente: A-0003 D7
- **Solo se registran las órdenes del jugador**, con su resultado; los rechazos de sistemas se cuentan por tipo y emisor — fuente: A-0003 D5
- **Las órdenes entran por el buzón del jugador**; un lote no se parte entre pasos — fuente: A-0003 D8

**Números**
- **Toda cantidad que se conserva o acumula es `long`** en cm³ (sólidos), g, 0,1 L (agua) o ms; aritmética `checked`; intermedios en 128 bits — fuente: A-0004 D1, D2
- **Factores no enteros como `Ratio`**; k = 1461/240 con `RationalAccumulator`; su resto es estado, entra en hash y guardado; ninguna división pierde el resto — fuente: A-0004 D3
- **Los reales son `double`**; exp, log, seno, coseno y potencias pasan por `DetMath`, con dominio declarado y vectores dorados bit a bit — fuente: A-0004 D5–D7
- **Única exención a la prohibición de `float`:** el caudal por cara del agua en `float32`, solo como almacén (lista nominal y cerrada de tipos en el test; ampliarla exige decisión del usuario) — fuente: A-0004 y A-0001 (notas 2026-12-02)
- **Reducciones de `double` en orden fijo de particiones**; `double` → entero solo con la función que comprueba el rango; ningún `NaN` ni infinito en el estado — fuente: A-0004 D9, D10
- **Cambiar un bit de `DetMath` o de una distribución sube `DetMath.Version`** y exige aprobación del usuario — fuente: A-0004 D11

**Azar**
- **Azar por clave sin estado:** xxHash64 (propio, solo `ulong`, con vectores oficiales) e índice con SplitMix64; `KeyedRandom` inyectado, nunca estático — fuente: A-0005
- **Clave = propósito + tres palabras:** IDs de contenido como hash de su texto, entidades por su id, tiempo como entero; dos hashes iguales fallan al arrancar — fuente: A-0005
- **Cada propósito se declara una vez y no cambia de significado** (si cambia el algoritmo, `<nombre>@2`) — fuente: A-0005
- **Probabilidades de datos con `Chance` en enteros**; elección ponderada en orden fijo; rechazo con máximo de intentos de `data/` — fuente: A-0005, A-0004 D8

**Entidades**
- **Tablas propias:** columna `Id` estrictamente creciente, contador por tabla que se exporta; el id no se reutiliza; toda referencia guardada es el id — fuente: A-0006 D1, D3
- **Los ids son `long`, también en las interfaces entre sistemas** (el `int EntityId` orientativo de A-0016 se lee `long`) — fuente: A-0006 D1; decisión del usuario, 2026-12-03
- **Bajas marcadas y compactadas en orden** antes de acabar el proceso; recorrido siempre por fila ascendente — fuente: A-0006 D5, D6
- **Reglas como funciones puras sobre `ref`/`in` de structs**; el proceso es el adaptador — fuente: A-0006 D9
- **Paralelismo por bloques fijos de filas**; altas y bajas por búfer de partición — fuente: A-0006 D7
- **Índices siempre derivados:** fuera del hash y del guardado, con test «reconstruido = incremental» — fuente: A-0006 D3, A-0002 D11
- **Columnas de plantas y montones, solo `unmanaged`** — fuente: A-0006

**Contenido**
- **Tipos de datos, `ContentSet`, registro y hash viven en `Simulation`**; los IDs de texto se convierten a entero al cargar; el hash es SHA-256 del modelo tipado canónico — fuente: A-0007

**Publicación**
- **La vista solo lee publicaciones inmutables con número de paso**; tipos en `TheGrass.Simulation.Publication` — fuente: A-0010 D1, D3
- **Conjunto de 8 búferes con fusión:** la simulación nunca espera; estado se sobrescribe, trozos se unen, sucesos se concatenan — fuente: A-0010 D2
- **Cada dueño publica solo lo suyo** con `IStatePublisher`, fase 7, orden ordinal de ID, en la forma A (copia), B (inmutable por referencia), C (trozo con versión) o D (GPU) según cadencia declarada en `data/` y tamaño — fuente: A-0010 D3, D4
- **El hash es el mismo con y sin publicación y con cualquier `ViewInterest`** — fuente: A-0010 D8
- **`PathVertex` y toda posición publicada en enteros de milímetro** (`int32` desde la esquina (0, 0)) — fuente: A-0010 (notas 2026-12-02), A-0016 D2

**Hash**
- **Todo sistema con estado implementa `IHashableState` en su primera historia**, con test de doble ejecución — fuente: A-0002 D11
- **Entra todo lo que influye en el futuro** (estado, cola, secuencias, restos, créditos, entradas y resúmenes del agua, `DetMath.Version`); sistemas por ID ordinal, entidades por id, rejillas por índice; escritor canónico; xxHash64 por sistema y total — fuente: A-0002 D11
- **Alcance del hash:** con `CpuWaterSolver`, mismo hash en todos los equipos como **objetivo** (pendiente de medir); con GPU, solo misma máquina y mismo solver; el hash por sistema solo aísla a los que no leen el agua; cargar un guardado es exacto en cualquier equipo — fuente: A-0001, A-0002, A-0004, A-0013 (notas 2026-12-02)

**Guardado**
- **Todo sistema con estado implementa `ISavableState`** (solo lo suyo) con `StateVersion` y test exportar → importar en su primera historia — fuente: A-0012 D1
- **Lo exportado más la cabecera reconstruye lo que entra en el hash**; contenido como ordinal sobre una lista de IDs de texto — fuente: A-0012 D1, A-0006 D8
- **Guardar solo en frontera de paso**; `CaptureForSave` solo copia; segundo plano y congelado dan los mismos bytes crudos — fuente: A-0012 D2, D9
- **La lectura del agua al guardar la atiende el hilo principal**, desde la cola del agua; el hilo de simulación no llama al solver de GPU — fuente: A-0002 D7, A-0012 D2; decisión del usuario, 2026-12-03
- **`ImportState` valida y rechaza; `RebuildDerived` reconstruye**; la carga construye un mundo nuevo y solo sustituye si termina bien; se comprueba el hash del pie y se entra En pausa a 1x — fuente: A-0012 D1, D13
- **Formato:** cabecera, secciones en orden de `SystemId`, bloques de 4 MB con xxHash64, Deflate `Fastest`, índice al final; escritura en temporal y renombrado; `Simulation` recibe un `Stream` — fuente: A-0012 D3, D4, D7, D8
- **Mandan sobre `data/`:** calendario, `paso_mundo_s`, `subpasos_por_dia_natural` y R — fuente: A-0012 D3
- **ID ausente:** alias de migración o rechazo con la lista — fuente: A-0012 D11
- **El guardado registra mods con versión y orden**; su estado va en `mod:<id>` — fuente: A-0012 D12, `CLAUDE.md`
- **Orden de implementación:** exportar, importar e ida y vuelta desde la primera historia; en el MVP, escritura a disco con el guardado mínimo; el formato puede cambiar sin compatibilidad hasta el vertical slice — fuente: A-0012 D10, Migración y notas 2026-12-03
- **Guardado mínimo del MVP en modo congelado:** se acepta su parada (~0,5 s a 4 km), con «Guardando…» visible antes de la parada; la parada ≤ 50 ms y la copia en segundo plano (G-2) se exigen desde el vertical slice — fuente: A-0012 D9 y nota 2026-12-03; decisión del usuario

**Geometría (`Simulation.Geometry`, `Simulation.Preview`)**
- **Posiciones horizontales públicas en `Mm2`, alturas `int32` en 0,1 mm; decisiones discretas en enteros exactos** (`long`/`Int128`); derivados con `+ − × ÷` y `Sqrt`, redondeados con `GeoRound` — fuente: A-0016 D2
- **Trazos = rectas y arcos (flecha entera)**; solo nodos y tramos con sus primitivas son estado; lo demás de la red es derivado — fuente: A-0016 D3
- **Uniones en forma canónica con lista de vértices compartida** — fuente: A-0016 D4
- **Formas a celdas o caras solo con `GridResolve`** (E1 semiabierta, supercubierta, E2 4-conexa; diagonal apagada hasta A-0020) — fuente: A-0016 D5
- **Un evaluador puro por dueño de plano**, que solo recibe interfaces de lectura; lo llaman el manejador (`CanApply`) y la vista previa; huella solo de la parte estructural; todo lo que lee está publicado — fuente: A-0016 D8
- **Límites y tolerancias de `data/`, convertidos a enteros al cargar** — fuente: A-0016

### Prohibido
- **Nunca Godot ni tipos del motor**; la simulación no conoce velocidades, fps ni opciones: el planificador es de `Presentation` — fuente: A-0001, A-0002 D8
- **Nunca llamar a Godot, al `RenderingDevice` o al solver de GPU desde el hilo de simulación** — fuente: A-0002
- **Nunca leer reloj, fps, número de hilos o velocidad dentro de un paso** — fuente: A-0002
- **Nunca `Parallel.For` con estado por hilo, `AsParallel` ni `Task` con continuaciones dentro de un paso**, porque el hash dependería del reparto — fuente: A-0002, A-0004 D9
- **Nunca partir un paso ni repartir un paso diario en varios** (salvo el diferido declarado) — fuente: A-0002
- **Nunca emitir comandos o avisos directamente desde una partición** — fuente: A-0002
- **Nunca resolver por «el primero que llega» ni por el orden de un contenedor, de registro o de carga** — fuente: A-0002, A-0003, A-0006
- **Nunca aplicar un comando en el paso en que se emite ni desde dentro de otro** — fuente: A-0003
- **Nunca `float`, referencias a objetos, tiradas ni reloj real dentro de un comando** — fuente: A-0003
- **Nunca deshacer en la simulación**, porque el mundo no es reversible; **nunca registrar comandos de sistemas o mods** — fuente: A-0003 D9, D5
- **Nunca `float` ni `MathF`** (salvo la exención del caudal); **nunca `System.Math` trascendental, FMA, `System.Runtime.Intrinsics` ni `Vector<T>`**, porque cambian los bits entre equipos — fuente: A-0004 D5, D6 y nota
- **Nunca acumular cantidades conservadas en `double`; nunca mm³** (desborda a 8 km) **ni coma fija para los reales** (no cumple resolución) — fuente: A-0004
- **Nunca un generador con estado, `System.Random`, `Random.Shared`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount` ni `string.GetHashCode`** — fuente: A-0005
- **Nunca meter en una clave el entero de carga, una posición en lista o el tiempo real; nunca la misma clave e índice para dos decisiones** — fuente: A-0005
- **Nunca `Simulation` normaliza ni recorta el texto de la semilla**; llega ya recortado y normalizado a NFC por la capa de entrada — fuente: A-0009 D7, que manda sobre el «sin normalización» de A-0005 (decisión del usuario, 2026-12-03)
- **Nunca ECS (Arch, Friflo u otro)**, porque no garantiza el orden — fuente: A-0006
- **Nunca reutilizar un id, derivarlo de la fila o guardar una fila entre pasos; nunca *swap-remove* ni huecos reutilizados; nunca altas, bajas o compactación durante un recorrido o en una partición** — fuente: A-0006
- **Nunca escribir columnas de otro sistema ni recorrer `Dictionary`/`HashSet` de entidades** — fuente: A-0006
- **Nunca modificar el registro de contenido en partida ni usar IDs enteros entre ejecuciones** — fuente: A-0007
- **Nunca escribir en una publicación sellada o encolada; publicar nunca cambia estado, consume azar ni emite** — fuente: A-0010
- **Nunca meter presentación en el hash ni dejar fuera estado que cambie el futuro** — fuente: A-0002
- **Nunca guardar enteros de carga, filas, índices, cachés, publicaciones, estado de azar, fecha u hora ni datos del equipo** — fuente: A-0012
- **Nunca exportar o importar estado ajeno, cargar a medias o sustituir un ID ausente; nunca la copia o el hilo de guardado escriben estado** — fuente: A-0012
- **Nunca guardar como diferencias con el terreno generado** (ahorra < 1 %) **ni como semilla + registro de comandos** (cargar exigiría repetir la partida) — fuente: A-0012 D5, A-0003
- **Nunca `float` ni trascendentes en `Simulation.Geometry` ni en un evaluador; nunca decidir con ángulos o distancias de trascendentes; nunca Bézier ni splines como forma canónica** — fuente: A-0016

### Límites de rendimiento
- **Paso normal sin agua:** p99 ≤ 4 ms (1.000 colonos) — fuente: A-0002 P9
- **Cierre del día:** ≤ 50 ms de simulación (fases 3 y 5, 10⁵ plantas) **más** ≤ 10 ms de publicación (fase 7), separados — fuente: A-0002 y A-0010 (notas 2026-12-02)
- **Publicación por paso:** objetivo ≤ 0,3 ms p99 con 1.000 colonos — fuente: A-0010
- **Guardado (provisional), 4 km / 8 km:** archivo ≤ 150 / 300 MB; parada ≤ 50 / 250 ms y segundo plano ≤ 2 / 6 s (desde el vertical slice); carga ≤ 5 / 15 s — fuente: A-0012 y nota 2026-12-03
- **Datos:** 2 s para cargar y validar el juego base y 500 ms por mod (a confirmar) — fuente: A-0007

---

## TheGrass.Simulation — Núcleo
Rejilla, generación, agua y humedad, clima y microclima, avisos (parte de simulación).

### Obligatorio

**Rejilla del terreno**
- **Celda de 2 m** (`CellSizeMm` constante en código, con comentario); índice por filas = orden canónico; los comandos llevan celdas o milímetros — fuente: A-0008 D1 y nota
- **Alturas, espesores y cotas en `int32` de 0,1 mm**; volumen = diferencia × área en cm³ en `long` — fuente: A-0008 D2
- **Columna = base densa inmutable (tres arreglos paralelos) + pila dispersa**; techo de la capa y del fondo derivados con las fórmulas de D3 — fuente: A-0008 D3
- **Capas dispersas como tablas de clave natural ordenadas**; trozo común de 16 × 16 — fuente: A-0008 D5, D9
- **`TerrainGrid` es el único dueño**; se lee por `ITerrainReader`; `ITerrainEditor` solo en manejadores; cambia solo en la fase 1 (cota y columna en etapa `Terrain`) — fuente: A-0008 D7, D8
- **Al cerrar la fase 1 se publica el `TerrainChangeSet`** en orden canónico; de él salen `ElevationEdits` y `ChannelEdits` — fuente: A-0008 D7
- **Sustrato en exportación y hash como ordinal de su ID de texto** — fuente: A-0008 D3, D11
- **Una capa por celda nueva declara dueño, forma, tipo y MB** en la tabla de D9 o en su ADR — fuente: A-0008
- **Guardado: semilla + trozos editados enteros** (filtro F en altura) + capas dispersas; instantánea opcional solo ante cambio de generador — fuente: A-0008 D10, A-0012 D5, D6

**Generación**
- **Función pura de (semilla, tamaño, datos)**, mismo resultado con cualquier orden de trozos e hilos; fases por trozo sin leer otros trozos — fuente: A-0009 D1, D6
- **Bandas y terrazas sobre el eje del valle; F2 en cada paso del cauce** — fuente: A-0009 D2, D3
- **Remate en enteros, empates por índice, sin tocar celdas de pieza**; todo cambio queda en el registro de correcciones — fuente: A-0009 D5, D8
- **Pendientes comparadas con tangentes precalculadas; azar con propósitos `mapgen.*`** — fuente: A-0009 D6
- **Cambiar la salida con los mismos datos sube la versión del generador** y actualiza los hashes dorados en el mismo cambio — fuente: A-0009 D8
- **Parámetros `tec_*` en `data/`**; el agua asentada no entra en el hash del valle — fuente: A-0009 D11, D14

**Agua**
- **`IWaterSolver`, `WaterState`, planificador de subpasos y gemela `CpuWaterSolver` en `Simulation`**; entradas de cada paso en orden estable — fuente: A-0001 D13
- **Rejilla 2D explícita de 2 m en todo el mapa; edificios como obstáculo de cota; acequias como canal en las caras** — fuente: A-0001 D1, D3, D7
- **Agua en enteros de 0,1 L**; lo que sale de una cara es lo que entra en la otra — fuente: A-0001 D4
- **La gemela calcula en `double` con `DetMath` y redondea al guardar el caudal** — fuente: A-0004, A-0001 (notas)
- **Subpasos del paso k solo del resumen k − R**; si no ha llegado, se espera; **R = 8**, en `data/` — fuente: A-0001 D5 y nota
- **Agua = subfases 2a entradas, 2b paso, 2c publicación**, pedida por cola; la simulación puede ir hasta R pasos por delante — fuente: A-0002 D3, D7 y A-0001 (nota C1)
- **La gemela da el mismo hash con cualquier número de hilos**; todo cambio del núcleo se hace en gemela y GPU y pasa la equivalencia — fuente: A-0001
- **Se guardan lámina, caudales por cara, R resúmenes, láminas pendientes y entradas acumuladas** — fuente: A-0001 D16, A-0012 D2
- **R, α (0,85), trozo, cadencia de activación, presupuesto por fotograma y días de asentamiento en `data/`**; con α > 0,7 se rechaza un hietograma de menos de 1 h — fuente: A-0001 D8
- **Lámina para caminos con cadencia en `data/agua/`** (`cadencia_lamina_caminos_pasos`) — fuente: A-0010 D10

**Humedad y acuífero**
- **Núcleo de humedad solo con aritmética entera, igual rama a rama en C# y GLSL; GPU y gemela, mismo hash** — fuente: A-0013 D1
- **Unidad f = 0,1 L / 65 536**; los traspasos, en 0,1 L enteros, con resto por celda o tramo — fuente: A-0013 D3, A-0004 (nota 2026-12-01)
- **Un subpaso como mucho por paso, calendario función del número de paso**; `subpasos_por_dia_natural` (4) y `R_h` (20) en `data/` — fuente: A-0013 D2, D5
- **El cierre usa la foto de H pedida en p − R_h**; si no ha llegado, espera la lectura asíncrona — fuente: A-0013 D2, D8
- **Infiltración en dos clases** (tormenta como evento; lámina como tasa); el vertido del exceso va fundido en la entrada de lluvia — fuente: A-0013 D4
- **Tablas φ y ψ Q16 generadas con `DetMath.Exp`**, con vector dorado — fuente: A-0013 D5
- **Acuífero en CPU, `long`, balance exacto; descarga repartida en los pasos del día siguiente** — fuente: A-0013 D6
- **F7 por recolección** con límite de un cuarto — fuente: A-0013 D7
- **Capas derivadas, solo trozos sucios, calculadas por hidrología** y entregadas al solver — fuente: A-0013 D9

**Clima y microclima**
- **Celda de 8 m** (`lado_microclima_celdas` = 4, en `data/mundo/clima`, guardado); lectura sin interpolar; entradas como sumas enteras — fuente: A-0023 D1, D2
- **Radios como discos; ≥ 256 m sobre nivel de trozos**; sin trigonometría por celda — fuente: A-0023 D3
- **Capa de relieve derivada, con test «incremental = completo»** — fuente: A-0023 D4
- **Foto entera en la fase 5 del paso que cierra el día; entra en hash y guardado** — fuente: A-0023 D5, D6
- **Lluvia por paso desde la fracción acumulada Q16** (`IRainSource`, función pura); suma exacta; pesos `hietograma_pesos` en `data/` — fuente: A-0023 D7

**Avisos (simulación)**
- **Identidad, F2, escalada, registro de vivos e inundaciones en `Simulation`, con hash y guardado** — fuente: A-0022 D1, D7
- **Emitir = anotar en el búfer del paso con `IAlertSink`**; orden total fase → proceso → partición → llamada; solo hechos ocurridos — fuente: A-0022 D2
- **`avisos.resolver` (fase 6) único escritor de vivos**; `avisos.inundaciones` y `avisos.reinicio_estacion` (diferidos), del registro de inundaciones — fuente: A-0022
- **El registro de inundaciones se indexa por sitio y paso; el aviso de cada inundación lo enlaza la fase 6** (los procesos diferidos no asignan `AlertId`) — fuente: A-0022 D5; decisión del usuario, 2026-12-03
- **Lista e historial de avisos se guardan en `presentacion`**, fuera del hash; la sección de estado `avisos` lleva vivos, huellas e inundaciones — fuente: A-0022 D6, D7 y nota de A-0012; decisión del usuario, 2026-12-03
- **F2 en pasos enteros; tablas ordenadas; entidades por id y contenido por ordinal** — fuente: A-0022 D2, D3
- **Inundaciones incrementales** a partir de los sitios que entran y salen (los publica hidrología) — fuente: A-0022 D5
- **Catálogo en `data/avisos/`**; un crítico sin señal en el mundo no valida — fuente: A-0022 D1, D9

### Prohibido
- **Nunca otra rejilla del agua (8 m, refinado, red 1D) ni obstáculos como muro infinito** — fuente: A-0001, A-0008
- **Nunca usar un resumen distinto de k − R; nunca despacho indirecto; nunca leer el estado de trabajo del solver** — fuente: A-0001
- **Nunca que el reparto en fotogramas cambie núcleos o argumentos; nunca la tormenta entera en un paso con α > 0,7** — fuente: A-0001
- **Nunca guardar una altura en `float` o `double`; nunca exponer los arreglos de la rejilla con escritura; nunca modificar la base de la columna; nunca `Dictionary` o `GetHashCode` en caminos que afecten al resultado** — fuente: A-0008
- **Nunca reintentos ni errores al generar** (lo imposible lo rechaza la validación), **ni trascendentes en comparaciones, ni generador con estado o estático** — fuente: A-0009
- **Nunca drenaje FIFO tipo Barnes ni rotura sin protección** (descartados por medida) — fuente: A-0009
- **Nunca `float` en la humedad, tampoco en GPU; nunca descartar un resto; nunca otra foto de H ni lectura bloqueante de H en el cierre; nunca W leída del solver; nunca acuífero en `double`** — fuente: A-0013
- **Nunca subir `subpasos_por_dia_natural` para ganar precisión** (el error crece) **ni humedad como bloque de medianoche o en CPU** — fuente: A-0013
- **Nunca microclima por celda de 2 m ni interpolado en la simulación; nunca repartir la foto entre pasos; nadie lee la capa de relieve** — fuente: A-0023
- **Nunca lluvia como lámina × fracción en `double`; nunca entregar una tormenta de otro día; clima nunca escribe la entrada del agua** — fuente: A-0023
- **Nunca publicar previsiones ni márgenes en un aviso; un emisor nunca lee ni escribe el registro; nada que decida aparición o fin depende de reloj real, velocidad, opciones o `Presentation`** — fuente: A-0022
- **Nunca recalcular todas las inundaciones en cada evaluación ni resolver una publicación al emitirla** — fuente: A-0022

### Límites de rendimiento
- **Agua:** 4 ms de GPU por fotograma a 60 fps; 10 ms repartiendo una tormenta (en `data/`) — fuente: A-0001 D14
- **Humedad:** ≤ 2,5 ms de GPU por subpaso a 4 km, dentro del presupuesto del agua — fuente: A-0013
- **Memoria densa de la rejilla del terreno en CPU:** ≤ 128 MB (4 km) y ≤ 512 MB (8 km); el tope es solo de la rejilla — fuente: A-0008 D9 y nota 2026-12-03
- **Memoria del microclima:** presupuesto propio ≤ 40 MB con celda de 8 m; se mide en su primera historia y se revisa si se valora la celda de 4 o 2 m — fuente: A-0008 (nota 2026-12-03), A-0023
- **Hash de la rejilla:** objetivo ≤ 10 / 20 ms — fuente: A-0008 D11
- **Generación 4 km:** 60 s en total (5 generación, 5 vista, 50 asentamiento); pico ≤ 512 MB; hueco de cancelación ≤ 500 ms — fuente: A-0009 D12, D13
- **Microclima 4 km:** foto ≤ 6 ms en paralelo y ≤ 15 ms en un hilo (≤ 20 ms a 8 km, provisional); publicación ≤ 0,1 ms — fuente: A-0023 D5
- **Avisos (provisional):** `avisos.resolver` ≤ 0,005 ms vacío y ≤ 0,1 ms con 100 publicaciones; inundaciones ≤ 5 ms con 10⁵ sitios; etiquetas ≤ 8 MB a 4 km — fuente: A-0022

---

## TheGrass.Simulation — Funcionalidad
Terraformación, procesos, obras hidráulicas, riego, cultivos, ocio, inicio y fin. Valen además todas las reglas de la Base y del Núcleo.

### Obligatorio
- **Los planos de terraformación y obras hidráulicas usan su evaluador puro compartido**; el comando de acequias lleva la lista de caras ya resuelta (cadena conexa que la simulación valida) — fuente: A-0016 D3, D8
- **El cálculo del plano de terreno es incremental por tramo y da lo mismo que el completo** — fuente: A-0016 D9
- **Planos de acequias y zonas: un comando atómico; edificios: lote de comandos independientes** — fuente: A-0003 D6
- **Riego decide con la vista de humedad** (foto de H + aportes dispersos) — fuente: A-0013 D8
- **Cultivos leen en el cierre la H y la celda de microclima de ese día** — fuente: A-0013 D2, A-0023 D1
- **Las capas diarias propias de un sistema usan la forma y el trozo de la rejilla** (cultivos: clave natural por celda) — fuente: A-0006 D4, A-0008 D8

### Prohibido
- **Nunca transacciones entre comandos ni un plano de edificios como comando atómico** — fuente: A-0003
- **Nunca un validador ligero aparte de la regla real**, porque el jugador vería planos válidos que luego se rechazan — fuente: A-0016 D8

### Límites de rendimiento
- Sin presupuesto aprobado propio de esta capa (comparte los de la Base).

---

## TheGrass.Content

### Obligatorio
- **Es el único que lee `data/`**; entrega a `Simulation` un `ContentSet` tipado e inmutable — fuente: A-0007
- **JSONC con un JSON Schema por archivo, `$schema` y `version_esquema`** — fuente: A-0007
- **Validar al arrancar en tres pasos** (esquema, referencias, cruzadas en orden topológico), con todos los errores de un archivo en una pasada: `archivo:línea [clave] motivo` — fuente: A-0007
- **Migrar en memoria, sin reescribir archivos** — fuente: A-0007
- **Capas base y mods con `anadir`, `sustituir` y `parchear` (RFC 7396)**; se revalida el resultado y cada entrada guarda su origen — fuente: A-0007
- **Cada campo numérico declara `x-clase`; `_mundo` si y solo si es `mundo`; cada parámetro tiene un solo dueño (`x-duena`) y se cita por clave** — fuente: A-0007
- **Cantidades y fracciones convertidas desde el texto** sin pasar por `double`; si no son múltiplo de la unidad mínima, la carga falla — fuente: A-0004 D4

### Prohibido
- **Nunca lógica ni expresiones en `data/`; nunca hash sobre el texto de los archivos** — fuente: A-0007
- **Nunca TOML ni validación solo con la BCL** (no valida esquemas y para en el primer error) — fuente: A-0007

### Límites de rendimiento
- **Carga:** ver «Datos» en la Base — fuente: A-0007

---

## TheGrass.ModApi (API pública con versión)
La superficie la fija A-0021, sin escribir. En el MVP: registro de contenido con parches y la frontera; sin cargador.

### Obligatorio
- **Solo BCL; contratos públicos con versión** — fuente: `capas.md`, `CLAUDE.md`
- **Un mod solo emite comandos (origen Mod, emisor = su ID)**; los de una llamada se retienen hasta que termina bien — fuente: A-0003 D10
- **Un mod de código actúa como suscriptor de la fase 4**, ordenado por su ID: lee y emite — fuente: A-0002
- **Azar de mod solo por el servicio de la API**, con el prefijo `mod:<id>/` puesto por el juego — fuente: A-0005
- **Estado de mod por el gancho de guardado** (sección `mod:<id>`, dentro del hash) — fuente: A-0012 D12
- **Avisos de mod:** tipos declarados en datos y emisión en fase 4 limitada a sus tipos — fuente: A-0022 D9
- **`paso_mundo_s` y `pasos_por_s_max`, solo lectura** — fuente: A-0002
- **Mismas prohibiciones numéricas y de azar que `Simulation`** — fuente: A-0004, A-0005

### Prohibido
- **Nunca referenciar Godot ni `Simulation`** — fuente: A-0011, `capas.md`
- **Nunca exponer manejadores, interfaces de escritura, el solver, tablas, la rejilla interna ni la semilla en bruto** — fuente: A-0001, A-0003, A-0005, A-0006, A-0008
- **Nunca `float`** (sin exenciones aquí) — fuente: A-0004
- **Nunca JsonSchema.Net ni otro paquete externo** — fuente: A-0007
- **Nunca procesos de mod en las fases 2 y 3 en el MVP** — fuente: A-0002

---

## TheGrass.Presentation
C# sin Godot, probado en `tests/Presentation.Tests`.

### Obligatorio
- **Toda la lógica de interfaz vive aquí:** herramientas, cámara y gestos, curva de luz y destellos, capas, panel y lista, lista de avisos, opciones, pantallas — fuente: A-0011
- **Tiempo (`IRealTimeSource`) y entrada inyectados; tipos `System.Numerics`; datos de presentación tipados que entrega `Game`** — fuente: A-0011
- **Lee solo `ISimulationView` y la réplica; ordena solo por el buzón del jugador, un lote por gesto** — fuente: A-0011, A-0003 D8
- **El planificador de pasos (reloj inyectado) autoriza, pausa y reescala el tramo en curso**; `paso_real_max_s` solo se valida a ≥ 1x — fuente: A-0002 D8, D9
- **La réplica aplica todas las publicaciones en orden y es igual a la de una publicación completa; se devuelve cada búfer en cuanto sobra** — fuente: A-0010 D2, D4
- **Interpolación en funciones puras**, sobre la ruta publicada — fuente: A-0010 D7
- **Panel y lista de la misma publicación, texto como mucho a `refresco_panel_hz`; el cursor da el valor publicado, del mismo paso que el relleno** — fuente: A-0010 D5, D6
- **Capas Profundidad y Flujo y su cursor salen de la misma lámina**, pedida como mucho a `capa_agua_refresco_hz` — fuente: A-0010 D9
- **El punto resuelto se cuantiza a `Mm2` una sola vez; el fantasma se calcula en el hilo principal con `Simulation.Geometry`, incremental** — fuente: A-0016 D2, D6
- **La vista previa corre en su hilo (`IPreviewExecutor`, con versión en línea) sobre una `WorldCapture`**: una en vuelo y una pendiente; el resultado se recoge en `OnFrame` — fuente: A-0016 D7, A-0011 (nota)
- **Al confirmar se consulta la publicación más reciente**; si cambia lo estructural, no se envía — fuente: A-0016 D7
- **Guías, imán y su ancla son de aquí**; el comando lleva ids y milímetros — fuente: A-0016 D10
- **Lista, historial (con su tope), nuevo/visitado/descartado y F1 de avisos, a partir de los sucesos; se guardan en la sección `presentacion`** — fuente: A-0022 D6
- **Recorte y normalización NFC de la semilla**, compartidos con SimCli — fuente: A-0009 D7

### Prohibido
- **Nunca Godot, ni sus tipos; nunca `Content` ni JsonSchema.Net** — fuente: A-0011, A-0007
- **Nunca escribir en la simulación, tocar la cola, leer fuera de la vista ni tomar cerrojos de la simulación** — fuente: A-0011, A-0003, A-0016
- **Nunca `DateTime`, `Stopwatch` ni `Random` global** — fuente: A-0011
- **Nunca retener un span, array o publicación tras `Release`; nunca interpolar a través de una fusión o un salto** — fuente: A-0010
- **Nunca devolver a la simulación un valor calculado en `float`; nunca píxeles, `double` o muestras sin ajustar en un comando** — fuente: A-0010, A-0016
- **Nunca reimplementar reglas de construcción, límites de unión o resolución a celdas** — fuente: A-0016
- **Nunca entregar la vista previa por retrollamada fuera del hilo principal** — fuente: A-0016
- **Nunca decidir si un aviso es nuevo ni generar comandos al visitarlo o descartarlo** — fuente: A-0022
- **Nunca valores de diseño en el código** — fuente: A-0011, `CLAUDE.md`

### Límites de rendimiento
- **Fantasma** ≤ 2 ms p95 por fotograma; **captura** ≤ 0,5 ms; **consulta** p95 < 100 ms (provisionales) — fuente: A-0016

---

## TheGrass.WaterGpu

### Obligatorio
- **Solo `GpuWaterSolver : IWaterSolver` y sus sombreadores**; dispositivo principal, núcleo fusionado, despacho directo — fuente: A-0001 D2, D13
- **Recibe todo por la interfaz, en orden estable y en enteros** — fuente: A-0001, A-0013 D9
- **Todo cambio del núcleo, a la vez en gemela y GPU, con equivalencia** (agua: tolerancia; humedad: mismo hash) — fuente: A-0001, A-0013
- **Foto de H y sumas, solo con lectura asíncrona** — fuente: A-0013 D8
- **Listas de trozos activos de capacidad fija, sin desbordar** — fuente: A-0001

### Prohibido
- **Nunca leer `data/`, calcular capas derivadas, decidir subpasos, ordenar entradas ni contener balance** — fuente: A-0001, A-0013
- **Nunca despacho indirecto, un segundo dispositivo o una biblioteca de cómputo ajena** — fuente: A-0001
- **Nunca el vertido de la lluvia pendiente como despacho aparte** — fuente: A-0013

### Límites de rendimiento
- Los del agua y la humedad (Núcleo) — fuente: A-0001 D14, A-0013

---

## TheGrass.Game — Presentación (Godot)

### Obligatorio
- **Capa fina:** traduce eventos del motor a `IPresentationInput` y `IPresentationView` a nodos, render, audio y archivos — fuente: A-0011
- **Crea el solver de GPU y lo inyecta; enlaza `Content` con `Simulation` al arrancar** — fuente: A-0001 D13, A-0007
- **Todas las llamadas al solver de GPU desde el hilo principal**, atendiendo la cola del agua; el principal nunca espera bloqueado a la simulación sin atenderla — fuente: A-0002 D7
- **Toma y devuelve las publicaciones; sube trozos al render con tope por fotograma** (valor de A-0017) — fuente: A-0010
- **El agua visible se dibuja desde las texturas del solver** — fuente: A-0010 D9
- **Entrega `CameraFrame` cada fotograma; el picking va contra la rejilla, no contra la física** — fuente: A-0011
- **Recorta y normaliza la semilla (por `Presentation`) y genera en una tarea de fondo** — fuente: A-0009 D7, D12
- **Pone rutas y archivos del guardado y entrega un `Stream`**; `data/` va junto al ejecutable — fuente: A-0012, A-0007
- **Convierte milímetros a `float` solo al dibujar** — fuente: A-0010 (nota), A-0016 D1
- **Un sonido de aviso por paso; las marcas del mundo salen del estado de caminos, no de los avisos** — fuente: A-0022 D1, D8
- **Todo lo visible se verifica con captura revisada por el usuario** — fuente: A-0011, `game.md`

### Prohibido
- **Nunca lógica de decisión** (qué hace un gesto, qué valida una vista previa, cuántos destellos hay) — fuente: A-0011
- **Nunca el agua ni otra regla de juego en `Game`; nunca excepciones para que `Simulation` use Godot** — fuente: A-0001
- **Nunca leer la rejilla, las tablas o el estado de trabajo** — fuente: A-0008, A-0010
- **Nunca que su azar visual llegue a un comando o a la simulación** (puede proponer una semilla) — fuente: A-0005

### Límites de rendimiento
- **Coste de la simulación en el hilo principal** ≤ 0,5 ms por fotograma — fuente: A-0002 P9
- **En tormenta**, el agua hasta 10 ms; el resto (≥ 6 ms) para render e interfaz, sin medir — fuente: A-0002, A-0001 D14

---

## tools/SimCli

### Obligatorio
- **Sin ventana: ejecutor en línea con `CpuWaterSolver`**, mismo código de paso que el juego — fuente: A-0002 D7
- **Imprime hash total (y por sistema a petición), hash de `data/` y mods cargados; admite hash en cada paso** — fuente: A-0002 D11, A-0007, `tests.md`
- **Imprime los sucesos de aviso y los contadores de rechazos de comandos de sistemas** — fuente: A-0022 D2, A-0003 D5
- **Prepara la semilla igual que `Game`** (única razón para referenciar `Presentation`) — fuente: A-0009 D7, A-0011 (nota)

### Prohibido
- **Nunca Godot ni `WaterGpu`** — fuente: `capas.md`

### Límites de rendimiento
- Sin presupuesto aprobado; la gemela es lenta (soak largo a 4 km sin resolver, A-0001, pregunta 4).

---

## tests (`Simulation.Tests`, `Presentation.Tests`)

### Obligatorio

**Test de arquitectura** (se amplía el existente)
- **Sin Godot en `Simulation`, `ModApi` y `Presentation`; `Simulation` y `ModApi` sin `Presentation`; `ModApi` sin `Simulation`** — fuente: A-0011
- **Sin `float`, `MathF`, miembros prohibidos de `System.Math`, intrínsecos ni `Vector<T>`** en `Simulation` y `ModApi` (metadatos e IL), con la única lista cerrada del caudal — fuente: A-0004 y nota
- **Sin `Random`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount` ni `string.GetHashCode`** — fuente: A-0005
- **Sin JsonSchema.Net ni `Content` en `Simulation`, `ModApi` y `Presentation`; sin ECS** — fuente: A-0007, A-0006
- **Interfaces de escritura (incluida `ITerrainEditor`) solo en manejadores; comandos sin mutables, `float` ni referencias** — fuente: A-0003, A-0008
- **Sin `float` ni trascendentes en `Simulation.Geometry`; evaluadores solo con interfaces de lectura** — fuente: A-0016

**Determinismo, por sistema y global**
- **Doble ejecución, 1 frente a N hilos, ejecutor en línea frente a hilo propio y varias velocidades y pausas: mismo hash** — fuente: A-0002
- **Continuidad:** N pasos = N/2 + guardar + cargar + N/2 — fuente: A-0012, A-0002 D11
- **Lista dorada del orden de procesos y test de ciclo** — fuente: A-0002 D4
- **Vectores dorados:** `DetMath`, distribuciones, xxHash64/SplitMix64 y claves, hashes del valle, tablas φ/ψ, arcos y ajuste de trazo — fuente: A-0004, A-0005, A-0009, A-0013, A-0016
- **«Reconstruido = incremental»** en todo derivado — fuente: A-0006, A-0008, A-0016, A-0023
- **Códec de cada comando (ida y vuelta) y repetición desde el registro** — fuente: A-0003
- **Balance exacto** de agua, humedad, tierra y masa, con igualdad — fuente: A-0001, A-0004, A-0013
- **GPU frente a gemela** dentro de la tolerancia (IoU ≥ 0,997; ≥ 0,99 con obstáculo) — fuente: A-0001
- **Vista previa = aplicación:** misma evaluación y huella con lectores de captura y de estado — fuente: A-0016
- **Datos:** cada archivo pasa su esquema; `x-clase` y `_mundo` concuerdan; sin claves repetidas — fuente: A-0007
- **`/soak-test` con semilla fija** sin deriva de coste, hash ni memoria — fuente: A-0002, A-0006, `CLAUDE.md`

### Prohibido
- **Nunca que `Presentation.Tests` necesite Godot** — fuente: A-0011
- **Nunca copiar un prototipo a `src/`:** se reescribe con TDD — fuente: A-0001, A-0009, `codigo.md`

### Límites de rendimiento
- Los presupuestos de coste se miden fuera de la integración continua en la máquina de referencia — fuente: A-0016, `rendimiento.md`

---

## Preguntas abiertas
Contradicciones o huecos entre ADR detectados al redactar. Los ADR no se han tocado desde aquí. Los números se conservan.

1. Cerrada (decisión del usuario, 2026-12-03). **Normalización de la semilla:** manda A-0009 D7; la entrada normaliza a NFC y `Simulation` no.
2. [PREGUNTA] **Qué expone `ModApi`.** A-0004 y A-0005 dicen que `ModApi` expone `DetMath`, `Ratio` y el azar, pero `ModApi` no referencia `Simulation` (A-0011, `capas.md`). Los tipos tendrían que vivir en `ModApi` o ser interfaces suyas. Pendiente de A-0021.
3. Cerrada (decisión del usuario, 2026-12-03). **Lectura del agua al guardar:** la atiende el hilo principal (A-0002 D7).
4. Cerrada (decisión del usuario, 2026-12-03). **Lista e historial de avisos:** en `presentacion` (A-0022 D6; nota posterior de A-0012).
5. Cerrada (decisión del usuario, 2026-12-03). **`AlertId` de una inundación:** el registro de inundaciones va indexado por sitio y paso; la fase 6 enlaza el aviso.
6. Cerrada (decisión del usuario, 2026-12-03). **Tipo del id:** `long` (A-0006 D1).

## Cambios por versión
- **2026-12-03c:** dos reglas de las decisiones del usuario del 2026-12-03: guardado mínimo del MVP en modo congelado con parada aceptada (Base) y presupuesto propio de memoria del microclima, con el tope de 128 MB solo para la rejilla (Núcleo).
- **2026-12-03b:** cerradas las preguntas 1, 3, 4, 5 y 6 con las decisiones del usuario del 2026-12-03. Reglas nuevas en la Base (ids `long`; lectura del agua al guardar en el hilo principal) y en el Núcleo (enlace del aviso de inundación en la fase 6; lista e historial en `presentacion`); precisada la de la semilla (NFC en la entrada). Queda abierta la 2 (A-0021).
- **2026-12-03:** primera versión, a partir de los 16 ADR aprobados.
