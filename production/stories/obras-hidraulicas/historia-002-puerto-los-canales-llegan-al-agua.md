# Historia 002: Puerto: los canales de la rejilla llegan al agua (`ChannelEdits`)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH1 y OH10
> **Estado**: Hecha (2026-12-26)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r697-acequia-002
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r697: implementada)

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
- [x] `WaterStepInput.ChannelEdits`: lista por índice de cara, sin cara repetida (mismo `Ordered` que las demás), cada entrada con la cara y o bien la fila cuantizada (ancho en cm, solera en unidades de `Elevation`, largo en cm, apertura en milésimas, marca de conducto) o bien el borrado. Tests antes: una entrada fuera de orden **y** una cara repetida lanzan `ArgumentException` (aserción que falla: hoy no lanzan). — `ChannelEditsTests.EditsOutOfOrder_Throw`, `RepeatedFace_Throws`.
- [x] Cuantización única (`ChannelQuantisation`, función pura de `Simulation.Water`): de `FaceChannelRow` (largo en mm) a la fila del solver (largo en cm, redondeo a la mitad hacia arriba con `GeoRound` o el entero que use el proyecto; error ≤ 0,5 cm por cara). Tests de frontera con lo esperado: 1.414 mm → 141 cm; 1.415 mm → 142; 2.000 → 200; 4 mm → 0 (un largo que da 0 cm lanza `[PREGUNTA: aplicada la recomendada: una cara de canal sin largo dividiría por 0 en la 009]`); 65.535 → 6.554. Propiedad: |cm·10 − mm| ≤ 5 en todos los mm de 1 a 65.535. — `ChannelQuantisationTests` (fronteras, 1 y 4 mm lanzan, propiedad de 5 a 65.535 mm: de 1 a 4 lanzan, y `Of` de la fila).
- [x] CA-02: con un canal puesto en la rejilla en el paso n, la entrada del paso n + 1 lleva su `ChannelEdit`; la del paso n, no. Quitar la fila da un borrado. Si en el mismo paso una cara se pone y se quita, la entrada del n + 1 lleva solo el estado final (el borrado, o nada si no había fila antes). — `ChannelEditsInputTests` (el canal se pone tras la fase 1 del paso 1 y entra en la del 2; borrado; puesto y quitado sin fila previa: nada; cambiado y quitado con fila previa: solo el borrado; por cara).
- [x] Tras cargar una partida con canales, la primera entrada lleva todos los canales de la rejilla (como `LoadedBedEdits` con las cotas). Test de ida y vuelta. — `ChannelEditsInputTests.FirstInputAfterALoad_CarriesEveryChannelOfTheGrid` (guarda rejilla y agua, carga en otro mundo).
- [x] La gemela guarda la tabla cuantizada que recibe (sin usarla aún) y la da a quien la lea en las historias siguientes; la GPU lanza `NotSupportedException` con un mensaje claro si recibe un `ChannelEdit` (hasta la 011) `[PREGUNTA: aplicada la recomendada: fallar en voz alta mejor que ignorar los canales en silencio; la herramienta del juego no los envía hasta la 016, que va detrás de la 012]`. — `ChannelEditsTests.Twin_KeepsTheChannelsItReceives_AndForgetsTheRemovedOnes`, `Load_ForgetsTheChannels`, `FaceBeyondTheMap_Throws`; arnés de GPU `channels-rejected`.
- [x] Sin canales, la entrada y el hash de la partida no cambian: el test de hash del día 1 12:00 (`b8dd4e089ab7259d`) sigue igual. — `ChannelEditsInputTests.WithoutChannels_NoInputCarriesAny`; SimCli `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d`, 24:00 `85298827815ebb70` (iguales).
- [x] OH10, primera mitad: un test de la gemela fija por escrito que el almacenamiento de la zanja usa el ancho nominal (la apertura no lo cambia) `[PREGUNTA: aplicada la recomendada de ADR-0020 «Preguntas abiertas», pendiente técnico]`; el reparto contra el agua del inicio del paso (D7) ya lo cubren las extracciones de hidrología. — `ChannelEditsTests.Twin_KeepsTheNominalWidth_WhateverTheOpening` (la gemela guarda ancho y apertura por separado; la 007 calcula la zanja con el nominal).

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/Water/WaterStepInput.cs (la lista nueva)
- src/Simulation/Water/ChannelQuantisation.cs (nuevo: la fila del solver y la cuantización)
- src/Simulation/Water/WaterProcesses.cs (arma la lista con `ChangedFaces` y reenvía todo tras cargar)
- src/Simulation/Water/CpuWaterSolver.cs (guarda la tabla)
- src/WaterGpu/GpuWaterSolver.cs (la guarda que rechaza)
Tests: `tests/Simulation.Tests/Water/` (entrada, cuantización, ida y vuelta de la carga) y el de hash existente.
Reales (r697): los 5 de producción tal cual, más un 6.º por el arreglo de la revisión previa (M1): `TerrainEditor.cs` exige `LengthMm >= ChannelQuantisation.MinLengthMm` (nuevo, en `ChannelQuantisation.cs`); test antes en `FaceChannelTests.cs` (4 mm → `InvalidChannel`). Tests: `ChannelQuantisationTests.cs`, `ChannelEditsTests.cs` y `ChannelEditsInputTests.cs` (nuevos), `WaterProcessesTests.cs` (el mundo de prueba gana `Terrain`, `PlaceChannels` y `RemoveChannels`) y `tests/WaterGpu.Harness/SourceCases.cs` (caso `channels-rejected`).

