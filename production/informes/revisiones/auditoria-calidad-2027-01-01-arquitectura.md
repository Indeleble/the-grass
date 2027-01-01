---
titulo: Auditoría de calidad 2027-01-01, arquitectura
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/20-arquitectura/capas.md
  - docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md
  - production/stories/montaje/historia-014-retirar-subscriberphase.md
---
# Auditoría de calidad 2027-01-01: arquitectura

Sesión `r1306-auditoria-arquitectura`, solo lectura. Contrasta `src/` y `tools/SimCli` con CLAUDE.md, los ADR aprobados, el manifiesto de control (2026-12-12b) y `capas.md`.

**Cómo se ha hecho:** búsquedas, lectura de los archivos citados y un script que saca las dependencias entre carpetas de los `using` y los nombres parciales. No se ha compilado ni pasado ningún test: los tests se citan por lo que dice su código.

**Resultado:** 0 serios, 2 medios, 9 menores. Los límites entre ensamblados se cumplen. Lo que no se cumple es el orden de capas dentro de `src/Simulation`, y no lo vigila nadie.

## 1. Nota por apartado

| Apartado | Nota | Motivo |
|---|---|---|
| Dependencias entre ensamblados | Cumple | Los `.csproj` siguen la tabla del manifiesto |
| Capas y ciclos en `src/Simulation` | **No cumple** | 21 carpetas dependen unas de otras en círculo (A1) |
| Capas y ciclos en Presentation y Game | En parte | Dos ciclos pequeños (A4) |
| Godot fuera de Simulation y ModApi | Cumple | Sin referencias; lo comprueban un test y un hook |
| Lógica de juego en Game o Presentation | Cumple, con un hueco | No he encontrado reglas de juego; Game alcanza el estado de trabajo (A2) |
| Determinismo en Simulation y ModApi | Cumple | Ver «Comprobado sin hallazgos» |
| Reloj en Presentation | En parte | Un `Stopwatch` prohibido (A3) |
| Valores de diseño en `data/` | En parte | Sin balance en el C# mirado; quedan valores de aspecto (A5) |
| Texto visible en `data/locale` | En parte | Avisos de error en inglés (A7) |
| Mods (solo ModApi, solo comandos) | Cumple | Falta retirar una vía antigua (A8); aún no hay cargador de código |
| Vigilancia automática | En parte | Ver el apartado 4 |

## 2. Hallazgos

### A1 (medio). Las carpetas de `src/Simulation` forman un círculo de 21
`capas.md:73` dice que una capa solo conoce las de abajo. Estas 21 se alcanzan todas entre sí: Commands, Entities, Geometry, HydraulicWorks, Indexing, Loop, MapGeneration, Mods, Preview, Publication, Resources, Roads, Routing, Saving, Session, Settlers.Lifecycle, Settlers.Needs, Vegetation, Water, World.Terrain y World.Terraforming.

**Consecuencia:** no cambia el resultado de la simulación. Ningún sistema de los 21 se puede entender, probar o separar sin los demás, y cada sistema nuevo puede añadir otro cruce sin que nada avise.

| Id | Cruce | Dónde | Arreglo propuesto | Esf. |
|---|---|---|---|---|
| A1a | Terrain → Water, por una constante | `World/Terrain/TerrainEditor.cs:6,203` | Llevar `MinLengthMm` a Terrain o Geometry | S |
| A1b | Water → Terraforming, por `StandingWall` | `Water/ClosedFaces.cs:3` | Llevar ese tipo a World.Terrain | S |
| A1c | Water y Terraforming → MapGeneration, por `Substrate` | `Water/SoilLayers.cs:5`; tipo en `MapGeneration/Substrate.cs:18` | Llevar el tipo a Content o Terrain | S-M |
| A1d | Lifecycle ↔ Needs | `Settlers/Lifecycle/SettlerAges.cs:3` | Poner `ISettlerAgeSource` donde ambas lo vean sin cruzarse | S |
| A1e | Geometry ↔ Terrain e Indexing | `Geometry/ChannelChain.cs:2`, `ChannelResolve.cs:4`, `ChannelWalker.cs:3`, `StrokeBand.cs:4`, `NetworkChunkIndex.cs:3`; vuelta en `Indexing/NearestSearch.cs:2` | Geometry no conoce a nadie: mover lo que use terreno o índices | M |
| A1f | Roads (Núcleo) → Terraforming (Funcionalidad), 16 archivos | `Roads/RoadPlan.cs:5`, `RoadNetwork.cs:5`, `BuildRoadHandler.cs:7`; puerto en `World/Terraforming/RoadWorkOrders.cs:111` | Definir `IRoadWorkOrders` y sus tipos en Roads o más abajo | M |
| A1g | Preview ↔ Roads y Terraforming | `Preview/IWorldReaders.cs:3,4` ↔ `Roads/BuildRoadHandler.cs:6`, `World/Terraforming/ConfirmWorkOrder.cs:8` | Separar los contratos comunes de los lectores de cada dueño; `DitchPlanEvaluator`, con su dueño (ADR-0016 D8) | M |
| A1h | Publication (Base) → Roads, Terraforming, Settlers y Session | `Publication/PublishedRoadNetwork.cs:5`, `PublishedEarthworks.cs:5`, `ColonistFrame.cs:3`, `GameStatePublication.cs:3` | Cada sistema define lo que publica en su carpeta | M |
| A1i | Saving ↔ Session, Loop y Entities | `Saving/SaveCoordinator.cs:4`, `Saving/LoadResult.cs:2` ↔ `Loop/SimulationWorld.cs:8`, `Entities/ContentRefColumn.cs:6` | Separar los contratos de guardado del coordinador | M |

