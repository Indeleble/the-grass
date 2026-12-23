# Revisión previa: sesion/r697-acequia-002 (obras hidráulicas 002, puerto `ChannelEdits`)

> **Revisor**: r712-previa-002 (Opus, solo lectura) · **Fecha**: 2026-12-23
> **Diff**: `git diff main...sesion/r697-acequia-002` (3 commits, 2ac1696b..7c3b846c; 5 de producción, 5 de test, la ficha)

Veredicto: APROBADA
Hallazgos abiertos: 0

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r697-acequia-002`: sin hallazgos.
- Tests de la historia y `WaterProcessesTests` en el worktree de r697 (`-m:1`): 49 superadas, 0 fallos. La batería rápida de la solución y el arnés de GPU no se repiten: la ficha los anota en verde sobre `46d3f1fe` y el código no ha cambiado desde entonces.
- TDD: `test(...)` 2ac1696b antes que `feat(...)` 46d3f1fe; el fallo inicial anota aserciones.

## Lo comprobado sin defecto
- **Determinismo**: `ChannelEdits` pasa por el mismo `Ordered` (por cara, sin repetidos). `ChangedFaces` sale en orden canónico (`TerrainChangeSet.cs:8`). `Every` recorre los chunks y ordena al final; cada fila sale una sola vez porque `FaceChannels.In` va por la celda dueña (`FaceChannels.cs:57,81`), sin repetidos en los bordes de chunk. El `HashSet` `_sent` solo se consulta, nunca se recorre; la tabla de la gemela es `SortedDictionary`.
- **Carga**: `WaterSaving` llama a `water.Load` en la importación (lo que vacía `_channels`, `CpuWaterSolver.cs:132`) y después `RebuildDerived → NoteLoad`, que deja `_everyChannelPending`; `Every` limpia y rehace `_sent`. `Load` del solver solo se llama desde `WaterSimulation.Load` (guardado), así que la tabla no se puede vaciar sin reenviarla. El test de ida y vuelta compara la primera entrada tras cargar con la del original.
- **Hash y guardado**: los canales del agua son derivados de la rejilla (que ya entra en hash y guardado). Sin canales, las entradas van vacías; día 1 12:00 `b8dd4e089ab7259d` según la ficha.
- **Conservación**: la historia no mueve agua; las cotas y fuentes siguen igual (`ApplyEdits` solo añade el bucle de canales).
- **Paridad GPU/gemela**: la GPU rechaza en voz alta (`GpuWaterSolver.cs:145`) antes de tocar estado, y la gemela valida la cara antes de aplicar nada (`CpuWaterSolver.cs:150`). Hoy ningún comando ni herramienta produce `TerrainEdit.ChannelPlacement` en `src/` (solo `TerrainGridSaving.cs:184` lo usa para validar), así que una partida con GPU no puede recibir canales hasta la 016, como dice la decisión de la ficha.

## Hallazgos

### M1 (medio): una fila de 1 a 4 mm es válida para la rejilla y rompe el paso del agua
- `src/Simulation/World/Terrain/TerrainEditor.cs:175` acepta `LengthMm > 0`. `src/Simulation/Water/ChannelQuantisation.cs:40-45` lanza `ArgumentOutOfRangeException` si el largo se queda en 0 cm (1 a 4 mm). Esa excepción es nueva en esta rama.
- Escenario: un guardado con una fila de canal de `LengthMm = 3` (editado, de un mod de datos o, con la 005, un trazo que roza una línea de la rejilla) pasa la validación de la carga (`TerrainGridSaving.cs:184` usa ese mismo `CanApply`). Después, la primera entrada del agua (`WaterChannelEdits.Every`, `WaterProcesses.cs:139`) lanza en la fase 2a y la partida se corta, en lugar de rechazar el guardado al cargarlo. Es lo contrario de «los datos se validan al arrancar» (CLAUDE.md). El caso del comando es igual: pasa `CanApply` y lanza en el paso siguiente.
- La autorrevisión de la ficha (punto 1) lo lleva a la 005, pero la regla de la previa pide arreglarlo en la rama, y el defecto ya se puede alcanzar con un guardado.
- Arreglo propuesto (una línea más su test, TDD): `ChannelQuantisation` expone el mínimo (`MinLengthMm = 5`, derivado de su redondeo, una sola fuente) y `TerrainEditor.IsWellFormed` pide `LengthMm >= ChannelQuantisation.MinLengthMm`. Tests antes: `CanApply` rechaza 4 mm con `InvalidChannel`, y la carga de una rejilla con una fila de 4 mm se rechaza. Sería el 6.º archivo de producción. CLAUDE.md lo permite (consultar solo por encima de 6), pero supera el ≤ 5 de la ficha: **la principal decide** si se hace en la rama o se cambia el criterio de la 4 mm → excepción.

## Notas (no son hallazgos)
- `CpuWaterSolver.ThrowIfAnyFaceIsBeyondTheMap` solo mira `FaceCount`: una cara del borde sin vecina pasa. Hoy no llega (la rejilla la rechaza con `Separates`) y sin física no tiene efecto. La 009, que leerá las dos celdas de la cara, debe comprobarlo o afirmarlo.
- El punto 2 de la autorrevisión (renombrar `LoadedBedEdits`) queda descartado tal como lo propone la ficha: es un nombre, sin consecuencia.
- El mensaje de la GPU («use the twin…») va dirigido al desarrollador, no al jugador. Vale mientras ninguna herramienta envíe canales.

## Para cerrar
Tras M1, el revisor solo repasa `TerrainEditor.cs` y `ChannelQuantisation.cs` y sus tests.

## Repaso tras M1 (2026-12-23)
M1 cerrado en 4128073c (test, antes) y 1f09947c (fix): `ChannelQuantisation.MinLengthMm = MmPerCm / 2` (misma fuente que el redondeo; 5 mm -> 1 cm) y `TerrainEditor.IsWellFormed` pide `LengthMm >= MinLengthMm`; la carga usa el mismo `CanApply`. El test añade el caso 4 mm a la teoría de rechazo. Sexto archivo de producción: aceptado (CLAUDE.md solo consulta por encima de 6). Sin otros cambios en `src/`.
