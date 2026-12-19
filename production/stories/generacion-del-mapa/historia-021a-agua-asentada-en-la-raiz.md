# Historia 021a: Agua asentada en la raíz

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r259-generacion-021ab
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), regla 9; `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 16
**Pruebas**: `pruebas.md` de generación (en borrador), CA-19a, CA-19b y CA-28
**Requisitos**: TR-mapa-010, TR-mapa-002, TR-agua-010
**ADR** (aprobados): ADR-0009 D11 y D13; ADR-0001 D12; ADR-0024 D2; ADR-0029
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el asentamiento es de hidrología; el dueño del agua se inicia «como al importar un guardado», no por comandos (ADR-0024 D2).
- Prohibido: el agua asentada en el hash del valle.
- Límite: dentro de los 50 s del asentamiento (ADR-0009 D13). El no explícito se midió en 0,44–0,72 s a 4 km sobre un valle sintético (hidrología 009).

## Qué entrega
Una operación interna de `GameSession` que asienta el agua de una partida recién montada, antes de su primer paso. **Nadie la llama todavía**: la conecta la 021b.

1. Con el terreno montado y `InitialTerrain.StaticWater` (cauce, charca, entradas, salidas) forma el `SettlingValley`. El lecho es `TerrainGrid.Effective` de cada celda, el mismo que recibe el solver.
2. Llama a `WaterSettlingStart.Build`, que es **el método no explícito del ADR-0009 D13** y ya existe. `ManningN` sale de `HydrologyParameters.Settlement`, `VisibleMinDepthM` de `HydrologyParameters.Surface`.
3. Carga el resultado en la `WaterSimulation` montada con `Load(WaterSnapshot)`, que ya existe: mismo `NextStep` que hoy y los R resúmenes pendientes calculados sobre el agua asentada (hoy se calculan sobre el agua vacía en `SessionWater.Start`).
4. Evalúa `CellWaterStates.Evaluate` con la foto del agua asentada y la humedad de `SessionPorts.CellMoisture` (D60).

## Criterios de aceptación
Todos sobre una `GameSession` montada con el valle generado de la semilla `valle-1`, el tamaño ofrecido y el contenido de `data/`. «Visible» es `visible_min_depth_m` de `data/water/hydrology/hydrology.jsonc`.

- [x] **CA-19a** (`Settling_LeavesAVisibleSheetOnEveryChannelCell`): antes de asentar, ninguna celda tiene agua; después, **toda** celda de `StaticWater.Channel` tiene en `WaterSimulation.Export().State` una lámina ≥ visible. `Channel` no está vacía (el test lo afirma, para no pasar en vacío).
- [x] **CA-19b** (`Settling_LeavesAVisibleSheetOnEveryPondCell`): lo mismo para **toda** celda de `StaticWater.Pond`, que no está vacía.
- [x] **CA-28** (`Settling_ChangesNeitherTheGroundNorTheCellsMeantForWater`): después de asentar, la cota efectiva de todas las celdas y las seis listas de `StaticWater` son iguales, elemento a elemento, a las de antes, y el hash del valle de la semilla es el mismo que sin asentar.
- [x] **D60** (`Settling_LeavesChannelAndPondWetWithoutRunningAStep`, `Settling_LeavesACellWithoutAVisibleSheetAsNeverWet`): después de asentar y **sin dar ningún paso**, `CellStates.At` es `Wet` y `DaysWithoutSheetAt` es 0 en toda celda de cauce y de charca; una celda sin lámina visible sigue con `DaysWithoutSheetAt` = `CellWaterStates.NeverWet`.
- [x] **Resúmenes** (`Settling_LeavesThePendingSummariesCountingTheWetChannel`): después de asentar y sin dar pasos, los R `PendingSummaries` cuentan celdas mojadas en los trozos del cauce (es con lo que planifican los R primeros pasos y con lo que se publica el techo del agua).
- [x] **Determinismo** (`TwoGamesOfTheSameSeed_SettleToTheSameWaterHash`): dos sesiones de la misma semilla, asentadas, dan el mismo hash del sistema `water`.
- [x] **Guardado** (`ASettledGame_SavedAndLoaded_KeepsItsWaterHash`): una sesión asentada, guardada en el paso 0 y cargada, da el mismo hash del sistema `water` sin volver a asentar.
- [x] **Solo al empezar** (`SettlingAGameThatHasRunAStep_IsRefusedAndChangesNothing`): asentar una sesión que ya ha dado un paso se rechaza y su hash no cambia.

## Notas de implementación
- **D60** (decisión del usuario, `production/informes/decisiones-2026-12-12.md`; deuda 3 de hidrología 025) es el criterio D60 de arriba: no queda nada pendiente de ella.
- `[PREGUNTA: aplicada la recomendada — el caudal del asentamiento es `SpringM3PerS` × factor de calendario, año normal y sin pico]`. Es lo que `RiverInflow` mete en un paso de primavera sin pico (el factor solo escala el caudal base) y lo que pide la regla 16 («el mismo régimen que la partida»): 1,83 m³/s con los datos de hoy. No se llama a `RiverInflow.TakeStep`, que movería su resto.
- El suelo y el acuífero de la regla 16 no entran: no están montados en la raíz. Ver 021c.
- La tabla de IDs de texto que `SessionWater` no pasa a `WaterSimulation` (pendiente de hidrología 024 y 024a) **no hace falta aquí**: asentar no extrae, traslada ni devuelve agua. Su disparador sigue siendo el primer sistema montado que pida agua.
- Los tests generan el valle entero: `[Trait("Category", "Slow")]` si pasan de 10 s; conviene generar una vez por clase.
- Hallazgo 1 de la revisión de hidrología 009 (lámina de régimen con meandros): anotar en Evidencias cuántas celdas de cauce quedan exactamente en el mínimo visible porque lo forzó `RaiseToVisible`, si sale sin coste. No es criterio.

## Hash y soak
- **El hash de la partida no cambia**: la operación no se llama desde la creación. El punto del día 1 12:00 de SimCli con semilla 1 debe ser idéntico al de `main`.
- **Sin soak.**

## Fuera de alcance
- 021b: llamarla desde la creación, quitar el paso neutro.
- 021c: días del solver, CA-19c.
- Nivel de crecida ordinaria (hidrología 028).

## Archivos
Reales: 3 de producción.
- `src/Simulation/Session/SessionWaterSettlement.cs` (nuevo)
- `src/Simulation/Session/SessionWater.cs` (`MountedWater` conserva la `WaterSimulation`; `Start` admite el agua con la que se empieza; `BedOf`)
- `src/Simulation/Session/GameSession.cs` (`SettleWater()` interna y `WaterSimulation`)

Tests (no cuentan): `tests/Simulation.Tests/Session/SessionWaterSettlementTests.cs`.

## Decisiones propias
- `GameSession.SettleWater()` rechaza con `InvalidOperationException` si `World.StepCount != 0`.
- El caudal es `SpringM3PerS` × factor del calendario, como dice la nota de implementación (`SessionWaterSettlement.River`).
- El estado por celda se evalúa con una foto `WaterSheet` del paso `CompletedSteps` (0) hecha con el agua asentada.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionWaterSettlementTests"`, con `GameSession.SettleWater()` sin comportamiento: 7 de 9 fallan, cada uno en su aserción.
```
Settling_LeavesAVisibleSheetOnEveryChannelCell          Assert.Equal() Failure: Expected: 0  Actual: 3798   (celdas de cauce bajo el mínimo visible)
Settling_LeavesAVisibleSheetOnEveryPondCell             Assert.Equal() Failure: Expected: 0  Actual: 598    (celdas de charca bajo el mínimo visible)
Settling_LeavesChannelAndPondWetWithoutRunningAStep     Assert.Equal() Failure: Expected: 0  Actual: 4396   (celdas que no están Wet)
Settling_LeavesThePendingSummariesCountingTheWetChannel Assert.All() Failure: 8 out of 8 items in the collection did not pass (WetCells = 0 en los 201 trozos del cauce)
TwoGamesOfTheSameSeed_SettleToTheSameWaterHash          Assert.NotEqual() Failure: Expected: Not 11114358142329705075  Actual: 11114358142329705075
ASettledGame_SavedAndLoaded_KeepsItsWaterHash           Assert.Equal() Failure: Expected: 0  Actual: 3798   (la partida cargada no tiene el cauce lleno)
SettlingAGameThatHasRunAStep_IsRefusedAndChangesNothing Assert.IsType() Failure: Value is null  Expected: typeof(System.InvalidOperationException)
```
Pasan ya, por ser invariantes de lo que asentar no debe tocar: `Settling_ChangesNeitherTheGroundNorTheCellsMeantForWater` (CA-28) y `Settling_LeavesACellWithoutAVisibleSheetAsNeverWet`.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionWaterSettlementTests"`: 9 de 9 pasan. Rápidas (`Category!=Slow`): 8496 pasan, 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` limpios. `tools/comprobar-premisas.ps1`: sin hallazgos. Las lentas de `Session`, `MapGeneration` y `Water` se pasan una vez al final de la cadena (prompt).
**Hash**: SimCli semilla 1, 1 día: día 1 12:00 `6d3abf55e47410c0`, igual que antes (nadie llama a la operación). Día 1 24:00 `f7f59fff8f79e6dc`. Es la base de comparación de la 021b: `timing total_ms=270371.6` (1080 pasos, río de hoy, con `--per-system`).
**Hallazgo 1 de hidrología 009**: de las 3798 celdas de cauce, 0 quedan exactamente en el mínimo visible por `RaiseToVisible` (lo imprime `Settling_LeavesAVisibleSheetOnEveryChannelCell`).

## Dependencias
- Depende de (todas `Hecha`): hidrología 009, 010, 011 y 025; montaje 018; generación 018 y 020.
- Desbloquea: [021b](historia-021b-paso-de-asentamiento-en-la-creacion.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SessionWaterSettlement.cs`, `SessionWater.cs`, `GameSession.cs`
Filtro previo: build sin warnings, format limpio, rápidas en verde (8496), `comprobar-premisas.ps1` sin hallazgos. Arquitectura (sin Godot, sin azar ni reloj, valores de `data/`) y TDD (test `47c6ff2c` antes de la implementación `1ef1a21b`) limpios; cada criterio tiene su test.
1. `SettleWater` solo comprueba `StepCount != 0`: una partida cargada de un guardado del paso 0 se podría asentar de nuevo y machacaría su agua guardada — Consecuencia: ninguna hoy, porque solo la 021b la llamará, desde la creación — Propuesta: deuda (disparador: cualquier llamador que no sea el paso de creación; entonces rechazar también `LoadsASave`, con su test).

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo); bateria 2026-12-18 PASS
