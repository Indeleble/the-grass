# Historia 047: Diagnóstico del agua junto a la grabación

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Hecha (2026-12-30) · **Capa**: Base · **Tipo**: Integración · **Estimación**: M
> **Rama**: sesion/r1068-grabacion · **Origen**: petición del usuario, 2026-12-28 (ayudas de depuración del MVP), parte 2 de 2
> **Especificación**: [agua/hidrologia](../../../docs/10-sistemas/agua/hidrologia/especificacion.md), reglas 2, 12 y 13 (aprobada)
> **ADR**: ADR-0001 D5 y D13, ADR-0002 D3, ADR-0029 D2 (aprobados) · **Requisito**: TR-agua-007
> **Hash**: no cambia: lee lo que el agua ya publica y no pide nada nuevo al solver.

## Contexto
Cubre solo el agua de superficie, que es la única que el juego calcula hoy (nadie manda todavía trabajo de suelo al solver). El saldo completo con suelo y acuífero es hidrologia-036, que podrá sustituir a este cálculo.

La lámina de todo el mapa solo se publica al cerrar el día (y mientras haya montones en agua); pedir más láminas entraría en el estado y cambiaría el hash. Por eso el agua aislada se busca en cada lámina publicada, al menos una vez por día de juego, y el saldo cada `water_report_interval_steps`.

## Criterios de aceptación
- [x] CA-H047M-1: cada `water_report_interval_steps` pasos se escribe una línea con día, paso, agua total, lo que entró por el río, lo aportado (lluvia y depósitos), lo que salió por el borde, lo retirado y el descuadre desde la línea anterior. — `WaterDiagnosticsLogTests`, `WaterDiagnosticsTests`
- [x] CA-H047M-2: con río, lluvia, depósitos, retiradas y salida, el descuadre es 0; si aparece o desaparece agua, es exactamente esa cantidad con su signo y la línea siguiente lo avisa. — `WaterDiagnosticsTests`, `WaterDiagnosticsLogTests`
- [x] CA-H047M-3: el agua visible (`visible_min_depth_m`) que no llega por celdas con agua visible a una entrada o salida del río se cuenta: masas, celdas, volumen y dónde está la mayor. Dos celdas que solo se tocan en diagonal no están unidas. — `IsolatedWaterTests`
- [x] CA-H047M-4: si hay agua aislada se escribe un aviso; si no, se dice que no hay. — `WaterDiagnosticsLogTests`
- [x] CA-H047M-5: con el diagnóstico activo el hash de la partida no cambia. — `WaterDiagnosticsTests`, `WaterDiagnosticsLogTests`
- [x] CA-H047M-6: el archivo se llama como la grabación, está a su lado, se lee con el juego en marcha y se borra con ella. — `WaterDiagnosticsLogTests`, `HostedRecordingTests`, `GameRecordingTests` (borrado)
- [x] CA-H047M-7: la búsqueda del agua aislada no se hace en el hilo de la simulación ni en el principal; su coste en el mapa de 4 km queda medido. — búsqueda en un hilo del grupo; 4 millones de celdas en Release: 8 ms con un valle normal, 77 ms con el mapa entero cubierto de agua

## Archivos (6)
`src/Simulation/Water/WaterDiagnostics.cs` (nuevo), `src/Simulation/Water/IsolatedWater.cs` (nuevo), `src/Simulation/Water/WaterProcesses.cs`, `src/Simulation/Session/GameSession.cs`, `src/Content/Saves/WaterDiagnosticsLog.cs` (nuevo), `src/Game/HostedGame.cs`.

## Fuera de alcance
Avisos al jugador en pantalla. Agua del suelo y del acuífero (hidrologia-036).

## Dependencias
046.

## Evidencias
**Fallo inicial** (18 de 19 en Simulation y 1 de 1 en Presentation): `Balance_CountsWhatLeavesTheMap`, Expected True, Actual False; `Sheet_OfTheDayClose_IsToldOnce`, Assert.Single, The collection was empty; `Discrepancy_IsTheChangeThatNothingExplains`, Expected 50, Actual 100. Los de `IsolatedWater` y el archivo, NotImplementedException. `Lines_OfABalanceThatDoesNotClose_WarnOfIt` se añadió con la implementación, sin fallo previo.

**Arreglo de la revisión previa (hallazgo 4), fallo inicial**: `Dispose_AfterASearchThatThrew_KeepsWhyAndDoesNotThrow`, Assert.Null, Value is not null, Actual InvalidOperationException: no memory.

**Verde final** `WaterDiagnosticsTests`, `IsolatedWaterTests`, `WaterDiagnosticsLogTests`, `WaterProcessesTests` y arquitectura, 559/559; `HostedRecordingTests` 2/2. En el valle real con río (semilla 1, gemela de CPU, 320 pasos) el descuadre es 0.0000 en cada línea.

## Revisión de código
Autorrevisión de la sesión, 2026-12-28 (falta la independiente, `previa-r1068-grabacion.md`). Solo lee lo publicado. Si hay montones en agua, la lámina llega cada pocos pasos: entre dos cierres de día se busca como mucho una vez por intervalo, y si la búsqueda anterior no ha acabado se escribe `skipped`.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: el hash no cambia; día 1 con río y semilla 1 igual a la línea base (12:00 `d0dd847bbbbb5eac`, 24:00 `52eada2e84f6e527`).
- [x] Si cambia lo visible: no cambia nada visible.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: decisiones menores sin recopilar
