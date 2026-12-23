# Historia 002: Puerto: los canales de la rejilla llegan al agua (`ChannelEdits`)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH1 y OH10
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r697-acequia-002
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r697: en curso)

## Contexto
**Origen**: práctica 6 de épica (puerto primero). La tabla de caras ya existe en la rejilla, con los seis campos de ADR-0020 D1, su hash y su guardado (`src/Simulation/World/Terrain/FaceChannels.cs`, `TerrainGridSnapshot.cs:167`, `TerrainGridSaving.cs:170`), y el terreno ya publica las caras cambiadas (`TerrainChangeSet.ChangedFaces`). Lo que falta es el contrato hacia el agua: que cada paso lleve los cambios de canal, con **una sola cuantización** para la gemela y la GPU (D3). Esta historia no da física: los solvers reciben la lista y la guardan (gemela) o la rechazan (GPU) hasta las historias 009 y 012.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 (`ChannelEdits` en la fase 1 del paso siguiente al fin del tramo); `agua/hidrologia` (aprobada), regla 15.
**Pruebas**: CA-02.
**Requisitos**: TR-ohid-001, TR-agua-015 (solo el contrato).
**ADR**: ADR-0020 (aprobado), D1 (`ChannelEdits` con los seis campos, borrado de la fila) y D3 (una cuantización); ADR-0002 (aprobado), fase 2a; ADR-0001 (aprobado), D13 (`IWaterSolver` no cambia de forma); ADR-0008 (aprobado), D4 y D7.
**Ensamblados**: Simulation y WaterGpu (una guarda) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `WaterStepInput` (`src/Simulation/Water/WaterStepInput.cs`) lleva `ElevationEdits`, extracciones, traslados, aportes, río, salidas y lluvia; no hay canales.
- `WaterProcesses` arma la entrada (`src/Simulation/Water/WaterProcesses.cs:500`) y las cotas cambiadas con `WaterElevationEdits.From` (`:522`); tras cargar reenvía la cota de todo (`LoadedBedEdits`, `:48`, `WaterSaving.cs:125`).
- `CpuWaterSolver.BeginStep` (`:128`) y `GpuWaterSolver.BeginStep` (`src/WaterGpu/GpuWaterSolver.cs:133`) solo aplican cotas.

## Criterios de aceptación
- [ ] `WaterStepInput.ChannelEdits`: lista por índice de cara, sin cara repetida (mismo `Ordered` que las demás), cada entrada con la cara y o bien la fila cuantizada (ancho en cm, solera en unidades de `Elevation`, largo en cm, apertura en milésimas, marca de conducto) o bien el borrado. Tests antes: una entrada fuera de orden **y** una cara repetida lanzan `ArgumentException` (aserción que falla: hoy no lanzan).
- [ ] Cuantización única (`ChannelQuantisation`, función pura de `Simulation.Water`): de `FaceChannelRow` (largo en mm) a la fila del solver (largo en cm, redondeo a la mitad hacia arriba con `GeoRound` o el entero que use el proyecto; error ≤ 0,5 cm por cara). Tests de frontera con lo esperado: 1.414 mm → 141 cm; 1.415 mm → 142; 2.000 → 200; 4 mm → 0 (un largo que da 0 cm lanza `[PREGUNTA: aplicada la recomendada: una cara de canal sin largo dividiría por 0 en la 009]`); 65.535 → 6.554. Propiedad: |cm·10 − mm| ≤ 5 en todos los mm de 1 a 65.535.
- [ ] CA-02: con un canal puesto en la rejilla en el paso n, la entrada del paso n + 1 lleva su `ChannelEdit`; la del paso n, no. Quitar la fila da un borrado. Si en el mismo paso una cara se pone y se quita, la entrada del n + 1 lleva solo el estado final (el borrado, o nada si no había fila antes).
- [ ] Tras cargar una partida con canales, la primera entrada lleva todos los canales de la rejilla (como `LoadedBedEdits` con las cotas). Test de ida y vuelta.
- [ ] La gemela guarda la tabla cuantizada que recibe (sin usarla aún) y la da a quien la lea en las historias siguientes; la GPU lanza `NotSupportedException` con un mensaje claro si recibe un `ChannelEdit` (hasta la 011) `[PREGUNTA: aplicada la recomendada: fallar en voz alta mejor que ignorar los canales en silencio; la herramienta del juego no los envía hasta la 016, que va detrás de la 012]`.
- [ ] Sin canales, la entrada y el hash de la partida no cambian: el test de hash del día 1 12:00 (`b8dd4e089ab7259d`) sigue igual.
- [ ] OH10, primera mitad: un test de la gemela fija por escrito que el almacenamiento de la zanja usa el ancho nominal (la apertura no lo cambia) `[PREGUNTA: aplicada la recomendada de ADR-0020 «Preguntas abiertas», pendiente técnico]`; el reparto contra el agua del inicio del paso (D7) ya lo cubren las extracciones de hidrología.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/Water/WaterStepInput.cs (la lista nueva)
- src/Simulation/Water/ChannelQuantisation.cs (nuevo: la fila del solver y la cuantización)
- src/Simulation/Water/WaterProcesses.cs (arma la lista con `ChangedFaces` y reenvía todo tras cargar)
- src/Simulation/Water/CpuWaterSolver.cs (guarda la tabla)
- src/WaterGpu/GpuWaterSolver.cs (la guarda que rechaza)
Tests: `tests/Simulation.Tests/Water/` (entrada, cuantización, ida y vuelta de la carga) y el de hash existente.