Orden propuesto: primero el test de capas (M1), que congela lo que hay; luego A1a, A1b y A1d; el resto, cuando se toque cada módulo. `[PREGUNTA]` Antes de A1f hay que decidir si caminos es Núcleo o Funcionalidad: si se sube de capa, el cruce es legítimo y solo se corrige `capas.md`.

### A2 (medio). Game puede llegar al estado de trabajo y el test no lo ve
`GameSession.World` es público (`src/Simulation/Session/GameSession.cs:170`). Lo usan `src/Game/Valley/ValleyTools.cs:62` y `src/Game/SessionHost.cs:121`. `ArchitectureTests.cs:236` busca nombres de tipos en el texto, así que no detecta `game.Session.World`.
- **Consecuencia:** los dos usos actuales son inofensivos (el trabajo entre pasos y un contador impreso en pausa). Un uso futuro podría leer a medio paso o escribir sin comando, con los tests en verde.
- **Arreglo (S-M):** hacer `World` interno y dar a la vista una fachada con lo que necesita. Mientras, M3.

### Menores

| Id | Hallazgo | Dónde | Consecuencia | Arreglo | Esf. |
|---|---|---|---|---|---|
| A3 | `Stopwatch` en Presentation, prohibido por ADR-0011 y el manifiesto (línea 624). Es código de medida que va en el ensamblado del juego | `src/Presentation/View/RoadTileMeasurement.cs:48-71` | No afecta a la simulación; abre la puerta a más relojes | Usar `IRealTimeSource` o sacarlo del ensamblado | S |
| A4 | Ciclos Tools ↔ View ↔ Camera en Presentation y Terrain ↔ Valley en Game | `View/ValleyTerrainFeed.cs:2,29`, `View/WaterCeilingMirror.cs`; `Terrain/Terrain3DView.cs:5` ↔ `Valley/ValleyView.cs:5` | Como A1, a pequeña escala | Mover `BuiltWalls` y el tipo común a la carpeta de abajo | S |
| A5 | Valores de aspecto fuera de `data/` | `src/Game/Terrain/terrain_surface.gdshader:610-632`, `src/Game/Valley/Valley.tscn:13-16`, `src/Presentation/Tools/RoadShapePieces.cs:18` | Ajustar el aspecto exige tocar código, y un mod de datos no llega | Llevarlos a los datos de presentación | S-M |
| A6 | Valores técnicos repetidos: lado de trozo (16) en cinco archivos de C# y celda (2000 mm) en dos | `MapGeneration/ChunkRelief.cs:63`, `Water/GpuChannelRecords.cs:59`, `Saving/SaveHeaderCodec.cs:30`, `View/ValleyTerrainFeed.cs:80`, `Terrain/Terrain3DView.cs:22`; `Geometry/GridResolve.cs:11`, `StepGeometry.cs:33` | Cambiar uno y olvidar otro. El esquema fija el 16, y Terrain3DView y el guardado lo comprueban | Una constante por valor | S |
| A7 | Avisos al jugador en inglés escritos en el código. ADR-0026 R8 lo permite en errores técnicos; el del agua lleva `[PREGUNTA]` en la línea 149 | `src/Game/SessionHost.cs:156,192`, `src/Game/Text/GameTexts.cs:67` | Un jugador en español ve el fallo en inglés | Frase traducida más detalle técnico en inglés; el fallo de los propios textos sigue en inglés | S |
| A8 | `SubscriberPhase` sigue en el código, aunque ADR-0029 D6 la retira. Solo la usan tests | `src/Simulation/Loop/SubscriberPhase.cs`, `IStepSubscriber.cs` | Parece una segunda vía para mods | Hacer montaje 014 (`Lista`) y reapuntar TD-310, que cita ese archivo | S |
| A9 | Carpeta y namespace distintos | `src/Simulation/GameStatus/*` usa `TheGrass.Simulation.Session` | Confunde, y esconde la carpeta a cualquier test por namespace | Mover los archivos o cambiar el namespace | S |
| A10 | `MaxTries = 200` no dice por qué es un valor técnico | `src/Simulation/Preview/DitchMouths.cs:24` | No se sabe si es diseño o un tope interno | Justificarlo o llevarlo a `data/` | S |
| A11 | Documentos desfasados: dicen que WaterGpu y SimCli no existen | Manifiesto, línea 132; `capas.md:54-64` | Las historias citan un manifiesto anticuado | Regenerar el manifiesto; actualizar `capas.md` con el visto bueno del usuario | S |

## 3. Comprobado sin hallazgos
- **Ensamblados:** ModApi no referencia nada; Simulation, solo ModApi; Presentation no ve Godot; los mods de prueba, solo ModApi. SimCli usa Presentation solo por `SeedText`.
- **Azar, reloj y coma flotante** en Simulation y ModApi: búsqueda limpia, y un test lo comprueba sobre el código compilado.
- **Recorridos de `Dictionary` y `HashSet`:** los candidatos leídos ordenan la salida o no dependen del orden, entre ellos `WallSupport.cs:156`, `JunctionPlatform.cs:38`, `RoadWorkOrders.cs:344`, `WaterProcesses.cs:210` y `CommandQueueSaving.cs:187`. Los eligió una búsqueda aproximada: no garantiza que no haya otros.
- **Único `Parallel.For`:** `MapGeneration/ChunkRelief.cs:214`, permitido por ADR-0009 D6.
- **Órdenes del jugador:** van por `PlayerInbox`; Game no escribe estado.

## 4. Qué se vigila y qué no

| Regla | Quién la vigila | Hueco |
|---|---|---|
| Godot fuera de Simulation y ModApi | `ForbiddenReferencesTests`, hook `bloquear-godot-en-simulation.ps1`, `comprobar-premisas.ps1` | El hook no ve lo escrito desde la shell; el test sí lo detecta |
| Referencias entre ensamblados | `ForbiddenReferencesTests`, `ArchitectureTests` | Content, WaterGpu, SimCli y Presentation → WaterGpu |
| **Capas y ciclos entre carpetas** | **Nadie** | Todo |
| Reloj, azar, coma flotante | `ForbiddenNumericApiTests` | Presentation, Content y Game |
| Orden de `Dictionary` y `HashSet` | Nadie directamente; el soak lo vería tarde | Todo |
| Hilos y archivos en Simulation | Nadie | Todo |
| Estado de trabajo desde Game | `ArchitectureTests` | Acceso por miembros (A2) |
| Escritura solo en manejadores | `CommandRulesTests` | Mira constructores, no métodos (`Roads/RoadSectionsAgain.cs:105` recibe el puerto por método) |
| Valores de diseño en código | Nadie; solo la revisión | C#, escenas y sombreadores |
| Texto visible | `NoLiteralsInCode`, `NoLiteralsInScenes`, `NoTextInSimulation` | `OS.Alert` |
| Superficie de ModApi | `ModApiSurface*`, `ModApiReaderRules` | Ensamblados de mods ajenos: llegará con el cargador (ADR-0021 D3) |
| Manifiesto al día | Nadie | Todo |

## 5. Medidas para que no se repita, por orden de valor

| Id | Medida | Tipo | Cubre | Esf. |
|---|---|---|---|---|
| M1 | `FolderLayersTests`: capa de cada carpeta y lista de cruces aceptados que **solo puede encoger**; una carpeta sin capa asignada falla | Test | A1, A4 | M |
| M2 | Ampliar `ForbiddenReferencesTests` a Content, WaterGpu y SimCli, y vetar WaterGpu en Presentation | Test | Ensamblados | S |
| M3 | Ampliar el test de Game para que falle con `.Session.World` y otros miembros sensibles, con excepciones por archivo | Test | A2 | S |
| M4 | Pasar el escáner de reloj y azar a Presentation y Content, con excepciones por nombre (la coma flotante sí vale ahí) | Test | A3 | S |
| M5 | Prohibir en Simulation hilos, `Parallel`, `Task` y archivos, salvo una lista con nombres | Test | Determinismo | S |
| M6 | Ampliar `CommandRulesScanner` a campos, propiedades y métodos. Antes, decidir si un auxiliar de manejador puede recibir el puerto | Test | Comandos | S-M |
| M7 | Añadir `OS.Alert` al escáner de literales | Test | A7 | S |
| M8 | En `comprobar-premisas.ps1`, avisar sin bloquear de recorridos de `Dictionary`/`HashSet` y de constantes nuevas sin comentario | Script | Determinismo, A10 | M |
| M9 | Avisar si el manifiesto es anterior al último ADR aprobado o si falta un proyecto | Script | A11 | S |
| M10 | Activar IDE0130 (namespace igual a carpeta), primero como aviso | Analizador | A9 | S |

## 6. Para la principal
- Pasar A1-A11 a `hallazgos-abiertos.md`; A1 y A2, con historia. Al buscar en ese registro y en el de deuda no aparecían ni los ciclos ni el `Stopwatch`.
- Empezar por M1, M2 y M3: congelan el estado actual antes de mover nada.
- Decisiones del usuario: la capa de caminos (A1f) y el idioma de los avisos de error (A7).
