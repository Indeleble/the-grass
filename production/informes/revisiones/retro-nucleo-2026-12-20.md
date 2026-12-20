# Revisión independiente retroactiva: números exactos, rejilla del terreno, geometría compartida y bucle y hash

Sesión de solo lectura `r435-retro-nucleo`, 2026-12-20. Decisión del usuario del 2026-12-19 (revisar lo anterior a la norma, por riesgo); forma de «Revisión de código, siempre en dos pasos» (`.claude/rules/sesiones.md`). Primera revisión independiente de estos cuatro módulos.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1` sobre `src/Simulation/Numerics`, `src/ModApi/Numerics`, `src/Simulation/Hashing`, `src/Simulation/Time`, `src/Simulation/Loop`, `src/Simulation/Geometry`, `src/Simulation/World/Terrain` y `src/Simulation/Routing`: sin hallazgos en las ocho.
- Última batería: `production/informes/baterias/2026-12-19-bateria-b.md` (cc04f63f, PASS, 1878 + 9474). No he compilado ni pasado tests.
- No repito lo ya registrado: P-2 de `codigo-carga-2026-12-12.md` (diferido vencido en `DeferredDayState`), la revisión de `StrokeFitting` de `codigo-hidrologia-001-geometria-caminos-2026-12-12.md` ni TD-140/TD-141. `hallazgos-abiertos.md` no tenía nada de estos módulos.

## Qué he leído
- Entero: `ModApi/Numerics` (`Ratio`, `RationalAccumulator`, `DetMath`, `Distributions`, cantidades), `Simulation/Numerics`, `Hashing`, `Time`, `Loop` (`SimulationStep`, `SimulationWorld`, `ProcessSchedule`, `ProcessDescriptor`, `DailyScheduler`, `DeferredDayState`, `SubscriberPhase`, `PartitionRunner`, `PartitionBuffers`, `ThreadedSimulationRunner`), `Routing`.
- Geometría: entero `Predicates`, `GeoRound`, `IntegerAngle`, `GridResolve`, `Supercover`, `ArcSampling`, `ArcRadius`, `ArcFromTangent` (con `Exact` y `UInt256`), `Biarc`, `CurveModes`, `AxisQueries`, `Simplification`, `NetworkChunkIndex`, `StepGeometry`, `Stroke`; por partes `JunctionBuilder` (esquinas, cortes, plataforma), `JunctionElevation` (alturas, rampa, plano) y `StrokeFitting` (excursión final y bucle de tramos). Sin leer: `CompoundJunction`, `JunctionLimits`, `ChannelWalker`/`ChannelResolve`, `SharedVertexList`.
- Rejilla: `GridShape`, `CellIndex`, `FaceIndex`, `TerrainGrid` (con `Saving` y `Hashing`), `TerrainEditor`, `FaceChannels`, `FillStrata`, `ChunkRows`, `TerrainChangeRecorder`, `FootprintIndex`. Tests mirados: `DistributionsTests` (Weibull), `TerrainSavingTests` y `TerrainHashTests` (ocupación).

## Hallazgos

### S1 · serio · el cierre al paso (`NoWalking`) no entra en el hash ni en el guardado de la rejilla
- **Dónde**: `src/Simulation/World/Terrain/TerrainGridHashing.cs:21-29` (`LiveState` no lleva `_occupancy`), `TerrainGridSaving.cs:37-55` (no exporta ni importa ocupación) y `:58-66` (`RebuildDerived` solo rehace el bit de acequia). El bit lo escribe `TerrainGrid.SetNoWalking` (`TerrainGrid.cs:171-183`) desde los montones de tierra: `Stockpiles.OccupancyOf` (`World/Terraforming/Stockpiles.cs:148-152`) vía `StockpileCommands.cs:180-183` y `ApplySegmentHandler.cs:143,248`. `StockpilesSaving.RebuildDerived` (`StockpilesSaving.cs:36-38`) está vacío: nadie lo rehace al cargar.
- **Escenario**: un tramo de obra deja un montón con tierra en las celdas C (paso cerrado, `NoWalking`). Se guarda y se carga: la rejilla se monta sobre el valle regenerado (`ImportState` exige rejilla inicial, `:42-45`), cuya ocupación no trae el bit; el montón sigue con contenido, pero C queda abierta. `RouteGrid.cs:291` y `StepPassability.cs:111` dejan pasar por C, así que las rutas de la partida cargada difieren de la continua. El hash del 12:00 y el de las 24:00 son iguales antes y después de guardar (el bit no entra), de modo que el soak y el «carga y compara» no lo ven.
- **Origen**: la historia 010 de la rejilla lo anotó como deuda TD-390 con disparador «primera historia que cambie un bit de ocupación que no se derive» (`historia-010-hash-de-la-rejilla.md:75`, `deuda-tecnica.md:396`). El disparador se cumplió con `terraformacion/historia-010a` (commit b0c15dfd, 2026-12-13) y TD-390 sigue «Espera».
- **Falta de test**: `TerrainSavingTests.Import_ThenRebuild_GivesTheDerivedOccupancyWithoutNotingChanges` (`:219-226`) solo prueba el bit de acequia; ningún test de guardado ni de hash toca `CloseToWalking`.
- **Afecta**: rejilla-del-terreno 010 y 011 (Hechas) y terraformación 010a. Arreglo propuesto: guardar y hashear los bits de ocupación no derivados (o que el dueño de los montones los rehaga en su `RebuildDerived`); test rojo con montón lleno → guardar → cargar → `Occupancy(C)` con `NoWalking` y hash distinto si se quita el bit.

### m1 · menor · el lado de la celda está copiado en `StepGeometry`
- **Dónde**: `src/Simulation/Geometry/StepGeometry.cs:33-34` (`CellSizeMm = 2000`, `DiagonalLengthMm = 2828`), cuando `GridResolve.CellSizeMm` (`GridResolve.cs:11`) es público y del mismo espacio de nombres.
- **Escenario**: si cambia el lado en `GridResolve`, el coste de paso de las rutas (`StepCost.Milliseconds`, `Routing/StepCost.cs:42`) sigue con 2 m sin error. Es TD-142, con disparador «primera historia de la rejilla» cumplido hace tiempo y todavía «Espera».
- **Afecta**: geometría-compartida 016 (Hecha). Arreglo: derivar de `GridResolve.CellSizeMm` (la diagonal, con un comentario o un test que la fije a `round(2000·√2)`).

## Lo que resiste (comprobado leyendo)
- Números exactos: productos en `Int128` y `checked` donde el resultado puede no caber (`Ratio`, `FloorOf`, `RationalAccumulator.Take`, `Apportion.Split`, `NaturalDays.At`); `default(Ratio)` = 0/1; los dominios de `DetMath` cubren los extremos de `OpenUnit` (2^-53 da `-Log` = `LogMin` exacto; los bits 0 están en `Weibull_ResultThatOverflows_Throws`).
- Hash: escritor y lector simétricos, NaN e infinitos rechazados en ambos lados y en bloque, ids de sistema ordenados ordinalmente y únicos, sin `GetHashCode` en nada que decida.
- Bucle: orden de procesos independiente del registro (ordinal y topológico, ciclos con nombres); `PartitionRunner` publica el fallo de la partición más baja; `ThreadedSimulationRunner` no calcula el hash mientras corre un paso o una acción entre pasos (todo bajo `_gate`); `DeferredDayState` valida R < pasos del día.
- Geometría: decisiones en enteros con `Int128`/`UInt256` y márgenes de bits comprobados para coordenadas de mapa (≤ 2^32 mm); ejes de longitud cero, colineales y opuestos resueltos sin dividir por cero (`Foot.Of`, `WalkAtSpacing`, `Between`/`IsInLine`, `MeetingDistance`, `Fillet.Round` con `divisor ≤ 0`); `Supercover` y `ShapeCells` recortan al mapa y son simétricos en sentido.
- Rejilla: `CellIndex` y `FaceIndex` rechazan negativos; `TerrainEditor` ordena por índice antes de validar y aplicar; caras sin dos celdas rechazadas (`Separates`); volúmenes con `checked`.

## Para la principal
- S1 necesita historia `Lista` (≤ 5 archivos: `TerrainGridHashing.cs`, `TerrainGridSaving.cs` o `StockpilesSaving.cs`, y sus tests) y cerrar TD-390. m1 puede ir agrupado con otro arreglo de geometría o cerrar TD-142.
- Proceso: dos deudas con el disparador ya cumplido seguían «Espera» (TD-390, TD-142). Conviene que `/story-done` o un script repasen los disparadores de la deuda de los archivos que toca cada historia.
- Queda sin revisar: `CompoundJunction`, `JunctionLimits`, `ChannelWalker`/`ChannelResolve`, `SharedVertexList` y el resto de `StrokeFitting`.

Hallazgos: 1/0/1
