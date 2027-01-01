# Historia 032a: El subpaso normal de humedad en la gemela

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-25)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r767-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (revisadas dependencias y código: sigue `Lista`)

## Contexto
Parte de la [032](historia-032-humedad-en-el-paso-de-la-gemela.md).
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F2 a F4, F7
**Pruebas**: `pruebas.md` (en borrador), CA-45 (dentro del paso), CA-43 (dentro del paso), CA-15e (dentro del paso)
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D1, D2, D4, D7, D12
**Resumen del ADR**: F2, F3, F4 y F7 corren en el solver, repartidos en subpasos según el calendario, sobre la lámina del solver.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] En un paso con subpaso de humedad, la gemela aplica infiltración lenta, cubo y lateral sobre la lámina de ese paso, en el orden de ADR-0013; en los demás pasos no toca el suelo. — `Substep_RunsInfiltrationBucketAndLateral_OnTheSheetOfTheStep`, `Step_WithoutASubstep_DoesNotTouchTheSoil`.
- [x] Cada celda evapora como agua libre o como suelo según tenga lámina en ese subpaso, nunca las dos (CA-45). — `Cell_EvaporatesAsFreeWaterOrAsSoil_NeverBothInASubstep`.
- [x] El resultado es igual con 1 y con 16 hilos y con el paso repartido (CA-43). — `Result_IsTheSame_WhateverTheThreadsAndTheCutOfTheStep`.
- [x] El agua de un mundo de prueba (lámina + suelo + lo evaporado y percolado) se conserva exacta paso a paso. — `Water_IsConservedExactly_StepByStep`.
- [x] Sin capas de suelo cargadas, la superficie da el mismo resultado que antes. — `SoilWork_WithoutItsLayers_IsRefusedAndTheSurfaceGoesOnAsBefore` y los dorados de la superficie, sin cambios.
- [x] CA-15e dentro del paso: un aporte al suelo que llega en la entrada del paso se aplica con el cálculo puro de la 024 (llena el hueco, el exceso pasa a la lámina) y el agua total se conserva. — `AdditionToTheSoil_FillsTheGapAndTheRestGoesToTheSheet`, `AdditionThatOverflowsOrFallsBeyondTheMap_IsRefusedBeforeAnyWaterMoves`.
- [x] Los campos nuevos de `WaterStepInput` (subpaso de humedad con su Δt y aportes al suelo) llegan al solver interior a través de `RiverlessWaterSolver`: la copia campo a campo de `SessionWater.cs:114-124` se sustituye por un método de `WaterStepInput` que devuelve la entrada sin río, y un test comprueba por reflexión que ninguna propiedad salvo `RiverInflows` se pierde. — `ARiverlessGame_ReceivesEveryInputButTheRiver`.

## Notas de implementación (revisión del 2026-12-24)
- **ET0** (decisión del usuario, 2026-12-24; especificación, «Parámetros»): la del subpaso llega en la entrada del paso, en un campo de `WaterStepInput.cs`. Los tests la dan a mano (verano, 7 mm/día): esta historia **no** espera a los datos. Los pone [vegetación 034](../vegetacion/historia-034-evaporacion-por-estacion.md) y los conecta la 033a.
- No hay vegetación montada: cobertura y T_plantas valen 0.
- La copia de `RiverlessWaterSolver` está hoy en `SessionWater.cs:119-129` y ya pierde `ChannelEdits`; el test por reflexión del último criterio lo cubre.
- CA-H032a-R1 cabe en los archivos listados: `CpuWaterSolver.cs` puede volver a llamar a `WaterChunkSummarizer.Still` tras el subpaso, sin cambiar el resumidor.
- Dependencias: las nueve están `Hecha`.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: subpaso de humedad de la gemela ≤ 40 ms a 4 km, 16 hilos, máquina de referencia de agua-nucleo §10; un paso sin subpaso de humedad no añade más de un 1 %. Valor propuesto para data/water/core/core.jsonc como twin_soil_substep_budget_ms = 40; en esta historia se mide y se anota en Evidencias, no se añade la clave hasta que algo la lea. El tope de 4 ms por fotograma y D123 son de GPU y no se aplican a la gemela.]`

## Fuera de alcance
- Pasada de la tormenta, factor y sumas de percolación, trozos sin calcular (032b). Cierre del día y montaje (033a). Hash y guardado (033b). Foto de H (034a, 034b). GPU (039a a 039c).

## Archivos
- src/Simulation/Water/SoilStep.cs (nuevo)
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/WaterStepInput.cs
- src/Simulation/Session/SessionWater.cs (solo la copia de `RiverlessWaterSolver`)
- src/Simulation/Water/WaterChunkSummarizer.cs (solo un comentario que dejaba de ser cierto)
- Test: tests/Simulation.Tests/Water/SoilStepTests.cs (nuevo), tests/Simulation.Tests/Session/SessionFixture.cs (TD-492)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SoilStepTests" -m:1` con solo las firmas: 13 fallan, 0 pasan. Aserciones que fallan:
- `ARiverlessGame_ReceivesEveryInputButTheRiver`: `Assert.Equal() Failure: Collections differ` (se pierde `ChannelEdits`).
- `SoilWork_WithoutItsLayers_…`: `Assert.Throws() Failure: No exception was thrown`.
- `Result_IsTheSame_…` (3 casos): `Assert.NotEqual() Failure … SoilLosses { Evaporated = 0, Percolated = 0 }`.
- Los otros 8: `Assert.Equal() Failure: Expected: True, Actual: False` (el solver no exporta el agua del suelo que cargó).

