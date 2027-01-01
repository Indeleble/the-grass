# Historia 004: Los tests de arquitectura vigilan los ensamblados que faltan

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A3; medidas M2, M4, M5 y M7)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: la auditoría vio reglas escritas que ningún test comprueba. `RoadTileMeasurement.cs:48-71` usa `Stopwatch` en Presentation, que ADR-0011 prohíbe.
**Qué hace**: amplía los tests que ya existen y arregla lo único que encuentran.
**Especificación**: N/A (calidad interna) · **ADR**: ADR-0002 D8 y ADR-0011 (aprobados) · **Ensamblado**: Presentation, Game y tests · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] CA-H004-1: `ForbiddenReferencesTests` cubre también Content, WaterGpu y SimCli: cada uno con la lista de ensamblados que puede usar. Presentation no puede usar WaterGpu.
- [ ] CA-H004-2: el escáner de reloj y azar mira también Presentation y Content, con excepciones por nombre y motivo. La coma flotante sí vale ahí.
- [ ] CA-H004-3: `RoadTileMeasurement` recibe `IRealTimeSource` y ya no usa `Stopwatch`. Un test con reloj falso comprueba `ArrivalMs` y `ColdFirstUploadMs`.
- [ ] CA-H004-4: en Simulation, usar hilos, `Parallel`, `Task` o archivos falla salvo en una lista con nombre y motivo. Entra `MapGeneration/ChunkRelief.cs` (ADR-0009 D6); las demás entradas salen de medir, y cada una cita su ADR.
- [ ] CA-H004-5: el escáner de literales mira también `OS.Alert`. Los avisos de hoy (`SessionHost.cs:156,192`) entran como excepción con destino: la fila P2 de la épica.
- [ ] CA-H004-6: cada regla tiene un ejemplo que la incumple y el test lo detecta.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
