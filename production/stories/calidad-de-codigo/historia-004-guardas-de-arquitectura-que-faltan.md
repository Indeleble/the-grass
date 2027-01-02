# Historia 004: Los tests de arquitectura vigilan los ensamblados que faltan

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A3; medidas M2, M4, M5 y M7)
> **Estado**: Hecha (2027-01-02)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1373-calidad-004
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: la auditoría vio reglas escritas que ningún test comprueba. `RoadTileMeasurement.cs:48-71` usa `Stopwatch` en Presentation, que ADR-0011 prohíbe.
**Qué hace**: amplía los tests que ya existen y arregla lo único que encuentran.
**Especificación**: N/A (calidad interna) · **ADR**: ADR-0002 D8 y ADR-0011 (aprobados) · **Ensamblado**: Presentation, Game y tests · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [x] CA-H004-1: `ForbiddenReferencesTests` cubre también Content, WaterGpu y SimCli: cada uno con la lista de ensamblados que puede usar. Presentation no puede usar WaterGpu. (`Assembly_OnlyReferencesItsAllowedAssemblies`, `ReferenciaVetada_SeDetecta`)
- [x] CA-H004-2: el escáner de reloj y azar mira también Presentation y Content, con excepciones por nombre y motivo. La coma flotante sí vale ahí. (`ClockAndRandomOutsideSimulationTests`)
- [x] CA-H004-3: `RoadTileMeasurement` recibe `IRealTimeSource` y ya no usa `Stopwatch`. Un test con reloj falso comprueba `ArrivalMs` y `ColdFirstUploadMs`. (`Step_TheFirstFrame_TimesTheUploadAndTheWholeArrivalWithTheInjectedClock`)
- [x] CA-H004-4: en Simulation, usar hilos, `Parallel`, `Task` o archivos falla salvo en una lista con nombre y motivo. Entra `MapGeneration/ChunkRelief.cs` (ADR-0009 D6); las demás entradas salen de medir, y cada una cita su ADR. (`SimulationThreadsAndFilesTests`; el tipo de `ChunkRelief.cs` que usa `Parallel` es `ReliefStep`)
- [x] CA-H004-5: el escáner de literales mira también `OS.Alert`. Los avisos de hoy (`SessionHost.cs:156,192`) entran como excepción con destino: la fila P2 de la épica. (`AnAlertThatDoesNotComeFromTheCatalogue_Fails`)
- [x] CA-H004-6: cada regla tiene un ejemplo que la incumple y el test lo detecta. (los `InlineData` y los tipos de muestra de cada clase anterior)

## Archivos
Contados sobre el código (2027-01-01), 2 de producción:
- src/Presentation/View/RoadTileMeasurement.cs
- src/Game/Valley/ValleyView.cs (le pasa el reloj, `:402`)

De test: `Architecture/ForbiddenReferencesTests.cs`, `ForbiddenClockAndRandomTests.cs`, `ForbiddenApiScanner.cs` y `tests/Presentation.Tests/Architecture/SourceLiteralScanner.cs`.

## Fuera de alcance
`Stopwatch` en `src/Game` (`GameTexts`, `ValleyFrameProbe`): mide la máquina y no decide nada. Ampliar las reglas de comandos (M6), que pide antes una decisión: fila P4 de la épica.

## Dependencias
Ninguna de esta épica. Espera a `r1330-escalon` (reclama `tests/Simulation.Tests/*`). En serie con 015 a 018 por `ValleyView.cs`.

## Evidencias
**Exigido**: tests, con fallo inicial por aserción.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ForbiddenReferencesTests|FullyQualifiedName~ClockAndRandomOutsideSimulationTests|FullyQualifiedName~SimulationThreadsAndFilesTests"` (Con error: 30, Superado: 51), con los escáneres devolviendo una lista vacía y las listas sin rellenar:
- `Assembly_OnlyReferencesItsAllowedAssemblies("TheGrass.Content")`: la lista de fuera trae `System.Runtime, TheGrass.Simulation, JsonSchema.Net, …`
- `AReferenceOutsideItsList_IsReported`: `Assert.NotEmpty() Failure: Collection was empty`
- `ASampleThatReachesTheDisk_IsReported("Write")`: `Assert.Contains() Failure: Filter not matched in collection — Collection: []`