## Fuera de alcance
- Física del canal (009), zanja de la celda (007), planificador (010), GPU (011, 012).
- Quién pone los canales (005).

## Deuda
- `comprobar-deuda.ps1` con los cinco archivos en la fase 2.

## Qué cambia en el hash, la huella y el soak
Nada sin canales. Sin soak; la sesión comprueba el punto del día 1 12:00.

## Dependencias
- Depende de: nada.
- Desbloquea: 006, 007, 011.
- En paralelo con: 001, 003.
- En serie con: cualquier historia de hidrología que toque `WaterProcesses.cs` o `CpuWaterSolver.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): firmas que compilan sin comportamiento (`ChannelQuantisation` devuelve 0 y `default`, `WaterStepInput.ChannelEdits` sin comprobar orden, la tabla de la gemela vacía, nada en `WaterProcesses` ni en la GPU).
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ChannelQuantisationTests|FullyQualifiedName~ChannelEditsTests|FullyQualifiedName~ChannelEditsInputTests" -m:1` → `Con error: 21, Superado: 2, Total: 23`. Aserciones que fallan:
- `EditsOutOfOrder_Throw`, `RepeatedFace_Throws`, `FaceBeyondTheMap_Throws`, `LengthThatRoundsToZero_Throws(1, 4)`, `RowWithALengthThatRoundsToZero_Throws`: `Assert.Throws() Failure: No exception was thrown`.
- `Length_RoundsToTheNearestCm_HalvesUp` (1.414, 1.415, 2.000, 5, 65.535), `Row_KeepsEveryFieldButTheLength_WhichGoesToCm`: `Assert.Equal() Failure: Values differ`; `EveryLength_IsAtMostHalfACmAway`: `Assert.InRange() Failure`.
- `Twin_KeepsTheChannelsItReceives_AndForgetsTheRemovedOnes`, `Load_ForgetsTheChannels`: `Values differ`; `Twin_KeepsTheNominalWidth_WhateverTheOpening`: `Assert.True() Failure`.
- `ChannelPutInStepN_IsInTheInputOfStepNPlusOne_AndOnlyThere`, `RemovedChannel_IsARemoval`, `ChannelChangedAndRemovedInTheSameStep_WithARowBefore_SendsOnlyTheRemoval`, `ChannelsPutInOneStep_GoByFace`, `FirstInputAfterALoad_CarriesEveryChannelOfTheGrid`: `Assert.Equal() Failure: Collections differ`.
- Pasan ya, como guardas: `ChannelPutAndRemovedInTheSameStep_WithNoRowBefore_SendsNothing` y `WithoutChannels_NoInputCarriesAny`.
GPU: `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case channels-rejected,sources-beyond-the-map` → `case channels-rejected: FAIL - a channel edit: the GPU took it without saying it has no channels` (el otro, PASS).
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin canales no cambia: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