**Verde final**: el mismo comando, 13 pasan, 0 fallan; rápidas de `Water`, `Session` y `Architecture`: 1.058 pasan, 0 fallan; `dotnet format` sin cambios. La batería rápida de la solución y las lentas están en la ficha de la 032b (misma rama).
**Presupuesto**: medido con el código de las dos historias; las cifras y lo que queda fuera están en la 032b. Un paso sin subpaso solo añade una comprobación de nulo (1,9-2,8 ms por subpaso de agua, como antes).
**Decisiones propias**:
- El cubo corre antes que la evaporación libre: si no, una celda que se seca evaporaría dos veces en el mismo subpaso (CA-45). Tocan depósitos distintos, así que el resto no cambia.
- El suelo llega en `WaterStepInput.SoilGround` (capas, caras cerradas, umbral de seco); el agua del suelo, en `WaterState.Soil`, que es `null` sin suelo. Trabajo de suelo sin capas se rechaza en `BeginStep`, no se ignora.
- `WaterStepInput` pasa a `record`: `WithoutRiver()` es una copia `with`, que no puede perder campos.
- Un aporte cuenta como depósito para activar trozos y comprobar desbordes.
**Deuda**: TD-492 pagada (`RiverlessWaterSolver` y `DryRiverSolver` usan `WithoutRiver()`).

## Revisión de código
Fecha: 2026-12-24 · Autorrevisión de la sesión `r767-humedad` (falta la independiente) · Filtro previo: `comprobar-premisas.ps1` sin hallazgos · Veredicto: APPROVED WITH SUGGESTIONS
1. `CpuWaterSolver` tiene 475 líneas, sobre el umbral orientativo de 300; ya tenía 437 y la lógica nueva está en `SoilStep` (285) — Consecuencia: ninguna de comportamiento — Propuesta: descartada aquí; partirlo no es de esta historia.
2. `GpuWaterSolver` no rechaza una entrada con trabajo de suelo: la ignora — Consecuencia: perdería el agua del suelo si alguien se la diera — Arreglado tras la revisión r768: lo rechaza con `NotSupportedException` hasta la 039c (ver 032b).

## Dependencias
- Depende de: 005, 015, 017, 018, 020, 021, 022, 024, 040.
- Desbloquea: 032b.
- Conflictos: comparte `CpuWaterSolver.cs` con 032b, 034a y 035; no a la vez.

## Criterio añadido por la revisión r354 (2026-12-19, m5)
- [x] CA-H032a-R1: cuando infiltración y evaporación corran sobre todo el mapa, los trozos quietos cambian de agua sin activarse: el resumen congelado de un trozo quieto (`WaterChunkSummarizer.cs:53-56`) no puede dar un `MaxDepth` ni un volumen viejos al planificador, y `StillCell` mantiene las dos copias iguales. Test: un trozo quieto cuya agua cambia por evaporación se resume con el valor nuevo. — `StillChunk_WhoseWaterEvaporates_IsSummarizedWithTheNewValue`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario pide cerrarlas (2026-12-25); sin parte visible