`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~NoLiteralsInCodeTests|FullyQualifiedName~RoadTileMeasurementTests"` (Con error: 6, Superado: 54):
- `Step_TheFirstFrame_TimesTheUploadAndTheWholeArrivalWithTheInjectedClock`: `Assert.Equal() Failure: Expected: 7, Actual: 2,1251`
- `AnAlertThatDoesNotComeFromTheCatalogue_Fails` (5 casos): `Assert.Single() Failure: The collection was empty`

Deuda TD-198 (commit aparte): `ALiteralGivenToATextMethod_Fails` daba `Assert.Single() Failure: The collection was empty`.

Arreglos de la revisión `previa-r1373-calidad-004` (commits de test aparte y antes):
- H1 y H4, `NoLiteralsInCodeTests` (Con error: 21, Superado: 64): `Assert.Single() Failure: The collection was empty` en las 4 alertas con texto unido y en los 17 casos de método de texto.
- H2 y H3, `ClockAndRandomOutsideSimulationTests` y `SimulationThreadsAndFilesTests` (Con error: 14, Superado: 28): `Assert.Contains() Failure: Filter not matched in collection`.
- TD-199, `NoLiteralsInCodeTests` (Con error: 2, Superado: 85): `ADebugExceptionOutsideTheReviewedList_IsReported`, `Assert.Single() Failure: The collection was empty`.

**Verde final** (lo rellena /dev-story):
- Tras los arreglos de la revisión, `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 4269 de 4269; Simulation 12850 pasan y 1 omitido. `dotnet format --verify-no-changes` limpio.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 4236 de 4236; Simulation 12835 pasan, 1 omitido y 1 falla, `TerrainPublisherTests.Publish_AStepOnItsWarmPath_AllocatesNothingPerChunk`, que mide reservas con otra sesión compilando y no toca nada de esta rama; solo, su clase pasa 10 de 10.
- Tras TD-198: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Architecture"`, 110 de 110.
- Lentas en Release: Presentation `View` 3 de 3 y Simulation `Architecture` 6 de 6.
- `dotnet build` con 0 avisos y `dotnet format --verify-no-changes` limpio. Sin soak ni hash: no cambian `src/Simulation` ni `data/`.

## Decisiones propias
- Coma flotante y hash por proceso no se vigilan en Presentation ni Content: solo reloj y azar.
- Cerrojos, atómicos y cancelación no cuentan como hilos; `MemoryStream`, `Stream` y `Path.Combine` no cuentan como archivos. Hoy Simulation no abre ningún archivo: esa lista está vacía.
- La única excepción de reloj y azar es `TemporaryFileName` (`Guid.NewGuid`, ADR-0025 D3).
- La lista de Content incluye `JsonPointer.Net`, que llega con JsonSchema.Net.
- Un `OS.Alert` solo pasa si cada argumento sale del catálogo; entran como excepción los tres de hoy, también `GameTexts.cs` (está en la fila P2).
- Una alerta es solo la llamada al catálogo, sin nada unido; si P2 necesita un detalle, entra por `Format`.
- `Process` cuenta como hilo (arranca otra ejecución). De XML y ensamblados solo se vigilan las puertas que aceptan una ruta (`Load`, `Create`, `LoadFrom`, `LoadFile`), aunque también avisen al leer de memoria.
- TD-199, pagada: los textos de depuración marcados van en la lista `ReviewedDebugTexts` (hoy vacía). Uno sin revisar, o uno revisado que ya no existe, hace fallar el test en cualquier ejecución.
- TD-197 no cabe aquí (M): necesita historia propia.
- `RoadTileMeasurement` recibe los trozos como `(X, Z)` para no pasar de 4 parámetros; `ValleyView` le da un `EngineRealTime`.
- `Simulation.Tests.csproj` referencia WaterGpu y SimCli para leer sus referencias (reclamado por la sesión).

## Archivos cambiados
De producción (2): `src/Presentation/View/RoadTileMeasurement.cs`, `src/Game/Valley/ValleyView.cs`. El resto, tests.

## Revisión de código
Autorrevisión de la sesión, 2027-01-01, commit `6329075ae`. Veredicto: APPROVED WITH SUGGESTIONS. La revisión independiente (`previa-r1373-calidad-004.md`) dio 4 hallazgos y TD-199, arreglados en la rama; falta su repaso.
- `src/Game`: solo cambia qué reloj se pasa a la sonda; ninguna decisión nueva.
- La lista de SimCli no puede comprobar que Presentation se use solo para normalizar la semilla: lee ensamblados, no usos.
- El escáner de textos lee el archivo como texto: no sigue variables en un método de texto (sí las rechaza en `OS.Alert`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles
