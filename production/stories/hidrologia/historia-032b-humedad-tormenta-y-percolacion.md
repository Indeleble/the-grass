# Historia 032b: Tormenta, factor y sumas de percolación en la gemela

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-25)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r767-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
Parte de la [032](historia-032-humedad-en-el-paso-de-la-gemela.md).
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F2 a F4
**Pruebas**: `pruebas.md` (en borrador), CA-43 (dentro del paso)
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D4, D6, D9, D10
**Resumen del ADR**: la tormenta infiltra en su primer paso y vierte la lluvia pendiente por la entrada de lluvia; la percolación se escala por tramo y se suma por trozo.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] ADR-0013 D4: en el primer paso de una tormenta, la gemela hace la pasada de infiltración de la tormenta (018) y vierte la lluvia pendiente dentro de la entrada de lluvia, sin pasada aparte; balance exacto con lámina, W, restos y pendiente. Un trozo inactivo que recibe lluvia vertida se activa (revisión de la 018). — `Storm_InfiltratesOnItsFirstStepAndPoursTheRestByItsFractions`, `Storm_KeepsTheBalanceExact`, `Storm_WakesTheStillChunksItRainsOn`, `StormThatCannotGoIn_IsRefusedBeforeAnyWaterMoves`.
- [x] ADR-0013 D6 y D9: la percolación de cada celda se escala por el factor de su tramo que llega en la entrada del paso (sin factor recibido, 1); las capas derivadas llegan por trozos sucios en la entrada del paso. — `Percolation_IsScaledByTheFactorOfItsReach`, `Factors_ThatAreNotOnePerReach_AreRefused`, `EditedLayers_ReachTheSubstepWithTheirDirtyChunks`, `DirtyChunkBeyondTheMap_IsRefused`.
- [x] ADR-0013 D2 y D10: las sumas de percolación por trozo (múltiplos de 4.096 f) se acumulan en el solver como estado y se leen por un miembro de `IWaterSolver` con implementación por defecto, para no tocar los demás solvers en esta historia. — `PercolationSums_AddUpGoWithTheStateAndStartAgainWhenTaken`.
- [x] `IWaterSolver` declara con un miembro por defecto si el solver ejecuta la humedad: `false` por defecto (también el de GPU, hasta la 039c) y `true` en `CpuWaterSolver`. La 033a lo lee para montar o no el suelo. — `OnlyASolverThatSaysSo_RunsTheSoilMoisture`.
- [x] D19 (2026-12-12): en un subpaso de humedad, infiltración y evaporación recorren también los trozos que la superficie no calcula (040), y el resumen de esos trozos se rehace con el agua que queda. Igual bit a bit que calculando todos. — `Substep_OnTheChunksTheSurfaceLeavesOut_GivesTheSameAsComputingThemAll`.
- [x] Todo lo anterior da el mismo resultado con 1 y con 16 hilos y con el paso repartido. — `Result_IsTheSame_WhateverTheThreadsAndTheCutOfTheStep`.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: la pasada de infiltración de la tormenta (una vez por tormenta) ≤ 40 ms a 4 km, 16 hilos, máquina de referencia de agua-nucleo §10, y un subpaso con trozos sin calcular dentro de los 40 ms de la 032a. Valor propuesto para data/water/core/core.jsonc como twin_storm_infiltration_budget_ms = 40; se mide y se anota en Evidencias, la clave no se añade hasta que algo la lea.]`

## Fuera de alcance
- Sustituir `StormRain.At` en la entrada de la partida: va con el montaje (033a). Cierre del día (033a). Hash y guardado (033b). Foto de H (034a, 034b). GPU (039a a 039c).

## Archivos
- src/Simulation/Water/SoilStep.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/WaterStepInput.cs
- src/Simulation/Water/SoilLayers.cs (copia propia del solver, que solo cambia por trozos)
- Test: tests/Simulation.Tests/Water/SoilStormAndPercolationTests.cs (nuevo), tests/Simulation.Tests/Water/SoilStepTests.cs (referencia a mano en múltiplos de 4.096 f)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SoilStepTests|FullyQualifiedName~SoilStormAndPerc"` con solo las firmas: 15 fallan, 13 pasan (12 de la 032a y el de D19, que la 032a ya cumplía). Algunas aserciones:
- `Storm_KeepsTheBalanceExact`: `Assert.Equal() Failure: Expected: 520240496640, Actual: 332335677440`.
- `Storm_WakesTheStillChunksItRainsOn`: `Assert.NotEmpty() Failure: Collection was empty`.
- `Percolation_IsScaledByTheFactorOfItsReach`: `Expected: [6384, 6384, 0, …], Actual: [0, 0, 0, …]`.
- `EditedLayers_ReachTheSubstepWithTheirDirtyChunks`: `Assert.Equal() Failure: Collections differ` (la gemela leía las capas del llamante sin que se le enviaran).
- `Substep_RunsInfiltrationBucketAndLateral_…` (032a, con la referencia a mano en múltiplos de 4.096 f): `Expected: [468611072, …], Actual: [468610810, …]`.