## Fuera de alcance
- Física del canal (009), zanja de la celda (007), planificador (010), GPU (011, 012).
- Quién pone los canales (005).

## Deuda
- `comprobar-deuda.ps1` con los cinco archivos en la fase 2.
- Resultado (r697, al empezar y con `-Rama` al final): 8 EXACTA y 4 CARPETA, ninguna pagada aquí:
  - TD-450 (Media, S): el escenario no se da (`LoadedBedEdits`: una carga solo entra en una sesión que no ha dado pasos, sobre un solver recién montado; nadie reutiliza el solver). Propuesta: descartarla con ese motivo (`feedback_comprobar_escenario_de_la_deuda`).
  - TD-426 (Media, S): cambia el contrato de `IWaterSolver` (avisar en vez de ignorar) y obliga a tocar a la vez la GPU (ADR-0020, pautas: gemela y GPU juntas) y quien pide la lámina: no cabe. Propuesta: historia `Lista` de hidrología.
  - TD-487 (Espera, S; disparador «la próxima historia que lo toque»): **cumplido** por esta. Sacar la lámina a su clase es un archivo de producción nuevo (el 6.º): no cabe en ≤ 5. Propuesta: historia `Lista` de hidrología, antes de la 011, que vuelve a tocar `GpuWaterSolver.cs`.
  - TD-489 (Espera): su disparador no se cumple; esta historia sigue la misma forma (los `ChannelEdits` se aplican en `apply_edits`, y `Load` vacía la tabla de canales, que la primera entrada tras cargar reenvía entera).
  - TD-453, TD-454, TD-488, TD-491 y las CARPETA TD-434, TD-452, TD-485, TD-490: disparadores no cumplidos.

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
**Verde final** (lo rellena /dev-story): commit `46d3f1fe`.
- Tests de la historia: `Superado: 23, Con error: 0`. Arnés de GPU (`--case channels-rejected,sources-beyond-the-map,sources-006,sources-other-region`): 4 PASS.
- Rápidas de `Water`: 595 superadas; lentas de `Water` (`Category=Slow&FullyQualifiedName~TheGrass.Simulation.Tests.Water`): 21 superadas.
- Batería rápida de la solución (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`): Simulation 9.200 superadas, 1 omitida; Presentation 2.297 superadas; 0 fallos. Build sin warnings; `dotnet format --verify-no-changes` limpio en lo tocado.
- Refactor: no hace falta (sin duplicación; `CpuWaterSolver.cs` ya pasaba de 300 líneas antes y gana 30).

**Decisiones propias** (`/story-done` preguntará si se quedan):
- CA-02 se lee como en ADR-0008 D7: un canal puesto tras el cierre de la fase 1 del paso n se publica con los cambios del n + 1 y va en su entrada; uno puesto en la fase 1 del n va en la del n, como las cotas (`WaterProcesses.cs`, `ChannelEditsOf`).
- «Nada si no había fila antes»: `WaterChannelEdits` (en `WaterProcesses.cs`) recuerda qué caras tienen canal en el solver; es derivado, no entra en el hash ni en el guardado, y se rehace al reenviar la tabla entera.
- La primera entrada tras **crear** la sesión también lleva la tabla entera (el solver se monta sin canales); sin canales es una lista vacía. La señal vive en `LoadedBedEdits` (`TakeEveryChannel`) porque es lo que avisa `WaterSaving.RebuildDerived`, que no está en los archivos de la historia.
- `CpuWaterSolver.Load` vacía la tabla de canales (llega con la primera entrada tras cargar); la cota no la restablece, como hasta ahora (TD-450).
- La gemela rechaza con `ArgumentOutOfRangeException` un `ChannelEdit` de una cara fuera del mapa, como las celdas.
- Largo en cm con entero, `(mm + 5) / 10`, sin `GeoRound` (sin `double`).
- Mensaje de la GPU: «The GPU solver has no channels yet: use the twin for a map with ditches.»

## Revisión de código
Fecha: 2026-12-23 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de r697 tras el filtro: `comprobar-premisas.ps1` sin hallazgos y batería rápida en verde; falta la previa independiente) · Archivos: `ChannelQuantisation.cs`, `WaterStepInput.cs`, `WaterProcesses.cs`, `CpuWaterSolver.cs`, `GpuWaterSolver.cs`
1. `TerrainEditor.IsWellFormed` admite `LengthMm` de 1 a 4, que `ChannelQuantisation.LengthCm` rechaza: una fila así tumbaría la fase 2a del paso siguiente. — Consecuencia: un trazo de menos de 5 mm que cruce una línea de la rejilla rompería la partida en cuanto exista la 005. — Propuesta: criterio en la 005 (quien pone los canales): el manejador rechaza una cara de menos de 5 mm, o `IsWellFormed` pide `LengthMm ≥ 5`; `TerrainEditor.cs` no es de esta historia.
2. `LoadedBedEdits` lleva ahora también la señal de «reenviar todos los canales» (`TakeEveryChannel`). — Consecuencia: el nombre ya no dice todo lo que guarda. — Propuesta: renombrarla (`LoadedEdits`) cuando una historia toque `WaterSaving.cs`; sin deuda aparte.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin canales no cambia: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