**Verde final**: el mismo comando, 28 pasan, 0 fallan. `dotnet build TheGrass.sln` sin warnings, `dotnet format` sin cambios.
- Rápidas de la solución: dos fallos en la pasada única. `WaterContractsTests.Solver_ExposesTheContractOfTheWaterAdr` enumeraba los miembros de `IWaterSolver`: actualizado con los dos nuevos, y las rápidas de `Water` repetidas (623 pasan). `TerrainUploadPumpColourTests.UploadFrame_WithMipmapFramesAmongTheChunkFrames_…` (Presentation, ajeno a la rama) es intermitente: 2.320 bytes esa vez; después, 3 de 3 aislado y `Presentation` entero en verde (2.408).
- Lentas: `Water` 21 y `Session` 30, 0 fallan.
- SimCli `--seed 1 --days 1`: 12:00 `85950f9b58720786` y 24:00 `6a4b46b6f363a794`, los mismos que en caminos 033: la partida no monta el suelo hasta la 033a, así que no hace falta soak.
**Presupuesto** (2.048 × 2.048 celdas, 16 particiones, Release, en caliente, con otras sesiones abiertas; banco temporal, no guardado):
- Pasada de la tormenta: 29-30 ms. **Cumple** los 40.
- Subpaso de humedad: 42 ms con el 3 % del mapa con agua y 55-57 ms con todo el mapa inundado. **No cumple** los 40.
- Desglose (3 % con agua / inundado): infiltración 4 / 18, cubo 8 / 7, evaporación libre 4 / 13, lateral 23 / 13, copia y resúmenes 3 / 4. Infiltración, evaporación libre y la copia inicial del lateral van en un hilo.

**CA-H032b-R1, decisión** `[PREGUNTA: aplicada la recomendada]`: se acepta el atajo. La gemela no pasa el hueco del acuífero al cubo (`BucketCell.AquiferRoom` queda sin límite): una celda no sabe lo que percolan las demás de su tramo. Limita el factor del tramo, fijado al cierre (especificación F3, P-6). **Efecto:** en un día, un tramo casi lleno puede percolar más de lo que le cabe; el suelo pierde esa agua y `Aquifer.CloseDay` la descarga al cauce ese mismo cierre. No se crea ni se pierde agua y V no pasa de V_max.

**Decisiones propias**:
- Orden dentro de la entrada del paso: extracciones y llegadas, aportes al suelo, tormenta. El aporte ocupa el hueco antes que la lluvia.
- `Storm` viaja en cada paso de la tormenta y sustituye a `Rain`; los dos a la vez se rechazan, para que la tormenta no llueva dos veces. Cada paso de tormenta activa todos los trozos, como hoy la lluvia uniforme.
- El factor va en cada paso y no se recuerda (vacío = 1), así que no es estado. Lo que no llega a 4.096 f se queda en el suelo.
- `SoilGround` lleva los tramos y los trozos sucios; la gemela trabaja sobre su copia de las capas, por eso se toca `SoilLayers.cs`.
- `TakePercolation()` entrega las sumas y las pone a cero; en un solver sin humedad lanza `NotSupportedException`, como prevé la 034a para la foto. Las sumas van en `WaterState.PercolationByChunk` y el agua del suelo en `WaterState.Soil`: la 033b los mete en el hash y el guardado.

## Revisión de código
Fecha: 2026-12-24 · Autorrevisión de la sesión `r767-humedad` (falta la independiente) · Filtro previo: `comprobar-premisas.ps1` sin hallazgos · Veredicto: APPROVED WITH SUGGESTIONS
1. El subpaso de humedad pasa del presupuesto provisional de 40 ms a 4 km (42-57 ms) — Consecuencia: con 25 subpasos al día, unos 0,05-0,4 s más de lo previsto por día de juego en SimCli y en partidas con la gemela — Arreglado en la [056](historia-056-subpaso-de-humedad-repartido.md), en esta misma rama.
2. `SoilBucket` reserva un `long` por celda (32 MB a 4 km) para `PercolatedAt`, que la gemela no usa — Consecuencia: memoria de más — Arreglado en la 056.
3. El factor de infiltración de los caminos no llega a la gemela (`InfiltrationConditions.RoadFactorQ16`) — Consecuencia: el suelo bajo un camino infiltra como el demás — Destino: criterio CA-MON019c1b-7 de [montaje 019c-1b](../montaje/historia-019c-1b-agua-de-sitio-rejilla-y-dia-en-la-raiz.md), que monta el uso, el barro y la rejilla de los caminos.

### Arreglos tras la revisión independiente r768 (2026-12-24)
- Hallazgos 1 y 2: historia [056](historia-056-subpaso-de-humedad-repartido.md), con la medida nueva a 4 km.
- Hallazgo 3: `RiverlessWaterSolver` reenvía `RunsSoilMoisture` y `TakePercolation`. — `ARiverlessGame_RunsTheSoilMoistureOfItsSolver`.
- Hallazgo 4: la GPU rechaza con `NotSupportedException` cualquier trabajo de suelo hasta la 039c. — caso `soil-rejected` del arnés.
- Hallazgo 5: la entrada rechaza al construirse tiempo o ET0 negativos y una tormenta imposible; `BeginStep`, un suelo de otra rejilla (capas, caras o tramos) o con un umbral de seco que no es una fracción. — `ASubstepWithANegativeAmount_…`, `AStormThatIsNotOne_…`, `AGroundOfAnotherGrid_…`, `ADryMoistureThatIsNotAFraction_…`. Los tramos solo se comparan por su número de celdas: no guardan la rejilla.
- Hallazgo 6: sugerencia 3 de arriba.
- **Fallo inicial**: `SoilStepTests`, 10 fallan (`Assert.Throws() Failure: No exception was thrown`; `Assert.True() Failure` en la partida sin río); arnés, `case soil-rejected: FAIL - a ground: the GPU took it without saying it has no soil moisture`.
- **Verde final**: los mismos, en verde; las baterías están en la 056.
- **Archivos** de los hallazgos 3 a 5: `SessionWater.cs`, `GpuWaterSolver.cs`, `WaterStepInput.cs`, `SoilStep.cs`, `SoilLayers.cs` y `ClosedFaces.cs` (los dos últimos solo publican su rejilla dentro del ensamblado).

## Dependencias
- Depende de: 014, 032a.
- Desbloquea: 033a, 034a, 035.

## Criterio añadido por la revisión r354 (2026-12-19, m3)
- [x] CA-H032b-R1: cada celda se limita con el hueco de todo su tramo (`SoilBucket.cs:104`, `BucketConditions.AquiferRoom`), así que N celdas pueden percolar N veces ese hueco; `Aquifer.CloseDay` (`:88-91`) lo conserva descargando el exceso al cauce al día siguiente. Esta historia decide por escrito: repartir el hueco entre las celdas del tramo, o aceptar el atajo y documentarlo en la ficha con su efecto; con test de conservación en cualquiera de los dos casos. `[PREGUNTA: aplicada la recomendada]` (2026-12-24) Aceptar el atajo y documentarlo: repartir el hueco obliga a tocar `SoilBucket.cs`, un sexto archivo. — `PercolationOverTheRoomOfTheReach_IsDischargedAtTheClose`; decisión y efecto en Evidencias.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario pide cerrarlas (2026-12-25); sin parte visible
